// Copyright © 2017-2026 QL-Win Contributors
//
// This file is part of QuickLook program.
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <http://www.gnu.org/licenses/>.

using QuickLook.Common.Helpers;
using QuickLook.Common.Plugin;
using QuickLook.Plugin.ImageViewer.Helpers;
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace QuickLook.Plugin.ImageViewer.AnimatedImage.Providers;

internal class NativeProvider : ImageMagickProvider
{
    private const int WinCodecErrBadMetadataHeader = unchecked((int)0x88982F63);
    private const int WinCodecErrStreamRead = unchecked((int)0x88982F72);
    private bool _useImageMagickForFrame;

    public NativeProvider(Uri path, MetaProvider meta, ContextObject contextObject) : base(path, meta, contextObject)
    {
    }

    private static bool ShouldUseImageMagick(Exception error)
    {
        // WPF wraps WIC errors from XMP or color context parsing (#1671) in different exceptions.
        return error.GetBaseException().HResult is WinCodecErrBadMetadataHeader or WinCodecErrStreamRead;
    }

    public override Task<BitmapSource> GetThumbnail(Size renderSize)
    {
        var fullSize = Meta.GetSize();
        var decodeWidth =
            (int)Math.Round(Math.Min(fullSize.Width, Math.Max(1d, Math.Floor(renderSize.Width))));
        var decodeHeight =
            (int)Math.Round(Math.Min(fullSize.Height, Math.Max(1d, Math.Floor(renderSize.Height))));
        var orientation = Meta.GetOrientation();
        var rotate = ShouldRotate(orientation);

        return new Task<BitmapSource>(() =>
        {
            try
            {
                var img = new BitmapImage();
                img.BeginInit();
                img.UriSource = Path;
                img.CacheOption = BitmapCacheOption.OnLoad;
                img.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                // specific renderSize to avoid .net's double to int conversion
                img.DecodePixelWidth = rotate ? decodeHeight : decodeWidth;
                img.DecodePixelHeight = rotate ? decodeWidth : decodeHeight;
                img.EndInit();

                var scaled = rotate
                    ? new TransformedBitmap(img,
                        new ScaleTransform(fullSize.Height / img.PixelWidth, fullSize.Width / img.PixelHeight))
                    : new TransformedBitmap(img,
                        new ScaleTransform(fullSize.Width / img.PixelWidth, fullSize.Height / img.PixelHeight));

                var rotated = ApplyTransformFromExif(scaled, orientation);

                ImageHelper.DpiHack(rotated);
                rotated.Freeze();

                return rotated;
            }
            catch (Exception e) when (ShouldUseImageMagick(e))
            {
                // Avoid parsing the same metadata again even if there is no embedded thumbnail.
                _useImageMagickForFrame = true;
                return LoadEmbeddedThumbnail(fullSize, orientation);
            }
            catch (Exception e)
            {
                ProcessHelper.WriteLog(e.ToString());
                return null;
            }
        });
    }

    public override Task<BitmapSource> GetRenderedFrame(int index)
    {
        if (_useImageMagickForFrame)
            return base.GetRenderedFrame(index);

        var fullSize = Meta.GetSize();
        var rotate = ShouldRotate(Meta.GetOrientation());

        return new Task<BitmapSource>(() =>
        {
            try
            {
                var img = new BitmapImage();
                img.BeginInit();
                img.UriSource = Path;
                img.CacheOption = BitmapCacheOption.OnLoad;
                img.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                img.DecodePixelWidth = (int)(rotate ? fullSize.Height : fullSize.Width);
                img.DecodePixelHeight = (int)(rotate ? fullSize.Width : fullSize.Height);
                img.EndInit();

                var img2 = ApplyTransformFromExif(img, Meta.GetOrientation());

                ImageHelper.DpiHack(img2);
                img2.Freeze();

                return img2;
            }
            catch (Exception e) when (ShouldUseImageMagick(e))
            {
                return base.GetRenderedFrame();
            }
            catch (Exception e)
            {
                ProcessHelper.WriteLog(e.ToString());
                return null;
            }
        });
    }

    private static bool ShouldRotate(Orientation orientation)
    {
        var rotate = false;
        switch (orientation)
        {
            case Orientation.LeftTop:
            case Orientation.RightTop:
            case Orientation.RightBottom:
            case Orientation.LeftBottom:
                rotate = true;
                break;
        }

        return rotate;
    }

    private static BitmapSource ApplyTransformFromExif(BitmapSource image, Orientation orientation)
    {
        return orientation switch
        {
            Orientation.Undefined or Orientation.TopLeft => image,
            Orientation.TopRight => new TransformedBitmap(image, new ScaleTransform(-1, 1, 0, 0)),
            Orientation.BottomRight => new TransformedBitmap(image, new RotateTransform(180)),
            Orientation.BottomLeft => new TransformedBitmap(image, new ScaleTransform(1, 1, 0, 0)),
            Orientation.LeftTop => new TransformedBitmap(
                new TransformedBitmap(image, new RotateTransform(90)),
                new ScaleTransform(-1, 1, 0, 0)),
            Orientation.RightTop => new TransformedBitmap(image, new RotateTransform(90)),
            Orientation.RightBottom => new TransformedBitmap(
                new TransformedBitmap(image, new RotateTransform(270)),
                new ScaleTransform(-1, 1, 0, 0)),
            Orientation.LeftBottom => new TransformedBitmap(image, new RotateTransform(270)),
            _ => image,
        };
    }
}

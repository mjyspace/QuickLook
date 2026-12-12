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

using QuickLook.Common.Commands;
using QuickLook.Common.Helpers;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace QuickLook.Plugin.ImageViewer;

public partial class ImagePanel
{
    // One panel per preview. The decoded, EXIF-oriented source stays untouched,
    // including when copying the image or advancing an animation frame.
    private int _rotationDegrees;

    internal RelayCommand ResetRotationCommand { get; private set; }

    private void InitializeImageRotation()
    {
        buttonRotateLeft.ToolTip = TranslationHelper.Get("IV_RotateLeft", Plugin.TranslationFile);
        buttonRotateRight.ToolTip = TranslationHelper.Get("IV_RotateRight", Plugin.TranslationFile);
        buttonRotateLeft.Visibility = buttonRotateRight.Visibility = Visibility.Visible;
        buttonRotateLeft.Click += (_, _) => RotateImage(-90);
        buttonRotateRight.Click += (_, _) => RotateImage(90);
        ResetRotationCommand = new RelayCommand(() => RotateImage(-_rotationDegrees), () => _rotationDegrees != 0);

        // The toolbar is non-focusable. Listen on this preview window only.
        if (ContextObject.Source is Window window)
            window.PreviewKeyDown += OnRotationKeyDown;
    }

    private void OnRotationKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.R || sender is not Window { IsActive: true } || !IsVisible ||
            Keyboard.Modifiers is not (ModifierKeys.None or ModifierKeys.Shift))
            return;

        e.Handled = true;
        if (!e.IsRepeat)
            RotateImage(Keyboard.Modifiers == ModifierKeys.Shift ? -90 : 90);
    }

    private void RotateImage(int degrees)
    {
        if (degrees == 0 || viewPanelImage?.Source == null)
            return;

        _rotationDegrees = (_rotationDegrees + degrees + 360) % 360;
        ResetRotationCommand.RaiseCanExecuteChanged();
        RefitAfterRotation();
    }

    private Size GetOrientedImageSize()
    {
        if (viewPanelImage?.Source is not ImageSource source)
            return Size.Empty;

        return _rotationDegrees is 90 or 270
            ? new Size(source.Height, source.Width)
            : new Size(source.Width, source.Height);
    }

    // LayoutTransform lets the ScrollViewer measure the rotated bounds. Use
    // exact quarter turns so rounding at the viewport edge cannot add a scrollbar.
    private Transform CreateImageTransform(double scale) => _rotationDegrees switch
    {
        90 => new MatrixTransform(0, scale, -scale, 0, 0, 0),
        180 => new ScaleTransform(-scale, -scale),
        270 => new MatrixTransform(0, -scale, scale, 0, 0, 0),
        _ => new ScaleTransform(scale, scale),
    };

    // GetPosition(image) returns untransformed coordinates, even in the overview.
    private double GetOrientedRow(Point point, double height) => _rotationDegrees switch
    {
        90 => point.X,
        180 => height - point.Y,
        270 => height - point.X,
        _ => point.Y,
    };
}

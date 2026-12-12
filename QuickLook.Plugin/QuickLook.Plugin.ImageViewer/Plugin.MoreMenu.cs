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
using QuickLook.Common.Controls;
using QuickLook.Common.Helpers;
using QuickLook.Common.Plugin.MoreMenu;
using System.Collections.Generic;
using System.IO;

namespace QuickLook.Plugin.ImageViewer;

public sealed partial class Plugin
{
    internal static readonly string TranslationFile =
        Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location), "Translations.config");

    public IEnumerable<IMenuItem> GetMenuItems()
    {
        string extension = Path.GetExtension(_currentPath).ToLower();

        if (_ip is not null)
        {
            yield return new MoreMenuItem()
            {
                Header = TranslationHelper.Get("IV_FitWidth", TranslationFile),
                Command = new RelayCommand(() => _ip?.FitImageWidth()),
            };
            yield return new MoreMenuItem()
            {
                Header = TranslationHelper.Get("IV_FitWhole", TranslationFile),
                Command = new RelayCommand(() => _ip?.FitWholeImage()),
            };
            yield return new MoreMenuItem()
            {
                Header = TranslationHelper.Get("IV_ResetRotation", TranslationFile),
                Command = _ip.ResetRotationCommand,
            };
        }

        var reopen = extension switch
        {
            // SVG IMAGE <=> XML TEXT
            ".svg" => new MoreMenuItem()
            {
                Icon = FontSymbols.Code,
                Header = TranslationHelper.Get("MW_ReopenAsSourceCode", TranslationFile),
                Command = new RelayCommand(() => PluginHelper.InvokePluginPreview("QuickLook.Plugin.TextViewer", _currentPath)),
            },
            _ => null,
        };

        if (reopen is not null)
            yield return reopen;
    }
}

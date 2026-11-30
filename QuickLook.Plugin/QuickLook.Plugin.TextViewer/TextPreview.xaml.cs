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
using System.Windows;
using System.Windows.Controls;

namespace QuickLook.Plugin.TextViewer;

internal partial class TextPreview : DockPanel
{
    public TextPreview()
    {
        InitializeComponent();
        var domain = typeof(TextPreview).Assembly.GetName().Name;
        DecreaseFontSizeButton.ToolTip = TranslationHelper.Get("Editor_DecreaseFontSize", domain: domain);
        IncreaseFontSizeButton.ToolTip = TranslationHelper.Get("Editor_IncreaseFontSize", domain: domain);
    }

    private void DecreaseFontSize(object sender, RoutedEventArgs e) => Editor.ChangeFontSize(-1);

    private void IncreaseFontSize(object sender, RoutedEventArgs e) => Editor.ChangeFontSize(1);
}

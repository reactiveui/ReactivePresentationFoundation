// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

/// <summary>
/// The style of the Aero2 theme dictionary for <see cref="Hyperlink"/>: the hot track color and an underline, a red link under the mouse, a
/// gray link while it is disabled and the hand cursor while it is enabled.
/// </summary>
internal static class HyperlinkStyles
{
    /// <summary>Adds the style to the theme dictionary, with the key of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary) => dictionary.Add(typeof(Hyperlink), CreateStyle());

    /// <summary>Creates the style of a hyperlink.</summary>
    /// <returns>The style.</returns>
    private static Style CreateStyle()
    {
        var style = new Style(typeof(Hyperlink));
        style.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HotTrackBrushKey)));
        style.Setters.Add(new Setter(Inline.TextDecorationsProperty, TextDecorations.Underline));

        // The sources add a second trigger of the red link for high contrast, which depends on the accessibility switch of .NET Framework 4.7 that is off by default.
        var hover = new MultiDataTrigger();
        hover.Conditions.Add(new(SystemParametersProxy.CreateHighContrastBinding(), false));
        hover.Conditions.Add(new(new Binding { RelativeSource = new(RelativeSourceMode.Self), Path = new(ContentElement.IsMouseOverProperty) }, true));
        hover.Setters.Add(new Setter(TextElement.ForegroundProperty, Brushes.Red));
        style.Triggers.Add(hover);
        style.Triggers.Add(ThemeParts.CreateTrigger(
            ContentElement.IsEnabledProperty,
            false,
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey))));
        style.Triggers.Add(ThemeParts.CreateTrigger(ContentElement.IsEnabledProperty, true, new Setter(FrameworkContentElement.CursorProperty, Cursors.Hand)));
        return style;
    }
}

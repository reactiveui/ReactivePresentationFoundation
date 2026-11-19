// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

/// <summary>
/// The style of the Aero2 theme dictionary for <see cref="RichTextBox"/>: the style of the text box base with a minimum width, and the
/// resources for its document, which keep the theme style of the flow document away, and for the hyperlinks of the document: the style of
/// the hyperlink with a blue link under the mouse and a gray disabled link.
/// </summary>
internal static class RichTextBoxStyles
{
    /// <summary>The minimum width of a rich text box.</summary>
    private const double MinimumWidth = 10;

    /// <summary>Adds the style to the theme dictionary, with the key of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the style of the text box base.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        var style = new Style(typeof(RichTextBox), (Style)dictionary[typeof(TextBoxBase)]);
        style.Resources.Add(typeof(FlowDocument), CreateDocumentStyle());
        style.Resources.Add(typeof(Hyperlink), CreateHyperlinkStyle((Style)dictionary[typeof(Hyperlink)]));
        style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, MinimumWidth));
        dictionary.Add(typeof(RichTextBox), style);
    }

    /// <summary>Creates the style of the hyperlinks of the document, which turns the link blue under the mouse and gray while it is disabled.</summary>
    /// <param name="basedOn">The style of the hyperlink of the theme dictionary.</param>
    /// <returns>The style.</returns>
    private static Style CreateHyperlinkStyle(Style basedOn)
    {
        var style = new Style(typeof(Hyperlink), basedOn);
        style.Triggers.Add(ThemeParts.CreateTrigger(ContentElement.IsMouseOverProperty, true, new Setter(TextElement.ForegroundProperty, Brushes.Blue)));
        style.Triggers.Add(ThemeParts.CreateTrigger(
            ContentElement.IsEnabledProperty,
            false,
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey))));
        style.Seal();
        return style;
    }

    /// <summary>Creates the style of the flow document that a rich text box edits, which takes no theme style of its own.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDocumentStyle()
    {
        var style = new Style(typeof(FlowDocument));
        style.Setters.Add(new Setter(FrameworkContentElement.OverridesDefaultStyleProperty, true));
        style.Seal();
        return style;
    }
}

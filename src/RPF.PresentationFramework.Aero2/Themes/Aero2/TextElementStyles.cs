// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

/// <summary>The styles of the Aero2 theme dictionary for the flow document and its text elements.</summary>
internal static class TextElementStyles
{
    /// <summary>The name of the font family of a flow document.</summary>
    private const string DocumentFontFamily = "Georgia";

    /// <summary>The font size of a flow document.</summary>
    private const double DocumentFontSize = 16.0;

    /// <summary>Adds the styles to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add(typeof(FlowDocument), CreateFlowDocumentStyle());
        dictionary.Add(
            typeof(TextBlock),
            CreateStyle(typeof(TextBlock), new Setter(TextBlock.TextWrappingProperty, TextWrapping.NoWrap), new Setter(TextBlock.TextTrimmingProperty, TextTrimming.None)));
        dictionary.Add(typeof(Bold), CreateStyle(typeof(Bold), new Setter(TextElement.FontWeightProperty, FontWeights.Bold)));
        dictionary.Add(typeof(Italic), CreateStyle(typeof(Italic), new Setter(TextElement.FontStyleProperty, FontStyles.Italic)));
        dictionary.Add(typeof(Underline), CreateStyle(typeof(Underline), new Setter(Inline.TextDecorationsProperty, TextDecorations.Underline)));
        dictionary.Add(typeof(Paragraph), CreateStyle(typeof(Paragraph), new Setter(Block.MarginProperty, new Thickness(double.NaN))));
        dictionary.Add(
            typeof(List),
            CreateStyle(typeof(List), new Setter(Block.MarginProperty, new Thickness(double.NaN)), new Setter(Block.PaddingProperty, new Thickness(double.NaN))));
        dictionary.Add(typeof(Floater), CreateStyle(typeof(Floater), new Setter(Floater.HorizontalAlignmentProperty, HorizontalAlignment.Right)));
    }

    /// <summary>Creates the style of a flow document: justified text in 16 point Georgia.</summary>
    /// <returns>The style.</returns>
    internal static Style CreateFlowDocumentStyle()
    {
        var family = new FontFamily(DocumentFontFamily);
        return CreateStyle(
            typeof(FlowDocument),
            new Setter(FlowDocument.TextAlignmentProperty, TextAlignment.Justify),
            new Setter(FlowDocument.FontFamilyProperty, family),
            new Setter(FlowDocument.FontSizeProperty, DocumentFontSize));
    }

    /// <summary>Creates a style of a text element type.</summary>
    /// <param name="type">The target type.</param>
    /// <param name="setters">The setters.</param>
    /// <returns>The style.</returns>
    private static Style CreateStyle(Type type, params Setter[] setters)
    {
        var style = new Style(type);
        foreach (var setter in setters)
        {
            style.Setters.Add(setter);
        }

        return style;
    }
}

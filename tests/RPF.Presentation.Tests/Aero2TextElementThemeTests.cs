// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks the theme styles of the flow document and its text elements from the Aero2 theme dictionary, which a content element takes when it is initialized.</summary>
[NotInParallel]
public sealed class Aero2TextElementThemeTests
{
    /// <summary>The count of the setters of the style of the text block.</summary>
    private const int SetterCount = 2;

    /// <summary>The font size of the style of a flow document.</summary>
    private const double DocumentFontSize = 16;

    /// <summary>The font family of the style of a flow document.</summary>
    private const string DocumentFontFamily = "Georgia";

    /// <summary>A bold element takes the bold weight from its theme style once it is initialized, and not before.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BoldTakesItsWeightFromTheThemeWhenInitialized()
    {
        var bold = new Bold();
        bold.ClearValue(TextElement.FontWeightProperty);
        await Assert.That(bold.FontWeight).IsEqualTo(FontWeights.Normal);
        bold.BeginInit();
        bold.EndInit();
        await Assert.That(bold.FontWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(DependencyPropertyHelper.GetValueSource(bold, TextElement.FontWeightProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
    }

    /// <summary>An element that gets a child is initialized, so a bold element with a run is bold.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ElementWithAChildIsInitialized()
    {
        var bold = new Bold(new Run("text"));
        var italic = new Italic(new Run("text"));
        var underline = new Underline(new Run("text"));
        bold.ClearValue(TextElement.FontWeightProperty);
        italic.ClearValue(TextElement.FontStyleProperty);
        underline.ClearValue(Inline.TextDecorationsProperty);
        await Assert.That(bold.FontWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(italic.FontStyle).IsEqualTo(FontStyles.Italic);
        await Assert.That(underline.TextDecorations).IsEqualTo(TextDecorations.Underline);
    }

    /// <summary>A local value wins over the theme style.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LocalValueWinsOverTheThemeStyle()
    {
        var bold = new Bold(new Run("text")) { FontWeight = FontWeights.Light };
        await Assert.That(bold.FontWeight).IsEqualTo(FontWeights.Light);
        bold.ClearValue(TextElement.FontWeightProperty);
        await Assert.That(bold.FontWeight).IsEqualTo(FontWeights.Bold);
    }

    /// <summary>An element that overrides its default style takes no theme style.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OverridingTheDefaultStyleDropsTheThemeStyle()
    {
        var bold = new Bold { OverridesDefaultStyle = true };
        bold.ClearValue(TextElement.FontWeightProperty);
        bold.BeginInit();
        bold.EndInit();
        await Assert.That(bold.FontWeight).IsEqualTo(FontWeights.Normal);
    }

    /// <summary>An implicit style of the tree is applied above the theme style, and the theme style still gives the properties it does not set.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ImplicitStyleOfTheTreeIsAppliedAboveTheThemeStyle()
    {
        var style = new Style(typeof(Bold));
        style.Setters.Add(new Setter(TextElement.FontStyleProperty, FontStyles.Italic));
        var panel = new TextBlock();
        panel.Resources.Add(typeof(Bold), style);
        var bold = new Bold(new Run("text"));
        panel.Inlines.Add(bold);
        await Assert.That(bold.FontStyle).IsEqualTo(FontStyles.Italic);
        await Assert.That(bold.FontWeight).IsEqualTo(FontWeights.Bold);
    }

    /// <summary>The paragraph and list styles give automatic margins, and the floater aligns to the right.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BlockStylesGiveTheirValues()
    {
        var paragraph = new Paragraph(new Run("text"));
        await Assert.That(double.IsNaN(paragraph.Margin.Left)).IsTrue();
        var list = new List();
        list.BeginInit();
        list.EndInit();
        await Assert.That(double.IsNaN(list.Margin.Top)).IsTrue();
        await Assert.That(double.IsNaN(list.Padding.Top)).IsTrue();
        var floater = new Floater();
        floater.BeginInit();
        floater.EndInit();
        await Assert.That(floater.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Right);
    }

    /// <summary>The theme dictionary has the style of the text block, whose values are the defaults of the control.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThemeHasTheTextBlockStyle()
    {
        var style = (Style)new Border().FindResource(typeof(TextBlock));
        await Assert.That(style.TargetType).IsEqualTo(typeof(TextBlock));
        await Assert.That(style.Setters.Count).IsEqualTo(SetterCount);
        var block = new TextBlock();
        await Assert.That(block.TextWrapping).IsEqualTo(TextWrapping.NoWrap);
        await Assert.That(block.TextTrimming).IsEqualTo(TextTrimming.None);
    }

    /// <summary>A flow document is justified, in 16 point Georgia.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FlowDocumentIsJustifiedInGeorgia()
    {
        var document = new FlowDocument(new Paragraph(new Run("text")));
        await Assert.That(document.TextAlignment).IsEqualTo(TextAlignment.Justify);
        await Assert.That(document.FontSize).IsEqualTo(DocumentFontSize);
        await Assert.That(document.FontFamily.Source).IsEqualTo(DocumentFontFamily);
    }

    /// <summary>A flow document that overrides the default style, as the one of a rich text box does, takes none of the theme values.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FlowDocumentThatOverridesTheDefaultStyleTakesNone()
    {
        var document = new FlowDocument { OverridesDefaultStyle = true };
        document.BeginInit();
        document.EndInit();
        await Assert.That(document.TextAlignment).IsEqualTo(TextAlignment.Left);
        await Assert.That(document.FontSize).IsNotEqualTo(DocumentFontSize);
    }
}
#endif

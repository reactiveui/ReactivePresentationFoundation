// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Automation;
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks the text attributes that the text pattern reads from the text properties of a rich text box, with the mixed and the not supported values.</summary>
[NotInParallel]
public sealed class TextAttributeTests
{
    /// <summary>The em size of the text.</summary>
    private const double Em = 10;

    /// <summary>The width of the layout.</summary>
    private const double LayoutWidth = 300;

    /// <summary>The height of the layout.</summary>
    private const double LayoutHeight = 100;

    /// <summary>The size of the larger text in pixels.</summary>
    private const double LargeSize = 16;

    /// <summary>The size of the larger text in points.</summary>
    private const double LargeSizeInPoints = 12;

    /// <summary>The colour of blue as UI Automation gives it.</summary>
    private const int Blue = 0x0000FF;

    /// <summary>The OpenType weight of bold text.</summary>
    private const int BoldWeight = 700;

    /// <summary>The OpenType weight of normal text.</summary>
    private const int NormalWeight = 400;

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Installs deterministic text metrics.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new ContentPointerTextMeasurer();
    }

    /// <summary>Restores the text metrics of the process.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>The weight is the same over a uniform range, mixed over a range of both weights, and found by the search.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WeightIsMixedOverDifferentRuns()
    {
        var text = UiaTextTestSupport.TextOf(Create(UiaTextTestSupport.Para(new Run("plain "), new Bold(new Run("bold")), new Run(" plain"))));
        var bold = text.DocumentRange.FindText("bold", false, false);
        var found = text.DocumentRange.FindAttribute(TextPatternIdentifiers.FontWeightAttribute.Id, BoldWeight, false);

        await Assert.That(bold.GetAttributeValue(TextPatternIdentifiers.FontWeightAttribute.Id)).IsEqualTo(BoldWeight);
        await Assert.That(text.DocumentRange.GetAttributeValue(TextPatternIdentifiers.FontWeightAttribute.Id)).IsEqualTo(TextPatternIdentifiers.MixedAttributeValue);
        await Assert.That(found.GetText(-1)).IsEqualTo("bold");
        await Assert.That(text.DocumentRange.FindAttribute(TextPatternIdentifiers.FontWeightAttribute.Id, NormalWeight, true).GetText(-1)).IsEqualTo(" plain");
    }

    /// <summary>The size, the colour and the italic style come from the properties of the run.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FontForegroundAndStyleComeFromTheRun()
    {
        var text = UiaTextTestSupport.TextOf(Create(UiaTextTestSupport.Para(new Run("a "), new Run("big") { FontSize = LargeSize, Foreground = Brushes.Blue, FontStyle = FontStyles.Italic })));
        var big = text.DocumentRange.FindText("big", false, false);

        await Assert.That(big.GetAttributeValue(TextPatternIdentifiers.FontSizeAttribute.Id)).IsEqualTo(LargeSizeInPoints);
        await Assert.That(big.GetAttributeValue(TextPatternIdentifiers.ForegroundColorAttribute.Id)).IsEqualTo(Blue);
        await Assert.That((bool)big.GetAttributeValue(TextPatternIdentifiers.IsItalicAttribute.Id)).IsTrue();
        await Assert.That(text.DocumentRange.GetAttributeValue(TextPatternIdentifiers.IsItalicAttribute.Id)).IsEqualTo(TextPatternIdentifiers.MixedAttributeValue);
        await Assert.That(text.DocumentRange.FindAttribute(TextPatternIdentifiers.IsItalicAttribute.Id, false, false).GetText(-1)).IsEqualTo("a ");
    }

    /// <summary>The underline and the strikethrough of a run are single lines; other text has none.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DecorationsGiveLineStyles()
    {
        var struck = new Run("struck") { TextDecorations = TextDecorations.Strikethrough };
        var text = UiaTextTestSupport.TextOf(Create(UiaTextTestSupport.Para(new Underline(new Run("under")), new Run(" "), struck)));
        var under = text.DocumentRange.FindText("under", false, false);

        await Assert.That(under.GetAttributeValue(TextPatternIdentifiers.UnderlineStyleAttribute.Id)).IsEqualTo(TextDecorationLineStyle.Single);
        await Assert.That(under.GetAttributeValue(TextPatternIdentifiers.StrikethroughStyleAttribute.Id)).IsEqualTo(TextDecorationLineStyle.None);
        await Assert.That(text.DocumentRange.FindText("struck", false, false).GetAttributeValue(TextPatternIdentifiers.StrikethroughStyleAttribute.Id)).IsEqualTo(TextDecorationLineStyle.Single);
        await Assert.That(text.DocumentRange.GetAttributeValue(TextPatternIdentifiers.UnderlineStyleAttribute.Id)).IsEqualTo(TextPatternIdentifiers.MixedAttributeValue);
    }

    /// <summary>The alignment of a paragraph is the horizontal alignment of its text.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AlignmentComesFromTheParagraph()
    {
        var paragraph = UiaTextTestSupport.Para(new Run("right"));
        paragraph.TextAlignment = TextAlignment.Right;
        var text = UiaTextTestSupport.TextOf(Create(paragraph));

        await Assert.That(text.DocumentRange.GetAttributeValue(TextPatternIdentifiers.HorizontalTextAlignmentAttribute.Id)).IsEqualTo(HorizontalTextAlignment.Right);
    }

    /// <summary>The marker style of the list that holds the text is its bullet style.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BulletStyleComesFromTheList()
    {
        List list = new() { MarkerStyle = TextMarkerStyle.Square };
        ListItem item = new(UiaTextTestSupport.Para(new Run("item")));
        list.ListItems.Add(item);
        var text = UiaTextTestSupport.TextOf(Create(list));

        await Assert.That(text.DocumentRange.FindText("item", false, false).GetAttributeValue(TextPatternIdentifiers.BulletStyleAttribute.Id)).IsEqualTo(BulletStyle.HollowSquareBullet);
    }

    /// <summary>Attributes that a rich text box does not set have their default values, and an identifier that the pattern does not know is not supported.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DefaultsAndUnsupportedAttributes()
    {
        var box = Create(UiaTextTestSupport.Para(new Run("text")));
        var range = UiaTextTestSupport.TextOf(box).DocumentRange;
        box.IsReadOnly = true;

        await Assert.That((bool)range.GetAttributeValue(TextPatternIdentifiers.IsHiddenAttribute.Id)).IsFalse();
        await Assert.That(range.GetAttributeValue(TextPatternIdentifiers.BulletStyleAttribute.Id)).IsEqualTo(BulletStyle.None);
        await Assert.That(range.GetAttributeValue(TextPatternIdentifiers.CapStyleAttribute.Id)).IsEqualTo(CapStyle.None);
        await Assert.That(range.GetAttributeValue(TextPatternIdentifiers.AnimationStyleAttribute.Id)).IsEqualTo(AnimationStyle.None);
        await Assert.That(range.GetAttributeValue(TextPatternIdentifiers.TextFlowDirectionsAttribute.Id)).IsEqualTo(FlowDirections.Default);
        await Assert.That((bool)range.GetAttributeValue(TextPatternIdentifiers.IsReadOnlyAttribute.Id)).IsTrue();
        await Assert.That(range.GetAttributeValue(TextPatternIdentifiers.TabsAttribute.Id)).IsEqualTo(AutomationElementIdentifiers.NotSupported);
        await Assert.That(range.FindAttribute(TextPatternIdentifiers.TabsAttribute.Id, 0, false)).IsNull();
    }

    /// <summary>Creates an arranged editor.</summary>
    /// <param name="paragraph">The block of its document.</param>
    /// <returns>The editor.</returns>
    private static RichTextBox Create(Block paragraph)
    {
        var box = new RichTextBox(UiaTextTestSupport.Doc(paragraph)) { FontSize = Em, BorderThickness = default, Padding = default };
        UiaTextTestSupport.Layout(box, LayoutWidth, LayoutHeight);
        return box;
    }
}
#endif

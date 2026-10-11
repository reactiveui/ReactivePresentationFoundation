// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks formatting removal against native WPF .NET 10 and .NET 11.</summary>
[NotInParallel]
public sealed class TextRangeClearAllPropertiesParityTests
{
    /// <summary>The paragraph offset after the merged run.</summary>
    private const int ParagraphEndOffset = 9;

    /// <summary>The expected merged run content.</summary>
    private const string MergedText = "abcdef";

    /// <summary>The original local name.</summary>
    private const string OriginalName = "original";

    /// <summary>The custom attached value.</summary>
    private const string CustomValue = "custom";

    /// <summary>The paragraph font size inherited after clearing.</summary>
    private const double ParagraphFontSize = 24;

    /// <summary>The document font size.</summary>
    private const double DocumentFontSize = 22;

    /// <summary>The directly formatted run font size.</summary>
    private const double RunFontSize = 30;

    /// <summary>The directly formatted break font size.</summary>
    private const double BreakFontSize = 42;

    /// <summary>The paragraph margin.</summary>
    private const double MarginSize = 17;

    /// <summary>The selected text length.</summary>
    private const int SelectionLength = 2;

    /// <summary>The expected split inline count.</summary>
    private const int SplitInlineCount = 3;

    /// <summary>A nonformatting property cleared along with formatting.</summary>
    private static readonly DependencyProperty CustomProperty = DependencyProperty.RegisterAttached(
        "ClearPropertiesCustom",
        typeof(string),
        typeof(TextRangeClearAllPropertiesParityTests),
        new FrameworkPropertyMetadata("default"));

    /// <summary>An unrelated attached property sharing a preserved native property name.</summary>
    private static readonly DependencyProperty CustomLanguageProperty = DependencyProperty.RegisterAttached(
        "Language",
        typeof(string),
        typeof(TextRangeClearAllPropertiesParityTests),
        new FrameworkPropertyMetadata("default"));

    /// <summary>An unrelated property named Language is cleared with other local values.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CustomLanguageIsCleared()
    {
        var run = new Run("abcd");
        run.SetValue(CustomLanguageProperty, "custom-language");
        _ = new FlowDocument(new Paragraph(run));
        new TextRange(run.ContentStart, run.ContentEnd).ClearAllProperties();
        await Assert.That(run.ReadLocalValue(CustomLanguageProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(run.Text).IsEqualTo("abcd");
    }

    /// <summary>Checks the public WPF method shape.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PublicMethodMatchesNative()
    {
        var method = typeof(TextRange).GetMethod(nameof(TextRange.ClearAllProperties), Type.EmptyTypes);
        await Assert.That(method).IsNotNull();
        await Assert.That(method!.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(method.IsVirtual).IsFalse();
    }

    /// <summary>A collapsed selection leaves inline properties and structure intact.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CollapsedRangeDoesNotClearProperties()
    {
        var run = CreateRun("abcd");
        var span = new Span(run) { FontStyle = FontStyles.Italic };
        var paragraph = new Paragraph(span);
        _ = new FlowDocument(paragraph);
        var caret = run.ContentStart.GetPositionAtOffset(1)!;
        var range = new TextRange(caret, caret);
        var changed = 0;
        range.Changed += (_, _) => changed++;
        range.ClearAllProperties();
        await Assert.That(run.Parent).IsSameReferenceAs(span);
        await Assert.That(span.Parent).IsSameReferenceAs(paragraph);
        await Assert.That(run.FontWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(run.Name).IsEqualTo(OriginalName);
        await Assert.That(run.GetValue(CustomProperty)).IsEqualTo(CustomValue);
        await Assert.That(changed).IsEqualTo(0);
    }

    /// <summary>Whole selections clear every local property except text, retaining the run.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WholeRunClearsLocalValuesAndPreservesBlockProperties()
    {
        var run = CreateRun("abcd");
        var paragraph = new Paragraph(run) { FontSize = ParagraphFontSize, TextAlignment = TextAlignment.Right, Margin = new(MarginSize) };
        var document = new FlowDocument(paragraph) { FontSize = DocumentFontSize, Foreground = Brushes.Blue };
        var range = new TextRange(document.ContentStart, document.ContentEnd);
        var changed = 0;
        range.Changed += (_, _) => changed++;
        range.ClearAllProperties();
        range.ClearAllProperties();
        await Assert.That(paragraph.Inlines.FirstInline).IsSameReferenceAs(run);
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(1);
        await Assert.That(run.Text).IsEqualTo("abcd");
        await Assert.That(run.Name).IsEqualTo(string.Empty);
        await Assert.That(run.Tag).IsNull();
        await Assert.That(run.ToolTip).IsNull();
        await Assert.That(run.ReadLocalValue(CustomProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(run.ReadLocalValue(TextElement.FontWeightProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(run.ReadLocalValue(TextElement.ForegroundProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(run.FontSize).IsEqualTo(ParagraphFontSize);
        await Assert.That(paragraph.Margin).IsEqualTo(new(MarginSize));
        await Assert.That(paragraph.TextAlignment).IsEqualTo(TextAlignment.Right);
        await Assert.That(document.Foreground).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(document.FontSize).IsEqualTo(DocumentFontSize);
        await Assert.That(changed).IsEqualTo(0);
    }

    /// <summary>Selected inline wrappers disappear and adjacent runs coalesce into the first run.</summary>
    /// <param name="wrapper">The selected wrapper kind.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("span")]
    [Arguments("nested")]
    [Arguments("hyperlink")]
    [Arguments("adjacent")]
    public async Task WrappersAreUnwrappedAndAdjacentRunsMerged(string wrapper)
    {
        var first = new Run("ab") { FontWeight = FontWeights.Bold };
        var second = new Run("cd") { Foreground = Brushes.Red };
        Inline outer = wrapper switch
        {
            "span" => new Span(first) { Background = Brushes.Yellow },
            "nested" => new Bold(new Italic(first)),
            "hyperlink" => new Hyperlink(first) { NavigateUri = new("https://example.com") },
            _ => first,
        };
        var paragraph = new Paragraph(outer);
        paragraph.Inlines.Add(second);
        _ = new FlowDocument(paragraph);
        var range = new TextRange(first.ContentStart, second.ContentEnd);
        range.ClearAllProperties();
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(1);
        await Assert.That(paragraph.Inlines.FirstInline).IsSameReferenceAs(first);
        await Assert.That(first.Text).IsEqualTo("abcd");
        await Assert.That(second.Parent).IsNull();
        await Assert.That(first.FontWeight).IsEqualTo(FontWeights.Normal);
        await Assert.That(range.Text).IsEqualTo("abcd");
        if (outer is not Span)
        {
            return;
        }

        await Assert.That(outer.Parent).IsNull();
    }

    /// <summary>A partial selection splits formatting wrappers and retains unselected formatting.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PartialRunSplitsWrappersAroundSelectedText()
    {
        var run = CreateRun("abcd");
        var span = new Span(run) { FontStyle = FontStyles.Italic, Background = Brushes.Yellow };
        var paragraph = new Paragraph(span) { FontSize = ParagraphFontSize };
        _ = new FlowDocument(paragraph);
        var start = run.ContentStart.GetPositionAtOffset(1)!;
        var range = new TextRange(start, start.GetPositionAtOffset(SelectionLength)!);
        range.ClearAllProperties();
        var children = SnapshotInlines(paragraph);
        await Assert.That(children.Length).IsEqualTo(SplitInlineCount);
        await Assert.That(children[0]).IsSameReferenceAs(span);
        await Assert.That(run.Text).IsEqualTo("a");
        await Assert.That(run.Name).IsEqualTo(OriginalName);
        await Assert.That(run.FontWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(children[1].GetType()).IsEqualTo(typeof(Run));
        var selected = (Run)children[1];
        await Assert.That(selected.Text).IsEqualTo("bc");
        await Assert.That(selected.FontWeight).IsEqualTo(FontWeights.Normal);
        await Assert.That(selected.FontStyle).IsEqualTo(FontStyles.Normal);
        await Assert.That(selected.FontSize).IsEqualTo(ParagraphFontSize);
        await Assert.That(selected.ReadLocalValue(CustomProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(children[2].GetType()).IsEqualTo(typeof(Span));
        var suffixSpan = (Span)children[2];
        var suffix = (Run)suffixSpan.Inlines.FirstInline!;
        await Assert.That(suffix.Text).IsEqualTo("d");
        await Assert.That(suffix.Name).IsEqualTo(OriginalName);
        await Assert.That(suffix.GetValue(CustomProperty)).IsEqualTo(CustomValue);
        await Assert.That(suffixSpan.FontStyle).IsEqualTo(FontStyles.Italic);
        await Assert.That(range.Text).IsEqualTo("bc");
    }

    /// <summary>Clearing unformatted partial text normalizes back into the original run.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task UnformattedPartialRunRemainsMerged()
    {
        var run = new Run("abcd");
        var paragraph = new Paragraph(run);
        _ = new FlowDocument(paragraph);
        var start = run.ContentStart.GetPositionAtOffset(1)!;
        var range = new TextRange(start, start.GetPositionAtOffset(SelectionLength)!);
        range.ClearAllProperties();
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(1);
        await Assert.That(paragraph.Inlines.FirstInline).IsSameReferenceAs(run);
        await Assert.That(run.Text).IsEqualTo("abcd");
        await Assert.That(range.Text).IsEqualTo("bc");
    }

    /// <summary>Line breaks retain identity and prevent adjacent runs from merging.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LineBreakRetainsIdentityAndLosesLocalFormatting()
    {
        var first = new Run("ab") { FontWeight = FontWeights.Bold };
        var lineBreak = new LineBreak { FontSize = BreakFontSize };
        var second = new Run("cd") { Foreground = Brushes.Red };
        var paragraph = new Paragraph(first);
        paragraph.Inlines.Add(lineBreak);
        paragraph.Inlines.Add(second);
        _ = new FlowDocument(paragraph);
        var range = new TextRange(first.ContentStart, second.ContentEnd);
        range.ClearAllProperties();
        var children = SnapshotInlines(paragraph);
        await Assert.That(children.Length).IsEqualTo(SplitInlineCount);
        await Assert.That(children[0]).IsSameReferenceAs(first);
        await Assert.That(children[1]).IsSameReferenceAs(lineBreak);
        await Assert.That(children[2]).IsSameReferenceAs(second);
        await Assert.That(lineBreak.ReadLocalValue(TextElement.FontSizeProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(range.Text).IsEqualTo("ab\r\ncd");
    }

    /// <summary>An unread removed run resolves its deferred text from the emptied container.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task UnreadMergedRunHasEmptyDetachedText()
    {
        var first = new Run("abc") { FontWeight = FontWeights.Bold };
        var second = new Run("def") { FontWeight = FontWeights.Bold };
        var paragraph = new Paragraph(first);
        paragraph.Inlines.Add(second);
        _ = new FlowDocument(paragraph);
        var range = new TextRange(first.ContentStart, second.ContentEnd);
        range.ClearAllProperties();
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(1);
        await Assert.That(paragraph.Inlines.FirstInline).IsSameReferenceAs(first);
        await Assert.That(first.Text).IsEqualTo(MergedText);
        await Assert.That(second.Parent).IsNull();
        await Assert.That(second.Text).IsEqualTo(string.Empty);
        await Assert.That(second.ReadLocalValue(TextElement.FontWeightProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(range.Text).IsEqualTo(MergedText);
    }

    /// <summary>Merged run boundaries retain native offsets and pointer gravities.</summary>
    /// <param name="direction">The retained anchor gravity.</param>
    /// <param name="expectedOffsets">The native postmerge offset bitmap.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(LogicalDirection.Backward, "113555568818")]
    [Arguments(LogicalDirection.Forward, "223555568928")]
    public async Task MergedRunsRetainAnchors(LogicalDirection direction, string expectedOffsets)
    {
        var first = new Run("abc") { FontWeight = FontWeights.Bold };
        var second = new Run("def") { FontWeight = FontWeights.Bold };
        var paragraph = new Paragraph(first);
        paragraph.Inlines.Add(second);
        var document = new FlowDocument(paragraph);
        var start = first.ContentStart;
        var end = second.ContentEnd;
        TextPointer[] anchors =
        [
            first.ElementStart,
            first.ContentStart,
            first.ContentStart.GetPositionAtOffset(1)!,
            first.ContentEnd,
            first.ElementEnd,
            second.ElementStart,
            second.ContentStart,
            second.ContentStart.GetPositionAtOffset(1)!,
            second.ContentEnd,
            second.ElementEnd,
            start,
            end,
        ];
        for (var index = 0; index < anchors.Length; index++)
        {
            anchors[index] = anchors[index].GetPositionAtOffset(0, direction)!;
        }

        var range = new TextRange(start, end);
        await Assert.That(first.Text).IsEqualTo("abc");
        await Assert.That(second.Text).IsEqualTo("def");
        range.ClearAllProperties();
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(1);
        await Assert.That(paragraph.Inlines.FirstInline).IsSameReferenceAs(first);
        await Assert.That(first.Text).IsEqualTo(MergedText);
        await Assert.That(second.Text).IsEqualTo("def");
        await Assert.That(second.Parent).IsNull();
        await Assert.That(first.ReadLocalValue(TextElement.FontWeightProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(second.ReadLocalValue(TextElement.FontWeightProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(range.Text).IsEqualTo(MergedText);
        for (var index = 0; index < anchors.Length; index++)
        {
            var anchor = anchors[index];
            var expectedOffset = expectedOffsets[index] - '0';
            await Assert.That(document.ContentStart.GetOffsetToPosition(anchor)).IsEqualTo(expectedOffset);
            await Assert.That(anchor.LogicalDirection).IsEqualTo(direction);
            var expectedParent = expectedOffset is 1 or ParagraphEndOffset ? (object)paragraph : first;
            await Assert.That(anchor.Parent).IsSameReferenceAs(expectedParent);
        }
    }

    /// <summary>Copies direct children for stable structural assertions.</summary>
    /// <param name="paragraph">The paragraph to inspect.</param>
    /// <returns>The direct children.</returns>
    private static Inline[] SnapshotInlines(Paragraph paragraph)
    {
        var children = new Inline[paragraph.Inlines.Count];
        var index = 0;
        foreach (var inline in paragraph.Inlines)
        {
            children[index] = inline;
            index++;
        }

        return children;
    }

    /// <summary>Creates a run with formatting and unrelated local values.</summary>
    /// <param name="text">The run content.</param>
    /// <returns>The configured run.</returns>
    private static Run CreateRun(string text)
    {
        var run = new Run(text) { FontWeight = FontWeights.Bold, Foreground = Brushes.Red, FontSize = RunFontSize, Name = OriginalName, Tag = "tag", ToolTip = "tip" };
        run.SetValue(CustomProperty, CustomValue);
        return run;
    }
}

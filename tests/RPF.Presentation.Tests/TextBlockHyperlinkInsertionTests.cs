// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks the pinned WPF hyperlink child and insertion constructor cohort.</summary>
[NotInParallel]
public sealed partial class TextBlockHyperlinkInsertionTests
{
    /// <summary>The original text.</summary>
    private const string SourceText = "abcd";

    /// <summary>The text before the insertion point.</summary>
    private const string PrefixText = "ab";

    /// <summary>The text after the insertion point.</summary>
    private const string SuffixText = "cd";

    /// <summary>The inserted child text.</summary>
    private const string InsertedText = "XY";

    /// <summary>The complete text after insertion.</summary>
    private const string ResultText = "abXYcd";

    /// <summary>The original final character selected across insertion.</summary>
    private const string SelectedText = "d";

    /// <summary>The enabled hyperlink theme foreground.</summary>
    private static readonly Color LinkColor = Color.FromRgb(0, 102, 204);

    /// <summary>Null positions preserve detached ownership and both overloads accept null children.</summary>
    /// <param name="childOnly">Whether to use the existing child-only overload.</param>
    /// <param name="nullChild">Whether to supply no child.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task DetachedConstructorsKeepOptionalChildAndClassDefaults(bool childOnly, bool nullChild)
    {
        Inline? child = nullChild ? null : new Run(InsertedText);
        var link = childOnly ? new Hyperlink(child) : new Hyperlink(child, null);
        await Assert.That(link.Parent).IsNull();
        await Assert.That(link.Inlines.Count).IsEqualTo(nullChild ? 0 : 1);
        await CheckClassDefaults(link);
        if (child is null)
        {
            return;
        }

        await Assert.That(link.Inlines[0]).IsSameReferenceAs(child);
        await Assert.That(child.Parent).IsSameReferenceAs(link);
        await Assert.That(((Run)child).Text).IsEqualTo(InsertedText);
    }

    /// <summary>A positioned child splits the run and retains live trailing anchors.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PositionedChildPreservesSplitFormattingAndLiveAnchors()
    {
        const double SourceFontSize = 23;
        const int FinalInlineCount = 3;
        const int AddedSymbols = 8;
        var source = new Run(SourceText) { FontSize = SourceFontSize, FontWeight = FontWeights.Bold, Foreground = Brushes.Red };
        var paragraph = new Paragraph(source);
        var document = new FlowDocument(paragraph);
        var position = source.ContentStart.GetPositionAtOffset(PrefixText.Length)!;
        var backward = position.GetPositionAtOffset(0, LogicalDirection.Backward)!;
        var forward = position.GetPositionAtOffset(0, LogicalDirection.Forward)!;
        var trailing = source.ContentEnd.GetPositionAtOffset(-SelectedText.Length)!;
        var selection = new TextSelection(trailing, source.ContentEnd);
        var oldOffset = document.ContentStart.GetOffsetToPosition(trailing);
        var child = new Run(InsertedText);
        var link = new Hyperlink(child, position);
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(FinalInlineCount);
        await Assert.That(paragraph.Inlines[0]).IsSameReferenceAs(source);
        await Assert.That(paragraph.Inlines[1]).IsSameReferenceAs(link);
        await Assert.That(link.Parent).IsSameReferenceAs(paragraph);
        await Assert.That(link.Inlines[0]).IsSameReferenceAs(child);
        await Assert.That(child.Parent).IsSameReferenceAs(link);
        await Assert.That(source.Text).IsEqualTo(PrefixText);
        var suffix = (Run)paragraph.Inlines[^1];
        await Assert.That(suffix.Text).IsEqualTo(SuffixText);
        await Assert.That(suffix.FontSize).IsEqualTo(SourceFontSize);
        await Assert.That(suffix.FontWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(((SolidColorBrush)suffix.Foreground!).Color).IsEqualTo(Colors.Red);
        await Assert.That(backward.GetTextInRun(LogicalDirection.Backward)).IsEqualTo(PrefixText);
        await Assert.That(forward.GetTextInRun(LogicalDirection.Forward)).IsEqualTo(SuffixText);
        await Assert.That(backward.CompareTo(link.ElementStart)).IsLessThan(0);
        await Assert.That(forward.CompareTo(link.ElementEnd)).IsGreaterThan(0);
        await Assert.That(selection.Text).IsEqualTo(SelectedText);
        await Assert.That(selection.Start.CompareTo(trailing)).IsEqualTo(0);
        await Assert.That(trailing.Parent).IsSameReferenceAs(suffix);
        await Assert.That(document.ContentStart.GetOffsetToPosition(trailing)).IsEqualTo(oldOffset + AddedSymbols);
        await Assert.That(ReadText(paragraph)).IsEqualTo(ResultText);
        await CheckClassDefaults(link);
    }

    /// <summary>Document observers receive one change after content and class defaults are initialized.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DocumentObserverSeesOneInitializedInsertion()
    {
        const int FinalInlineCount = 3;
        var source = new Run(SourceText);
        var paragraph = new Paragraph(source);
        var document = new FlowDocument(paragraph);
        var child = new Run(InsertedText);
        var texts = new List<string>();
        var initialized = new List<bool>();
        document.Changed += (_, _) =>
        {
            texts.Add(ReadText(paragraph));
            initialized.Add(paragraph.Inlines.Count == FinalInlineCount
                && paragraph.Inlines[1] is Hyperlink { Inlines.Count: 1 } link
                && ReferenceEquals(link.Inlines[0], child)
                && ReferenceEquals(child.Parent, link)
                && link.TextDecorations is { Count: 1 } decorations
                && decorations[0].Location == TextDecorationLocation.Underline
                && link.Foreground is SolidColorBrush brush && brush.Color == LinkColor);
        };

        _ = new Hyperlink(child, source.ContentStart.GetPositionAtOffset(PrefixText.Length)!);
        await Assert.That(texts.Count).IsEqualTo(1);
        await Assert.That(texts[0]).IsEqualTo(ResultText);
        await Assert.That(initialized[0]).IsTrue();
    }

    /// <summary>Content and element edges retain their distinct insertion parents for either gravity.</summary>
    /// <param name="edge">The symbol boundary.</param>
    /// <param name="direction">The live pointer gravity.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(nameof(Span.ContentStart), LogicalDirection.Backward)]
    [Arguments(nameof(Span.ContentStart), LogicalDirection.Forward)]
    [Arguments(nameof(Span.ContentEnd), LogicalDirection.Backward)]
    [Arguments(nameof(Span.ContentEnd), LogicalDirection.Forward)]
    [Arguments(nameof(Span.ElementStart), LogicalDirection.Backward)]
    [Arguments(nameof(Span.ElementStart), LogicalDirection.Forward)]
    [Arguments(nameof(Span.ElementEnd), LogicalDirection.Backward)]
    [Arguments(nameof(Span.ElementEnd), LogicalDirection.Forward)]
    public async Task SpanSymbolEdgesChooseContentOrSiblingOwner(string edge, LogicalDirection direction)
    {
        const int FinalCount = 2;
        var original = new Run(PrefixText);
        var span = new Span(original);
        var paragraph = new Paragraph(span);
        _ = new FlowDocument(paragraph);
        var position = Edge(span, edge).GetPositionAtOffset(0, direction)!;
        var child = new Run(InsertedText);
        var link = new Hyperlink(child, position);
        var inside = edge is nameof(Span.ContentStart) or nameof(Span.ContentEnd);
        var atStart = edge is nameof(Span.ContentStart) or nameof(Span.ElementStart);
        var collection = inside ? span.Inlines : paragraph.Inlines;
        await Assert.That(link.Parent).IsSameReferenceAs(inside ? span : (DependencyObject)paragraph);
        await Assert.That(collection.Count).IsEqualTo(FinalCount);
        await Assert.That(collection[atStart ? 0 : 1]).IsSameReferenceAs(link);
        await Assert.That(collection[atStart ? 1 : 0]).IsSameReferenceAs(inside ? original : (Inline)span);
        await Assert.That(child.Parent).IsSameReferenceAs(link);
        await Assert.That(ReadText(paragraph)).IsEqualTo(atStart ? "XYab" : "abXY");
    }

    /// <summary>Positioned empty hyperlinks retain their element and navigation behavior.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NullChildAtPositionCreatesEmptyNavigableSibling()
    {
        const string TargetName = "details";
        var source = new Run(PrefixText);
        var paragraph = new Paragraph(source);
        _ = new FlowDocument(paragraph);
        var link = new Hyperlink((Inline)null!, source.ElementEnd)
        {
            NavigateUri = new("https://example.com/details"),
            TargetName = TargetName,
        };
        var destinations = new List<Uri>();
        var targets = new List<string>();
        link.RequestNavigate += (_, args) =>
        {
            destinations.Add(args.Uri);
            targets.Add(args.Target);
        };
        link.DoClick();
        await Assert.That(link.Parent).IsSameReferenceAs(paragraph);
        await Assert.That(link.Inlines.Count).IsEqualTo(0);
        await Assert.That(ReadText(paragraph)).IsEqualTo(PrefixText);
        await Assert.That(destinations.Count).IsEqualTo(1);
        await Assert.That(destinations[0]).IsEqualTo(link.NavigateUri);
        await Assert.That(targets[0]).IsEqualTo(TargetName);
    }

    /// <summary>Checks hyperlink class formatting without introducing local values; a hyperlink takes its theme style once it is initialized.</summary>
    /// <param name="link">The detached hyperlink.</param>
    /// <returns>The assertions.</returns>
    private static async Task CheckClassDefaults(Hyperlink link)
    {
        if (!link.IsInitialized)
        {
            await Assert.That(link.HasLocalValue(TextElement.ForegroundProperty)).IsFalse();
            await Assert.That(link.HasLocalValue(Inline.TextDecorationsProperty)).IsFalse();
            return;
        }

        await Assert.That(((SolidColorBrush)link.Foreground!).Color).IsEqualTo(LinkColor);
        await Assert.That(link.TextDecorations).IsNotNull();
        await Assert.That(link.TextDecorations!.Count).IsEqualTo(1);
        await Assert.That(link.TextDecorations[0].Location).IsEqualTo(TextDecorationLocation.Underline);
        await Assert.That(link.HasLocalValue(TextElement.ForegroundProperty)).IsFalse();
        await Assert.That(link.HasLocalValue(Inline.TextDecorationsProperty)).IsFalse();
    }

    /// <summary>Reads content without paragraph terminators.</summary>
    /// <param name="paragraph">The test paragraph.</param>
    /// <returns>The content text.</returns>
    private static string ReadText(Paragraph paragraph) => new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text;

    /// <summary>Retrieves a symbol edge without collapsing it to a text offset.</summary>
    /// <param name="span">The boundary owner.</param>
    /// <param name="edge">The public boundary name.</param>
    /// <returns>The pointer.</returns>
    private static TextPointer Edge(Span span, string edge) => edge switch
    {
        nameof(Span.ContentStart) => span.ContentStart,
        nameof(Span.ContentEnd) => span.ContentEnd,
        nameof(Span.ElementStart) => span.ElementStart,
        nameof(Span.ElementEnd) => span.ElementEnd,
        _ => throw new ArgumentOutOfRangeException(nameof(edge)),
    };
}

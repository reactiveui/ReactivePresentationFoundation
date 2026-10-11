// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Reflection;
using System.Windows.Documents;
using static RPF.Presentation.Tests.RichTextBoxStructuralKeyScenarios;

namespace RPF.Presentation.Tests;

/// <summary>
/// Compares the lookups that find the paragraph of a caret or a selection and the deletion of a range of text with the lookups over the segments of the whole document that
/// they replace, at every offset of documents with lists, tables, sections, figures, floaters and block containers.
/// </summary>
[NotInParallel]
public sealed class RichTextBoxParagraphLookupTests
{
    /// <summary>The number of offsets after the end of the text that are tried, which a caret never has but a caller may pass.</summary>
    private const int BeyondTheEnd = 3;

    /// <summary>The widest range that every start offset is deleted with, and the step of the wider ranges.</summary>
    private const int NarrowRange = 12;

    /// <summary>The number of differences that a failure lists.</summary>
    private const int ListedDifferences = 3;

    /// <summary>The flags that find a member whatever its visibility.</summary>
    private const BindingFlags AnyMember = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>The lists editing type.</summary>
    private static readonly Type Lists = typeof(FlowDocument).Assembly.GetType("System.Windows.Documents.TextEditorLists")!;

    /// <summary>The type that deletes ranges and joins paragraphs.</summary>
    private static readonly Type Paragraphs = typeof(FlowDocument).Assembly.GetType("System.Windows.Documents.TextRangeEditParagraphs")!;

    /// <summary>Gets the names of the sample documents.</summary>
    /// <returns>The names.</returns>
    public static IEnumerable<string> DocumentNames() => Documents;

    /// <summary>The paragraphs of a selection are the ones that the whole document list of paragraphs gives, for every start and end.</summary>
    /// <param name="name">The name of the document.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(DocumentNames))]
    public async Task FindParagraphsEqualsTheWholeDocumentLookup(string name)
    {
        var document = CreateDocument(name);
        var length = Length(document);
        var spans = OldSpans(document);
        var names = Names(document);
        var differences = new List<string>();
        for (var start = 0; start <= length + BeyondTheEnd; start++)
        {
            for (var end = start; end <= length + BeyondTheEnd; end++)
            {
                var expected = OldFindParagraphs(spans, names, start, end);
                var actual = FindLocal(names, document, start, end);
                if (expected != actual)
                {
                    differences.Add($"{start}-{end}: {expected} != {actual}");
                }
            }
        }

        await Assert.That(differences.Count).IsEqualTo(0).Because(string.Join("; ", differences.GetRange(0, Math.Min(differences.Count, ListedDifferences))));
    }

    /// <summary>The offsets that start a paragraph are the ones that the whole document list of paragraphs gives.</summary>
    /// <param name="name">The name of the document.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(DocumentNames))]
    public async Task IsAtParagraphStartEqualsTheWholeDocumentLookup(string name)
    {
        var document = CreateDocument(name);
        var length = Length(document);
        var spans = OldSpans(document);
        var differences = new List<int>();
        for (var offset = 0; offset <= length + BeyondTheEnd; offset++)
        {
            var index = OldIndexAt(spans, offset);
            var expected = index >= 0 && spans[index].Start == offset;
            var actual = (bool)Lists.GetMethod("IsAtParagraphStart", AnyMember)!.Invoke(null, [document, offset])!;
            if (expected != actual)
            {
                differences.Add(offset);
            }
        }

        await Assert.That(differences.Count).IsEqualTo(0).Because(string.Join(", ", differences.GetRange(0, Math.Min(differences.Count, ListedDifferences))));
    }

    /// <summary>Deleting a range from the segments around it leaves the same document as deleting it from the segments of the whole document, for every range.</summary>
    /// <param name="name">The name of the document.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(DocumentNames))]
    public async Task DeleteRangeEqualsDeletingFromTheWholeDocument(string name)
    {
        var length = Length(CreateDocument(name));
        var differences = new List<string>();
        for (var start = 0; start <= length; start++)
        {
            for (var end = start + 1; end <= length; end += end - start < NarrowRange ? 1 : NarrowRange)
            {
                var local = CreateDocument(name);
                var whole = CreateDocument(name);
                _ = Paragraphs.GetMethod("DeleteRange", AnyMember)!.Invoke(null, [local, start, end]);
                _ = Paragraphs.GetMethod("DeleteSegments", AnyMember)!.Invoke(null, [Segments(whole), start, end]);
                var expected = DescribeResult(whole);
                var actual = DescribeResult(local);
                if (expected != actual)
                {
                    differences.Add($"{start}-{end}: {expected} != {actual}");
                }
            }
        }

        await Assert.That(differences.Count).IsEqualTo(0).Because(string.Join("; ", differences.GetRange(0, Math.Min(differences.Count, ListedDifferences))));
    }

    /// <summary>Creates a document with the blocks of a sample document.</summary>
    /// <param name="name">The name of the document.</param>
    /// <returns>The document.</returns>
    private static FlowDocument CreateDocument(string name)
    {
        var document = new FlowDocument();
        foreach (var block in CreateBlocks(name))
        {
            document.Blocks.Add(block);
        }

        return document;
    }

    /// <summary>Gets the length of the text that the segments of a document hold, which is the offset after the last segment.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The number of characters.</returns>
    private static int Length(FlowDocument document)
    {
        var length = 0;
        foreach (var segment in (IEnumerable)Segments(document))
        {
            var type = segment.GetType();
            length = (int)type.GetProperty("Start", AnyMember)!.GetValue(segment)! + ((string)type.GetProperty("Text", AnyMember)!.GetValue(segment)!).Length;
        }

        return length;
    }

    /// <summary>Describes the text and the structure that remain after a deletion.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The description.</returns>
    private static string DescribeResult(FlowDocument document) => $"{Escape(new TextRange(document.ContentStart, document.ContentEnd).Text)} {DescribeDocument(document)}";

    /// <summary>Lists the segments of a document, which is the list that the lookups walked before they were made local.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The list of segments.</returns>
    private static object Segments(FlowDocument document) => typeof(FlowDocument).GetMethod("GetSegments", AnyMember, Type.EmptyTypes)!.Invoke(document, null)!;

    /// <summary>Finds the paragraphs of a selection with the lookup of the code under test.</summary>
    /// <param name="names">The index of every paragraph of the document in reading order.</param>
    /// <param name="document">The document.</param>
    /// <param name="start">The first offset.</param>
    /// <param name="end">The offset after the selection.</param>
    /// <returns>A description of the paragraphs, or null when there is none.</returns>
    private static string? FindLocal(Dictionary<Paragraph, int> names, FlowDocument document, int start, int end)
    {
        if (Lists.GetMethod("FindParagraphs", AnyMember)!.Invoke(null, [document, start, end]) is not { } range)
        {
            return null;
        }

        var type = range.GetType();
        var first = (Paragraph)type.GetProperty("First", AnyMember)!.GetValue(range)!;
        var last = (Paragraph)type.GetProperty("Last", AnyMember)!.GetValue(range)!;
        var ends = (bool)type.GetProperty("EndsAtParagraphEnd", AnyMember)!.GetValue(range)!;
        return $"{names[first]}..{names[last]} {ends}";
    }

    /// <summary>Finds the paragraphs of a selection in the list of the paragraphs of the whole document, as the lookup did before it was made local.</summary>
    /// <param name="spans">The paragraphs of the document with their offsets.</param>
    /// <param name="names">The index of every paragraph of the document in reading order.</param>
    /// <param name="start">The first offset.</param>
    /// <param name="end">The offset after the selection.</param>
    /// <returns>A description of the paragraphs, or null when there is none.</returns>
    private static string? OldFindParagraphs(List<(Paragraph Paragraph, int Start, int End)> spans, Dictionary<Paragraph, int> names, int start, int end)
    {
        var first = OldIndexAt(spans, start);
        if (first < 0)
        {
            return null;
        }

        var last = first;
        if (end > start)
        {
            for (var index = first + 1; index < spans.Count && spans[index].Start < end; index++)
            {
                last = index;
            }
        }

        return $"{names[spans[first].Paragraph]}..{names[spans[last].Paragraph]} {end >= spans[last].End}";
    }

    /// <summary>Numbers the paragraphs of a document in reading order.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The index of every paragraph.</returns>
    private static Dictionary<Paragraph, int> Names(FlowDocument document)
    {
        var names = new Dictionary<Paragraph, int>();
        foreach (var span in OldSpans(document))
        {
            names[span.Paragraph] = names.Count;
        }

        return names;
    }

    /// <summary>Lists the paragraphs of a document with their offsets from the segments of the whole document.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The spans in reading order.</returns>
    private static List<(Paragraph Paragraph, int Start, int End)> OldSpans(FlowDocument document)
    {
        const int separatorLength = 2;
        var spans = new List<(Paragraph, int, int)>();
        var start = 0;
        foreach (var segment in (IEnumerable)Segments(document))
        {
            var type = segment.GetType();
            var element = type.GetProperty("Element", AnyMember)!.GetValue(segment);
            var segmentStart = (int)type.GetProperty("Start", AnyMember)!.GetValue(segment)!;
            var text = (string)type.GetProperty("Text", AnyMember)!.GetValue(segment)!;
            if (element is BlockUIContainer)
            {
                start = segmentStart + text.Length;
                continue;
            }

            if (!(bool)type.GetProperty("IsParagraphBreak", AnyMember)!.GetValue(segment)!)
            {
                continue;
            }

            spans.Add(((Paragraph)type.GetProperty(nameof(Paragraph), AnyMember)!.GetValue(segment)!, start, segmentStart));
            start = segmentStart + separatorLength;
        }

        return spans;
    }

    /// <summary>Finds the span that contains an offset in the list of the whole document.</summary>
    /// <param name="spans">The spans.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>The index of the span, or minus one when there is none.</returns>
    private static int OldIndexAt(List<(Paragraph Paragraph, int Start, int End)> spans, int offset)
    {
        for (var index = 0; index < spans.Count; index++)
        {
            if (spans[index].End >= offset)
            {
                return index;
            }
        }

        return spans.Count - 1;
    }
}

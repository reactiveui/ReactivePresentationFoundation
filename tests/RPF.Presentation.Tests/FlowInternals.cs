// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Reads and sets the internal counters of the flow document layout and pagination that the tests of the shared layout and of the slices observe.</summary>
internal static class FlowInternals
{
    /// <summary>The flags that find a member whatever its visibility.</summary>
    private const BindingFlags AnyMember = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>The name of the type that paginates a flow document.</summary>
    private const string PaginatorTypeName = "System.Windows.Documents.FlowDocumentPaginator";

    /// <summary>Gets the number of document layouts that text boxes built on the current thread.</summary>
    internal static long LayoutBuildCount => (long)typeof(RichTextBox).GetProperty(nameof(LayoutBuildCount), AnyMember)!.GetValue(null)!;

    /// <summary>Gets the number of document clones that the current thread made, which editors make to remember the document for undo.</summary>
    internal static long DocumentCloneCount => (long)typeof(FlowDocument).GetProperty("CloneCount", AnyMember)!.GetValue(null)!;

    /// <summary>Gets the number of top level blocks that editors cloned on the current thread to remember the document for undo.</summary>
    internal static long BlockCloneCount => (long)typeof(FlowDocument).GetProperty(nameof(BlockCloneCount), AnyMember)!.GetValue(null)!;

    /// <summary>Gets the bytes that the current thread allocated to remember documents for editor history.</summary>
    internal static long CapturedBytes => (long)typeof(FlowDocument).GetProperty(nameof(CapturedBytes), AnyMember)!.GetValue(null)!;

    /// <summary>Gets the number of document topology snapshots that the current thread captured, which a change notification and the editing of a run capture.</summary>
    internal static long SymbolSnapshotBuildCount => (long)typeof(FlowDocument).Assembly.GetType("System.Windows.Documents.TextSymbolSnapshot")!.GetProperty("BuildCount", AnyMember)!.GetValue(null)!;

    /// <summary>Gets the number of document topology snapshots that the current thread built from the snapshot before an edit.</summary>
    internal static long IncrementalSymbolSnapshotCount =>
        (long)typeof(FlowDocument).Assembly.GetType("System.Windows.Documents.TextSymbolSnapshot")!.GetProperty("IncrementalBuildCount", AnyMember)!.GetValue(null)!;

    /// <summary>Gets the number of layouts that text boxes on the current thread brought up to date by laying out only the blocks that an edit replaced.</summary>
    internal static long UpdatedLayoutCount => (long)typeof(RichTextBox).GetProperty(nameof(UpdatedLayoutCount), AnyMember)!.GetValue(null)!;

    /// <summary>Gets the number of times that the current thread built the text of a document.</summary>
    internal static long PlainTextBuildCount => (long)typeof(FlowDocument).GetProperty(nameof(PlainTextBuildCount), AnyMember)!.GetValue(null)!;

    /// <summary>Gets the number of top level blocks that block layouts laid out on the current thread.</summary>
    internal static long LaidOutBlockCount => (long)typeof(RichTextBox).GetProperty(nameof(LaidOutBlockCount), AnyMember)!.GetValue(null)!;

    /// <summary>Gets the number of units of laid out documents that text boxes described to the planner of the pages on the current thread.</summary>
    internal static long DescribedUnitCount => (long)typeof(RichTextBox).GetProperty(nameof(DescribedUnitCount), AnyMember)!.GetValue(null)!;

    /// <summary>Gets the number of editors with a copy of a document that the paginators created on the current thread.</summary>
    internal static long DocumentHostCount =>
        (long)typeof(FlowDocument).Assembly.GetType(PaginatorTypeName)!.GetProperty(nameof(DocumentHostCount), AnyMember)!.GetValue(null)!;

    /// <summary>Gets the number of top level blocks that the paginators copied on the current thread.</summary>
    internal static long CopiedBlockCount =>
        (long)typeof(FlowDocument).Assembly.GetType(PaginatorTypeName)!.GetProperty(nameof(CopiedBlockCount), AnyMember)!.GetValue(null)!;

    /// <summary>Gets the length of the text of a document, as the editor counts offsets.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The number of UTF-16 offsets.</returns>
    internal static int PlainTextLength(FlowDocument document) => GetPlainText(document).Length;

    /// <summary>Gets the plain text of a document, as the layout numbers its characters.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The text.</returns>
    internal static string GetPlainText(FlowDocument document) => (string)typeof(FlowDocument).GetProperty("PlainText", AnyMember)!.GetValue(document)!;

    /// <summary>Gets the number of symbols of the current topology snapshot of a document, which builds the snapshot when the content changed.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The number of symbols.</returns>
    internal static int SymbolCount(FlowDocument document)
    {
        var snapshot = typeof(FlowDocument).GetMethod("GetSymbolSnapshot", AnyMember)!.Invoke(document, null)!;
        return (int)snapshot.GetType().GetProperty(nameof(SymbolCount), AnyMember)!.GetValue(snapshot)!;
    }

    /// <summary>Sets the length of the slices that asynchronous requests of a flow document paginator run.</summary>
    /// <param name="paginator">The paginator of a flow document.</param>
    /// <param name="budget">The length of a slice.</param>
    internal static void SetSliceBudget(DocumentPaginator paginator, TimeSpan budget) =>
        paginator.GetType().GetProperty("SliceBudget", AnyMember)!.SetValue(paginator, budget);

    /// <summary>Gets the number of slices that asynchronous requests of a flow document paginator ran.</summary>
    /// <param name="paginator">The paginator of a flow document.</param>
    /// <returns>The number of slices.</returns>
    internal static int GetSliceCount(DocumentPaginator paginator) => (int)paginator.GetType().GetProperty("SliceCount", AnyMember)!.GetValue(paginator)!;

    /// <summary>Checks for a suspended fingerprint calculation.</summary>
    /// <param name="paginator">The source being repaginated.</param>
    /// <param name="candidate">Whether to inspect the newly computed layout.</param>
    /// <returns>Whether the corresponding fingerprint pass is active.</returns>
    internal static bool IsHashingPages(DocumentPaginator paginator, bool candidate) =>
        paginator.GetType().GetField(candidate ? "_candidatePass" : "_previousPass", AnyMember)!.GetValue(paginator) is not null;

    /// <summary>Reads the next page being compared without completing the pagination.</summary>
    /// <param name="paginator">The source being repaginated.</param>
    /// <returns>The page index, or minus one outside comparison.</returns>
    internal static int GetComparisonPage(DocumentPaginator paginator) =>
        (int)paginator.GetType().GetField("_nextComparison", AnyMember)!.GetValue(paginator)!;

    /// <summary>Reads the next unpublished column without forcing synchronous pagination.</summary>
    /// <param name="paginator">The paginator to inspect.</param>
    /// <returns>The column index, or minus one before grouping starts.</returns>
    internal static int GetGroupedColumns(DocumentPaginator paginator) =>
        (int)paginator.GetType().GetField("_groupedSlabs", AnyMember)!.GetValue(paginator)!;

    /// <summary>Checks whether a flow document paginator holds a pagination that was started and is not complete.</summary>
    /// <param name="paginator">The paginator of a flow document.</param>
    /// <returns>Whether a run is under way.</returns>
    internal static bool HasRun(DocumentPaginator paginator) => paginator.GetType().GetField("_run", AnyMember)!.GetValue(paginator) is not null;

    /// <summary>Sets how long a flow document paginator waits after the last edit before it repaginates in the background; a paginator without the setting ignores it.</summary>
    /// <param name="paginator">The paginator of a flow document.</param>
    /// <param name="delay">The time to wait.</param>
    internal static void SetRefreshDelay(DocumentPaginator paginator, TimeSpan delay) => paginator.GetType().GetProperty("RefreshDelay", AnyMember)?.SetValue(paginator, delay);

    /// <summary>Runs the next slice of the background repagination of a flow document paginator now, as the dispatcher does at background priority.</summary>
    /// <param name="paginator">The paginator of a flow document.</param>
    internal static void RunBackgroundSlice(DocumentPaginator paginator) => _ = paginator.GetType().GetMethod("RefreshInBackground", AnyMember)!.Invoke(paginator, null);

    /// <summary>Gets the number of top level blocks that the last pagination of a flow document paginator took from the pagination before.</summary>
    /// <param name="paginator">The paginator of a flow document.</param>
    /// <returns>The number of blocks.</returns>
    internal static int GetReusedBlocks(DocumentPaginator paginator) => (int)paginator.GetType().GetProperty("ReusedBlocks", AnyMember)!.GetValue(paginator)!;

    /// <summary>Gets the editor that holds the layout the next pagination of a flow document paginator continues from.</summary>
    /// <param name="paginator">The paginator of a flow document.</param>
    /// <returns>The editor, or null when the paginator keeps none.</returns>
    internal static object? GetKeptEditor(DocumentPaginator paginator) =>
        paginator.GetType().GetField("_baseline", AnyMember)!.GetValue(paginator) is { } baseline ? baseline.GetType().GetProperty("Host", AnyMember)!.GetValue(baseline) : null;

    /// <summary>Checks whether an editor of a pagination holds the comparison of its document with an earlier copy.</summary>
    /// <param name="editor">The editor.</param>
    /// <returns>Whether the editor holds it.</returns>
    internal static bool HoldsBlockMatch(object editor) => editor.GetType().GetField("_blockMatch", AnyMember)!.GetValue(editor) is not null;

    /// <summary>Gets the number of columns that the last pagination of a flow document paginator took from the pagination before.</summary>
    /// <param name="paginator">The paginator of a flow document.</param>
    /// <returns>The number of columns.</returns>
    internal static int GetReusedBands(DocumentPaginator paginator) => (int)paginator.GetType().GetProperty("ReusedBands", AnyMember)!.GetValue(paginator)!;

    /// <summary>Gets the number of the first page that the last pagination of a flow document paginator computed again.</summary>
    /// <param name="paginator">The paginator of a flow document.</param>
    /// <returns>The zero based page number.</returns>
    internal static int GetFirstChangedPage(DocumentPaginator paginator) => (int)paginator.GetType().GetProperty("FirstChangedPage", AnyMember)!.GetValue(paginator)!;

    /// <summary>Creates a second paginator for a document, which paginates the whole document the first time it is asked.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The paginator.</returns>
    internal static DocumentPaginator CreateFreshPaginator(FlowDocument document) =>
        (DocumentPaginator)Activator.CreateInstance(typeof(FlowDocument).Assembly.GetType(PaginatorTypeName)!, AnyMember, null, [document], null)!;

    /// <summary>Describes the columns that a flow document paginator cut the document into: the bands, their text ranges, what ended them and their holes.</summary>
    /// <param name="paginator">The paginator of a flow document.</param>
    /// <returns>One line for each column.</returns>
    internal static string DescribeColumns(DocumentPaginator paginator)
    {
        var slabs = (System.Collections.IEnumerable)paginator.GetType().GetField("_slabs", AnyMember)!.GetValue(paginator)!;
        var builder = new System.Text.StringBuilder();
        foreach (var slab in slabs)
        {
            var type = slab.GetType();
            _ = builder.Append(((double)type.GetProperty("Top", AnyMember)!.GetValue(slab)!).ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append(' ')
                .Append(((double)type.GetProperty("Bottom", AnyMember)!.GetValue(slab)!).ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append(' ')
                .Append(type.GetProperty("TextStart", AnyMember)!.GetValue(slab)).Append(' ')
                .Append(type.GetProperty("TextEnd", AnyMember)!.GetValue(slab)).Append(' ')
                .Append(type.GetProperty("EndedBy", AnyMember)!.GetValue(slab)).Append(' ');
            if (type.GetProperty("Holes", AnyMember)!.GetValue(slab) is int[] holes)
            {
                _ = builder.AppendJoin(',', holes);
            }

            _ = builder.AppendLine();
        }

        return builder.ToString();
    }
}

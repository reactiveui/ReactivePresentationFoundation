// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <content>Lays the document out in slices of time, for the paginator that must not block the dispatcher for the whole layout of a long document.</content>
public partial class RichTextBox
{
    /// <summary>Stores the layout that this text box built in slices, with what it was built for, which a layout of a later copy of the same content can continue from.</summary>
    private ContinuableLayout? _continuableLayout;

    /// <summary>Stores which blocks at the start of an earlier copy of the document match the blocks of the document of this text box.</summary>
    private BlockMatch? _blockMatch;

    /// <summary>Starts to lay the document out in slices; the layout is the one a measure of this text box at the same width would build.</summary>
    /// <param name="width">The width the document is laid out in.</param>
    /// <param name="earlier">The text box that laid out an earlier copy of the content, whose layout supplies the unchanged blocks at the start, or null to lay out every block.</param>
    /// <param name="ownBlocks">The number of blocks at the start that this text box laid out before and keeps, or a negative number to take blocks from <paramref name="earlier"/>.</param>
    /// <returns>The layout, which is built by repeated calls of <see cref="IncrementalLayout.Step"/>.</returns>
    internal IncrementalLayout BeginIncrementalLayout(double width, RichTextBox? earlier = null, int ownBlocks = -1) =>
        BeginIncrementalLayout(width, earlier?._continuableLayout, ownBlocks);

    /// <summary>Starts to lay the document out in slices with the blocks of a layout that an earlier pass of a pagination kept.</summary>
    /// <param name="width">The width the document is laid out in.</param>
    /// <param name="earlier">The layout that a text box kept for an earlier copy of the content, or null to lay out every block.</param>
    /// <returns>The layout, which is built by repeated calls of <see cref="IncrementalLayout.Step"/>.</returns>
    internal IncrementalLayout BeginIncrementalLayoutFrom(double width, KeptLayout? earlier) => BeginIncrementalLayout(width, earlier?.Value as ContinuableLayout, -1);

    /// <summary>Starts to lay the document out in slices with the blocks of the layout that this text box held before its document changed.</summary>
    /// <param name="width">The width the document is laid out in.</param>
    /// <param name="earlier">The layout that this text box kept before the blocks of its document after the first ones were replaced, or null to lay out every block.</param>
    /// <param name="sameBlocks">The number of top level blocks at the start of the document that were not replaced, or a negative number when <paramref name="earlier"/> is of another one.</param>
    /// <param name="tailBlocks">The number of top level blocks at the end that were not replaced, which can be taken over; the earlier layout is not used afterwards.</param>
    /// <returns>The layout, which is built by repeated calls of <see cref="IncrementalLayout.Step"/>.</returns>
    internal IncrementalLayout BeginIncrementalLayoutFrom(double width, KeptLayout? earlier, int sameBlocks, int tailBlocks) =>
        BeginIncrementalLayout(width, earlier?.Value as ContinuableLayout, -1, sameBlocks, tailBlocks);

    /// <summary>Gets the layout that this text box built in slices last, which a layout of a later copy of the same content can continue from.</summary>
    /// <returns>The layout, or null when the text box kept none.</returns>
    internal KeptLayout? GetKeptLayout() => _continuableLayout is { } kept ? new(kept) : null;

    /// <summary>Checks whether the layout that this text box built in slices last is still the layout of its document at a width.</summary>
    /// <param name="width">The width the document is laid out in.</param>
    /// <returns>Whether no input of the layout changed: the document, the measurement service, the scale and the text options.</returns>
    internal bool IsKeptLayoutCurrent(double width)
    {
        var document = Document;
        return _continuableLayout is { } kept && !document.HasActiveMutation && ReferenceEquals(kept.Layout.Document, document)
            && kept.Key == CaptureLayoutKey(document, Math.Max(1, width)) && ReferenceEquals(kept.Layout.Measurer, TextServices.Measurer)
            && BitConverter.DoubleToInt64Bits(kept.PixelsPerDip) == BitConverter.DoubleToInt64Bits(GetHostPixelsPerDip());
    }

    /// <summary>Checks whether the user interface elements that the kept layout holds still report the sizes that the layout was built with.</summary>
    /// <returns>Whether every element has the size it had.</returns>
    internal bool AreKeptElementsCurrent()
    {
        if (_continuableLayout is not { } kept || kept.Layout.Root is not { } root)
        {
            return false;
        }

        return root.AreChildrenCurrent() && AreStandInsCurrent(kept.Layout);
    }

    /// <summary>Lets go of the layout that this text box kept, because its document is about to change: a layout of the document as it was is of no use to a request for pages.</summary>
    internal void ForgetKeptLayout()
    {
        _continuableLayout = null;
        _adoptedLayout = null;
    }

    /// <summary>Lets go of the comparison with an earlier copy of the document, which would keep every earlier editor alive through the editor of the pagination before it.</summary>
    internal void ReleaseBlockMatch() => _blockMatch = null;

    /// <summary>Makes the kept layout the layout for the page this text box has now, after the page changed in a way no block of the layout reads.</summary>
    internal void RefreshKeptPage()
    {
        if (_continuableLayout is { } kept)
        {
            _continuableLayout = kept with { Page = PageContext };
            if (ReferenceEquals(_cachedLayout, kept.Layout))
            {
                _cachedLayoutPage = PageContext;
            }

            if (_adoptedLayout is { } adopted && ReferenceEquals(adopted.Layout, kept.Layout))
            {
                _adoptedLayout = adopted with { Page = PageContext };
            }
        }
    }

    /// <summary>Finds the last block at or before a block whose state a layout can continue from.</summary>
    /// <param name="checkpoints">The states before the blocks.</param>
    /// <param name="blocks">The index of the block to start at.</param>
    /// <returns>The index of the block, or zero when no state can be continued from.</returns>
    private static int FindUsableBlock(List<FlowLayoutCheckpoint> checkpoints, int blocks)
    {
        var count = blocks;
        while (count > 0 && !checkpoints[count].IsUsable)
        {
            count--;
        }

        return count;
    }

    /// <summary>Limits the blocks that are taken to those before the first block whose user interface element changed its size.</summary>
    /// <param name="root">The root box of the earlier layout.</param>
    /// <param name="blocks">The number of blocks that can be taken.</param>
    /// <returns>The number of blocks that can be taken when every element is measured again.</returns>
    private static int LimitByContainers(FlowBlockBox root, int blocks)
    {
        var count = Math.Min(blocks, root.Children.Count);
        for (var index = 0; index < count; index++)
        {
            if (!root.Children[index].AreChildrenCurrent())
            {
                return index;
            }
        }

        return blocks;
    }

    /// <summary>Limits the blocks that are taken to those whose layout read hints that are the same in both layouts.</summary>
    /// <param name="checkpoints">The states before the blocks of the earlier layout.</param>
    /// <param name="blocks">The number of blocks that can be taken.</param>
    /// <param name="hints">The hints of the layout that starts, or null.</param>
    /// <param name="earlier">The hints of the earlier layout, or null.</param>
    /// <returns>The number of blocks that can be taken; zero when the layouts start with other parts of figures in other columns.</returns>
    private static int LimitByHints(List<FlowLayoutCheckpoint> checkpoints, int blocks, FlowFigureHints? hints, FlowFigureHints? earlier)
    {
        if (blocks <= 0 || ReferenceEquals(hints, earlier))
        {
            return blocks;
        }

        // A block reads the place of the figures anchored in it, the parts of figures that flow into every column, and the cuts of the floaters in it.
        if (!FlowFigureHints.AreGhostsIdentical(hints, earlier))
        {
            return 0;
        }

        var difference = FlowFigureHints.FindFirstFigureDifference(hints, earlier);
        while (blocks > 0 && (checkpoints[blocks].TextOffset > difference || !FlowFigureHints.AreBreaksSameBefore(hints, earlier, checkpoints[blocks].FloaterOrdinal)))
        {
            blocks--;
        }

        return FindUsableBlock(checkpoints, blocks);
    }

    /// <summary>Checks whether a floater or figure is anchored in the first segments of a document.</summary>
    /// <param name="document">The document.</param>
    /// <param name="count">The number of segments to look at.</param>
    /// <returns>Whether an anchor is among them.</returns>
    private static bool HasAnchorsBefore(FlowDocument document, int count)
    {
        var segments = document.GetSegments();
        var end = Math.Min(count, segments.Count);
        for (var index = 0; index < end; index++)
        {
            if (segments[index].Element is AnchoredBlock)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Starts to lay the document out in slices.</summary>
    /// <param name="width">The width the document is laid out in.</param>
    /// <param name="earlier">The layout that an earlier layout kept, whose blocks at the start of the document supply the unchanged blocks, or null.</param>
    /// <param name="ownBlocks">The number of blocks at the start that this text box laid out before and keeps, or a negative number to take blocks from <paramref name="earlier"/>.</param>
    /// <param name="sameBlocks">The number of blocks at the start that stayed when the document changed, or a negative number when <paramref name="earlier"/> is of another text box.</param>
    /// <param name="tailBlocks">The number of blocks at the end that stayed when the document changed.</param>
    /// <returns>The layout, which is built by repeated calls of <see cref="IncrementalLayout.Step"/>.</returns>
    private IncrementalLayout BeginIncrementalLayout(double width, ContinuableLayout? earlier, int ownBlocks, int sameBlocks = -1, int tailBlocks = 0)
    {
        var layoutWidth = Math.Max(1, width);
        var document = Document;
        var measurer = TextServices.Measurer;
        var key = CaptureLayoutKey(document, layoutWidth);
        var invocation = ++_richLayoutInvocation;
        var page = PageContext;
        bool IsCurrent() => invocation == _richLayoutInvocation && IsRichSourceCurrent(document, key.Generation, measurer) && PageContext == page;
        var pixelsPerDip = GetHostPixelsPerDip();
        var builder = new FlowBlockLayoutBuilder(document, layoutWidth, measurer, IsCurrent, PageContext, pixelsPerDip);
        builder.KeepCheckpoints();
        var reused = TakeBlocks(builder, earlier, ownBlocks, sameBlocks, tailBlocks, in key, pixelsPerDip);
        if (reused < 0)
        {
            builder = new(document, layoutWidth, measurer, IsCurrent, PageContext, pixelsPerDip);
            builder.KeepCheckpoints();
            reused = 0;
        }

        return new(builder.LayoutBlocksUntil, () => CompleteIncrementalLayout(builder, key, pixelsPerDip), reused);
    }

    /// <summary>Takes the first blocks of an earlier layout into a builder: of this text box or of another one that held an earlier copy of the content.</summary>
    /// <param name="builder">The builder of the layout that starts.</param>
    /// <param name="earlier">The layout that an earlier layout kept, or null.</param>
    /// <param name="ownBlocks">The number of blocks that this text box keeps of its own layout, or a negative number.</param>
    /// <param name="sameBlocks">The number of blocks at the start of the document that stayed when the document of this text box changed, or a negative number.</param>
    /// <param name="tailBlocks">The number of blocks at the end of the document that stayed when the document of this text box changed.</param>
    /// <param name="key">The inputs of the layout that starts.</param>
    /// <param name="pixelsPerDip">The device scale of this text box.</param>
    /// <returns>The number of blocks taken; zero when none was taken, and negative when the builder must not be used.</returns>
    private int TakeBlocks(FlowBlockLayoutBuilder builder, ContinuableLayout? earlier, int ownBlocks, int sameBlocks, int tailBlocks, in RichLayoutKey key, double pixelsPerDip)
    {
        if (ownBlocks >= 0)
        {
            return TryContinueOwn(builder, in key, pixelsPerDip, ownBlocks);
        }

        if (earlier is null)
        {
            return 0;
        }

        return sameBlocks >= 0 ? TryContinueKept(builder, earlier, sameBlocks, tailBlocks, in key, pixelsPerDip) : TryContinue(builder, earlier, in key, pixelsPerDip);
    }

    /// <summary>Takes the blocks of an earlier layout of the same content into a builder, as far as the content and what the blocks read from the page did not change.</summary>
    /// <param name="builder">The builder of the layout that starts.</param>
    /// <param name="kept">The layout that an earlier layout kept.</param>
    /// <param name="key">The inputs of the layout that starts.</param>
    /// <param name="pixelsPerDip">The device scale of this text box.</param>
    /// <returns>The number of blocks taken; zero when no block could be taken and the builder is untouched, and negative when the builder must not be used.</returns>
    private int TryContinue(FlowBlockLayoutBuilder builder, ContinuableLayout kept, in RichLayoutKey key, double pixelsPerDip)
    {
        if (!kept.IsSameInputs(in key, pixelsPerDip) || !ReferenceEquals(kept.Layout.Measurer, TextServices.Measurer)
            || kept.Layout.Checkpoints is null || kept.Layout.Root is null || PageContext is null || kept.Page is null)
        {
            return 0;
        }

        var pairs = GetBlockMatch(kept.Layout.Document, out var matched);
        var blocks = CountTakenBlocks(kept, matched);
        if (blocks <= 0)
        {
            return 0;
        }

        return builder.ContinueFrom(kept.Layout, blocks, pairs) ? blocks : -1;
    }

    /// <summary>Takes the blocks of the layout that this text box held before the blocks of its document after the first ones were replaced, as they are.</summary>
    /// <param name="builder">The builder of the layout that starts.</param>
    /// <param name="kept">The layout that this text box held before the document changed.</param>
    /// <param name="sameBlocks">The number of blocks at the start that were not replaced.</param>
    /// <param name="tailBlocks">The number of blocks at the end that were not replaced, which the builder takes over when the blocks before them leave the state that they were laid out from.</param>
    /// <param name="key">The inputs of the layout that starts.</param>
    /// <param name="pixelsPerDip">The device scale of this text box.</param>
    /// <returns>The number of blocks taken; zero when no block could be taken and the builder is untouched, and negative when the builder must not be used.</returns>
    private int TryContinueKept(FlowBlockLayoutBuilder builder, ContinuableLayout kept, int sameBlocks, int tailBlocks, in RichLayoutKey key, double pixelsPerDip)
    {
        if (!CanContinueKept(kept, in key, pixelsPerDip))
        {
            return 0;
        }

        var blocks = CountTakenBlocks(kept, sameBlocks);
        if (CanAdoptLists(kept, blocks, tailBlocks))
        {
            // The kept layout is of the document before the change, so the text box drops it as its layout before the new layout changes its lists.
            if (ReferenceEquals(_cachedLayout, kept.Layout))
            {
                DiscardCachedLayout();
            }

            builder.AdoptLists(kept.Layout);
        }

        if (blocks > 0 && !builder.ContinueFromOwn(kept.Layout, blocks))
        {
            return -1;
        }

        if (tailBlocks > 0 && CanTakeTail(kept))
        {
            builder.TakeTailFrom(kept.Layout, tailBlocks);
        }

        return Math.Max(blocks, 0);
    }

    /// <summary>Checks whether a layout that this text box kept is of its document as it is now, laid out with the inputs of now, with states and a page context.</summary>
    /// <param name="kept">The kept layout.</param>
    /// <param name="key">The inputs of the layout that starts.</param>
    /// <param name="pixelsPerDip">The device scale of this text box.</param>
    /// <returns>Whether the layout that starts can take blocks of the kept layout as they are.</returns>
    private bool CanContinueKept(ContinuableLayout kept, in RichLayoutKey key, double pixelsPerDip) =>
        ReferenceEquals(kept.Layout.Document, Document) && kept.IsSameInputs(in key, pixelsPerDip) && ReferenceEquals(kept.Layout.Measurer, TextServices.Measurer)
        && kept.Layout.Checkpoints is not null && kept.Layout.Root is not null && PageContext is not null && kept.Page is not null;

    /// <summary>Checks whether the layout that starts can take the glyph and chunk lists of a kept layout over and change them in place instead of copying them.</summary>
    /// <param name="kept">The kept layout, which this text box laid out for its document before the document changed.</param>
    /// <param name="blocks">The number of blocks at the start that the layout takes.</param>
    /// <param name="tailBlocks">The number of blocks at the end that the layout may take over.</param>
    /// <returns>
    /// Whether the layout takes blocks of the kept layout and the kept layout is of an earlier generation of the document, so that this text box no longer hands it out
    /// as its layout; the paginator lets go of the kept layout before the document changes and continues each pass from the kept layout of that pass once.
    /// </returns>
    private bool CanAdoptLists(ContinuableLayout kept, int blocks, int tailBlocks) =>
        (blocks > 0 || tailBlocks > 0) && kept.Layout.Generation != Document.LayoutGeneration;

    /// <summary>Checks whether the blocks at the end of a kept layout can be taken over by a layout for the page context of now.</summary>
    /// <param name="kept">The kept layout, which has a page context.</param>
    /// <returns>Whether both layouts are for the same page without figure hints, the only way the blocks read the page apart from the state that the blocks before them leave.</returns>
    private bool CanTakeTail(ContinuableLayout kept) => PageContext is { Hints: null } page && kept.Page is { Hints: null } && kept.HasSamePage(in page);

    /// <summary>Counts the blocks of an earlier layout that stand in for the blocks of the layout that starts.</summary>
    /// <param name="kept">The layout that an earlier layout kept, with checkpoints, a root box and a page.</param>
    /// <param name="matched">The number of blocks at the start that the two copies of the document have in common.</param>
    /// <returns>The number of blocks whose layout does not depend on what differs: the content, the user interface elements, the hints and the page.</returns>
    private int CountTakenBlocks(ContinuableLayout kept, int matched)
    {
        var checkpoints = kept.Layout.Checkpoints!;
        var page = PageContext!.Value;
        var blocks = FindUsableBlock(checkpoints, Math.Min(matched, Math.Min(checkpoints.Count, Document.Blocks.Count) - 1));
        blocks = LimitByContainers(kept.Layout.Root!, blocks);
        blocks = FindUsableBlock(checkpoints, LimitByStandIns(kept.Layout, blocks));
        blocks = LimitByHints(checkpoints, blocks, page.Hints, kept.Page!.Value.Hints);
        if (blocks <= 0 || kept.HasSamePage(in page))
        {
            return blocks;
        }

        // A page that is another size changes nothing that the blocks before the first anchored block read.
        return HasAnchorsBefore(kept.Layout.Document, checkpoints[blocks].SegmentIndex) ? 0 : blocks;
    }

    /// <summary>Matches the blocks at the start of an earlier copy of the document with the blocks of the document of this text box.</summary>
    /// <param name="older">The earlier copy.</param>
    /// <param name="blocks">Receives the number of blocks at the start that are the same.</param>
    /// <returns>The element of this text box for each element of the blocks that are the same.</returns>
    private Dictionary<DependencyObject, DependencyObject> GetBlockMatch(FlowDocument older, out int blocks)
    {
        var document = Document;
        if (_blockMatch is { } known && ReferenceEquals(known.Older, older) && ReferenceEquals(known.Newer, document) && known.Generation == document.LayoutGeneration)
        {
            blocks = known.Blocks;
            return known.Pairs;
        }

        var pairs = new Dictionary<DependencyObject, DependencyObject>(ReferenceEqualityComparer.Instance);
        blocks = FlowCloneMatcher.MatchBlocks(older, document, pairs);
        _blockMatch = new(older, document, document.LayoutGeneration, blocks, pairs);
        return pairs;
    }

    /// <summary>Takes the first blocks of the layout this text box built before into a builder, when only floaters are cut differently.</summary>
    /// <param name="builder">The builder of the layout that starts.</param>
    /// <param name="key">The inputs of the layout that starts.</param>
    /// <param name="pixelsPerDip">The device scale of this text box.</param>
    /// <param name="blocks">The number of blocks that stay.</param>
    /// <returns>The number of blocks taken; zero when no block could be taken and the builder is untouched, and negative when the builder must not be used.</returns>
    private int TryContinueOwn(FlowBlockLayoutBuilder builder, in RichLayoutKey key, double pixelsPerDip, int blocks)
    {
        if (blocks <= 0 || _continuableLayout is not { } kept || kept.Key != key || !kept.IsSameKind(in key, pixelsPerDip, PageContext)
            || kept.Layout.Checkpoints is not { } checkpoints)
        {
            return 0;
        }

        var count = FindUsableBlock(checkpoints, Math.Min(blocks, checkpoints.Count - 1));
        if (count <= 0 || !ReferenceEquals(kept.Layout.Measurer, TextServices.Measurer))
        {
            return 0;
        }

        return builder.ContinueFromOwn(kept.Layout, count) ? count : -1;
    }

    /// <summary>Completes a layout that was built in slices and hands it to this text box, which uses it for the next layout request with the same inputs.</summary>
    /// <param name="builder">The builder that laid the blocks out.</param>
    /// <param name="key">The inputs of the layout.</param>
    /// <param name="pixelsPerDip">The device scale the layout was built for.</param>
    /// <returns>Whether the layout was handed over; false when the document or the measurement service changed meanwhile.</returns>
    private bool CompleteIncrementalLayout(FlowBlockLayoutBuilder builder, in RichLayoutKey key, double pixelsPerDip)
    {
        var layout = builder.Finish();
        if (layout is null)
        {
            return false;
        }

        // A layout that an earlier request kept was made for another page context, so the one that is handed over replaces it.
        DiscardCachedLayout();
        _adoptedLayout = new(layout, key, PageContext);
        _continuableLayout = new(layout, key, pixelsPerDip, PageContext) { Reuse = builder.GetReuse() };
        CountLayoutBuild();
        return true;
    }

    /// <summary>A layout of the document of a text box that is built in slices of time.</summary>
    /// <param name="step">Lays out blocks until a time has passed and tells whether blocks remain.</param>
    /// <param name="complete">Completes the layout and hands it to the text box.</param>
    /// <param name="reusedBlocks">The number of blocks at the start of the document that were taken from an earlier layout.</param>
    internal sealed class IncrementalLayout(Func<long, bool> step, Func<bool> complete, int reusedBlocks)
    {
        /// <summary>Gets the number of blocks at the start of the document that were taken from an earlier layout and are not laid out again.</summary>
        internal int ReusedBlocks { get; } = reusedBlocks;

        /// <summary>Lays out blocks until a time has passed.</summary>
        /// <param name="deadline">The timestamp after which no further block is started.</param>
        /// <returns>Whether blocks remain to be laid out.</returns>
        internal bool Step(long deadline) => step(deadline);

        /// <summary>Completes the layout and hands it to the text box, which uses it for the next layout request at the same width.</summary>
        /// <returns>Whether the layout was handed over; false when the document or the measurement service changed meanwhile.</returns>
        internal bool Complete() => complete();
    }

    /// <summary>A layout that a text box kept, which a later layout of another copy of the same content can continue from.</summary>
    /// <param name="value">The kept layout.</param>
    internal sealed class KeptLayout(object value)
    {
        /// <summary>Gets the kept layout, which only the text box that holds the type of it can use.</summary>
        internal object Value => value;
    }

    /// <summary>Which blocks at the start of an earlier copy of a document are the same as the blocks of another document.</summary>
    /// <param name="Older">The earlier copy.</param>
    /// <param name="Newer">The document that was compared with it.</param>
    /// <param name="Generation">The layout generation of the document when it was compared.</param>
    /// <param name="Blocks">The number of blocks at the start that are the same.</param>
    /// <param name="Pairs">The element of the document for each element of the blocks that are the same.</param>
    private sealed record BlockMatch(FlowDocument Older, FlowDocument Newer, long Generation, int Blocks, Dictionary<DependencyObject, DependencyObject> Pairs);

    /// <summary>Which top level blocks a layout took from an earlier layout as they are.</summary>
    /// <param name="Source">The earlier layout.</param>
    /// <param name="Prefix">The number of blocks at the start that were taken.</param>
    /// <param name="TailStart">The index in the layout of the first block at the end that was taken over at the height it had, or -1 when none was.</param>
    /// <param name="TailSource">The index in the earlier layout of the first block at the end that was taken over.</param>
    /// <param name="TailText">The number of characters that the text of the blocks taken over at the end moved by.</param>
    private sealed record LayoutReuse(RichLayout Source, int Prefix, int TailStart, int TailSource, int TailText)
    {
        /// <summary>Gets the blocks at the end that were taken over at the height they had.</summary>
        /// <param name="count">The number of blocks of the layout.</param>
        /// <param name="earlierCount">The number of blocks of the earlier layout.</param>
        /// <returns>The index of the first of them in the layout and in the earlier layout, which are the numbers of blocks when none was taken over, and how far their text moved.</returns>
        internal (int Start, int Source, int Text) Tail(int count, int earlierCount) => TailStart < 0 ? (count, earlierCount, 0) : (TailStart, TailSource, TailText);
    }

    /// <summary>A layout that was built in slices, with the inputs it was built for.</summary>
    /// <param name="Layout">The layout.</param>
    /// <param name="Key">The inputs of the layout.</param>
    /// <param name="PixelsPerDip">The device scale it was built for.</param>
    /// <param name="Page">The page it was laid out for.</param>
    private sealed record ContinuableLayout(RichLayout Layout, RichLayoutKey Key, double PixelsPerDip, FlowPageContext? Page)
    {
        /// <summary>Gets which blocks the layout took from an earlier layout as they are, or null when it took none.</summary>
        internal LayoutReuse? Reuse { get; init; }

        /// <summary>Checks whether the layout was built for the same inputs as another one apart from the content and the page.</summary>
        /// <param name="other">The inputs of the other layout.</param>
        /// <param name="pixelsPerDip">The device scale of the other layout.</param>
        /// <returns>Whether blocks of this layout can stand in for the blocks of the other one, when the page gives them the same inputs.</returns>
        internal bool IsSameInputs(in RichLayoutKey other, double pixelsPerDip) =>
            Key with { Generation = other.Generation } == other && BitConverter.DoubleToInt64Bits(PixelsPerDip) == BitConverter.DoubleToInt64Bits(pixelsPerDip);

        /// <summary>Checks whether the layout was built for a page that differs from another one at most in its hints.</summary>
        /// <param name="page">The other page.</param>
        /// <returns>Whether the sizes, margin and columns of the pages are the same.</returns>
        internal bool HasSamePage(in FlowPageContext page) => Page is { } mine && mine with { Hints = null } == page with { Hints = null };

        /// <summary>Checks whether the layout was built for the same inputs as another one apart from the content and the cuts of floaters.</summary>
        /// <param name="other">The inputs of the other layout.</param>
        /// <param name="pixelsPerDip">The device scale of the other layout.</param>
        /// <param name="page">The page of the other layout.</param>
        /// <returns>Whether blocks of this layout can stand in for the blocks of the other one.</returns>
        internal bool IsSameKind(in RichLayoutKey other, double pixelsPerDip, FlowPageContext? page) =>
            IsSameInputs(in other, pixelsPerDip) && Page is { } mine && page is { } theirs && IsFloaterOnly(mine.Hints) && IsFloaterOnly(theirs.Hints) && HasSamePage(in theirs);

        /// <summary>Checks whether hints hold no place of a figure: they are missing or hold cuts of floaters only.</summary>
        /// <param name="hints">The hints, or null.</param>
        /// <returns>Whether a layout made with the hints depends on the cuts of floaters only.</returns>
        private static bool IsFloaterOnly(FlowFigureHints? hints) => hints is null || hints.IsFloaterOnly;
    }
}

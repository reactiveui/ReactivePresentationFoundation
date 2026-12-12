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

    /// <summary>Starts to lay the document out in slices; the layout is the one a measure of this text box at the same width would build.</summary>
    /// <param name="width">The width the document is laid out in.</param>
    /// <param name="earlier">The text box that laid out an earlier copy of the content, whose layout supplies the unchanged blocks at the start, or null to lay out every block.</param>
    /// <param name="ownBlocks">The number of blocks at the start that this text box laid out before and keeps, or a negative number to take blocks from <paramref name="earlier"/>.</param>
    /// <returns>The layout, which is built by repeated calls of <see cref="IncrementalLayout.Step"/>.</returns>
    internal IncrementalLayout BeginIncrementalLayout(double width, RichTextBox? earlier = null, int ownBlocks = -1)
    {
        var layoutWidth = Math.Max(1, width);
        var document = Document;
        var measurer = TextServices.Measurer;
        var key = CaptureLayoutKey(document, layoutWidth);
        var invocation = ++_richLayoutInvocation;
        bool IsCurrent() => invocation == _richLayoutInvocation && IsRichSourceCurrent(document, key.Generation, measurer);
        var pixelsPerDip = GetHostPixelsPerDip();
        var builder = new FlowBlockLayoutBuilder(document, layoutWidth, measurer, IsCurrent, PageContext, pixelsPerDip);
        builder.KeepCheckpoints();
        var reused = TakeBlocks(builder, earlier, ownBlocks, in key, pixelsPerDip);
        if (reused < 0)
        {
            builder = new(document, layoutWidth, measurer, IsCurrent, PageContext, pixelsPerDip);
            builder.KeepCheckpoints();
            reused = 0;
        }

        return new(builder.LayoutBlocksUntil, () => CompleteIncrementalLayout(builder, key, pixelsPerDip), reused);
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

    /// <summary>Takes the first blocks of an earlier layout into a builder: of this text box or of another one that held an earlier copy of the content.</summary>
    /// <param name="builder">The builder of the layout that starts.</param>
    /// <param name="earlier">The text box that laid out an earlier copy of the content, or null.</param>
    /// <param name="ownBlocks">The number of blocks that this text box keeps of its own layout, or a negative number.</param>
    /// <param name="key">The inputs of the layout that starts.</param>
    /// <param name="pixelsPerDip">The device scale of this text box.</param>
    /// <returns>The number of blocks taken; zero when none was taken, and negative when the builder must not be used.</returns>
    private int TakeBlocks(FlowBlockLayoutBuilder builder, RichTextBox? earlier, int ownBlocks, in RichLayoutKey key, double pixelsPerDip)
    {
        if (ownBlocks >= 0)
        {
            return TryContinueOwn(builder, in key, pixelsPerDip, ownBlocks);
        }

        return earlier is null ? 0 : TryContinue(builder, earlier, in key, pixelsPerDip);
    }

    /// <summary>Takes the blocks of an earlier layout of the same content into a builder, as far as the content did not change.</summary>
    /// <param name="builder">The builder of the layout that starts.</param>
    /// <param name="earlier">The text box that laid out an earlier copy of the content.</param>
    /// <param name="key">The inputs of the layout that starts.</param>
    /// <param name="pixelsPerDip">The device scale of this text box.</param>
    /// <returns>The number of blocks taken; zero when no block could be taken and the builder is untouched, and negative when the builder must not be used.</returns>
    private int TryContinue(FlowBlockLayoutBuilder builder, RichTextBox earlier, in RichLayoutKey key, double pixelsPerDip)
    {
        if (GetContinuable(earlier, in key, pixelsPerDip) is not { } kept || earlier.Document is not { } earlierDocument)
        {
            return 0;
        }

        var checkpoints = kept.Layout.Checkpoints!;
        var pairs = new Dictionary<DependencyObject, DependencyObject>(ReferenceEqualityComparer.Instance);
        var blocks = Math.Min(FlowCloneMatcher.MatchBlocks(earlierDocument, Document, pairs), Math.Min(checkpoints.Count, Document.Blocks.Count) - 1);
        blocks = FindUsableBlock(checkpoints, blocks);
        if (blocks <= 0 || !FlowFigureHints.AreBreaksSameBefore(PageContext?.Hints, kept.Page?.Hints, checkpoints[blocks].FloaterOrdinal))
        {
            return 0;
        }

        return builder.ContinueFrom(kept.Layout, blocks, pairs) ? blocks : -1;
    }

    /// <summary>Gets the layout that a text box kept, when blocks of it can stand in for blocks of the layout that starts.</summary>
    /// <param name="earlier">The text box that laid out an earlier copy of the content.</param>
    /// <param name="key">The inputs of the layout that starts.</param>
    /// <param name="pixelsPerDip">The device scale of this text box.</param>
    /// <returns>The kept layout, or null when it was built for other inputs or keeps no states.</returns>
    private ContinuableLayout? GetContinuable(RichTextBox earlier, in RichLayoutKey key, double pixelsPerDip) =>
        earlier._continuableLayout is { } kept
        && kept.IsSameKind(in key, pixelsPerDip, PageContext)
        && ReferenceEquals(kept.Layout.Measurer, TextServices.Measurer)
        && kept.Layout.Checkpoints is not null
            ? kept
            : null;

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
        _adoptedLayout = new(layout, key);
        _continuableLayout = new(layout, key, pixelsPerDip, PageContext);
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

    /// <summary>A layout that was built in slices, with the inputs it was built for.</summary>
    /// <param name="Layout">The layout.</param>
    /// <param name="Key">The inputs of the layout.</param>
    /// <param name="PixelsPerDip">The device scale it was built for.</param>
    /// <param name="Page">The page it was laid out for.</param>
    private sealed record ContinuableLayout(RichLayout Layout, RichLayoutKey Key, double PixelsPerDip, FlowPageContext? Page)
    {
        /// <summary>Checks whether the layout was built for the same inputs as another one apart from the content and the cuts of floaters.</summary>
        /// <param name="other">The inputs of the other layout.</param>
        /// <param name="pixelsPerDip">The device scale of the other layout.</param>
        /// <param name="page">The page of the other layout.</param>
        /// <returns>Whether blocks of this layout can stand in for the blocks of the other one.</returns>
        internal bool IsSameKind(in RichLayoutKey other, double pixelsPerDip, FlowPageContext? page) =>
            Key with { Generation = other.Generation } == other && BitConverter.DoubleToInt64Bits(PixelsPerDip) == BitConverter.DoubleToInt64Bits(pixelsPerDip)
            && Page is { } mine && page is { } theirs && IsFloaterOnly(mine.Hints) && IsFloaterOnly(theirs.Hints) && mine with { Hints = null } == theirs with { Hints = null };

        /// <summary>Checks whether hints hold no place of a figure: they are missing or hold cuts of floaters only.</summary>
        /// <param name="hints">The hints, or null.</param>
        /// <returns>Whether a layout made with the hints depends on the cuts of floaters only.</returns>
        private static bool IsFloaterOnly(FlowFigureHints? hints) => hints is null || hints.IsFloaterOnly;
    }
}

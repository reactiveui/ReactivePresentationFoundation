// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <content>Brings the layout from before an edit up to date by laying out only the top level blocks that the edit replaced.</content>
public partial class RichTextBox
{
    /// <summary>Stores the number of layouts that the current thread brought up to date from the layout before an edit.</summary>
    [ThreadStatic]
    private static long _updatedLayoutCount;

    /// <summary>Stores the layout from before the edits that came since, which an edit of top level blocks brings up to date, or null when there is none.</summary>
    private RichLayout? _editBaseLayout;

    /// <summary>Stores the inputs that <see cref="_editBaseLayout"/> was built for.</summary>
    private RichLayoutKey _editBaseKey;

    /// <summary>Stores the document that <see cref="_editBaseLayout"/> was built for.</summary>
    private FlowDocument? _editBaseDocument;

    /// <summary>Stores the measurement service that <see cref="_editBaseLayout"/> was made with.</summary>
    private ITextMeasurer? _editBaseMeasurer;

    /// <summary>Gets the number of layouts that the current thread brought up to date from the layout before an edit.</summary>
    internal static long UpdatedLayoutCount => _updatedLayoutCount;

    /// <summary>Checks whether the blocks of a window hold user interface elements, whose measured sizes a retained layout has to track.</summary>
    /// <param name="builder">The builder that laid the window out.</param>
    /// <returns>Whether a glyph or a box holds a user interface element.</returns>
    private static bool HasHostedContent(FlowBlockLayoutBuilder builder)
    {
        var glyphs = builder.WindowGlyphs;
        for (var index = 0; index < glyphs.Count; index++)
        {
            if (glyphs[index].Element is InlineUIContainer)
            {
                return true;
            }
        }

        var boxes = builder.WindowBoxes;
        for (var index = 0; index < boxes.Count; index++)
        {
            if (HasHostedContent(boxes[index]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether a box or a box inside it holds a user interface element.</summary>
    /// <param name="box">The box.</param>
    /// <returns>Whether a box holds an element.</returns>
    private static bool HasHostedContent(FlowBlockBox box)
    {
        if (box.Child is not null)
        {
            return true;
        }

        for (var index = 0; index < box.Children.Count; index++)
        {
            if (HasHostedContent(box.Children[index]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks that a layout holds the blocks that an edit replaced part of.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="edit">The blocks that the edit replaced.</param>
    /// <returns>Whether the layout has a state and a box for every block of the document before the edit.</returns>
    private static bool HasBlocks(RichLayout layout, in FlowDocument.BlockEdit edit) =>
        layout.Checkpoints!.Count == edit.OldCount && layout.Root!.Children.Count == edit.OldCount;

    /// <summary>Works out how far an edit moved the offsets and counts of what follows the blocks that it replaced.</summary>
    /// <param name="old">The layout from before the edit.</param>
    /// <param name="builder">The builder that laid the blocks of the window out.</param>
    /// <param name="edit">The blocks that the edit replaced.</param>
    /// <param name="after">The state in front of the first block after the replaced ones, or null when the edit replaced the last blocks.</param>
    /// <returns>The changes.</returns>
    private static TailShift CreateShift(RichLayout old, FlowBlockLayoutBuilder builder, in FlowDocument.BlockEdit edit, FlowLayoutCheckpoint? after)
    {
        var first = old.Checkpoints![edit.Start];
        var glyphEnd = after?.GlyphCount ?? old.Glyphs.Count;
        var chunkEnd = after?.ChunkCount ?? old.Chunks.Count;
        return new(
            after is null ? 0 : builder.WindowEndOffset() - after.TextOffset,
            builder.SymbolCount - old.SymbolCount,
            builder.WindowGlyphs.Count - (glyphEnd - first.GlyphCount),
            builder.WindowChunks.Count - (chunkEnd - first.ChunkCount),
            after is null ? 0 : builder.WindowSegments - after.SegmentIndex,
            edit.NewSpan - edit.OldSpan,
            builder.ExtentWidth,
            builder.LastBlockExtent,
            after is null ? 0 : builder.WindowLineOrdinal - after.LineOrdinal);
    }

    /// <summary>Checks that the blocks after the replaced ones can move to another height without being laid out again.</summary>
    /// <param name="old">The layout from before the edit.</param>
    /// <param name="builder">The builder that laid the blocks of the window out.</param>
    /// <param name="edit">The blocks that the edit replaced.</param>
    /// <returns>Whether the blocks after the replaced ones keep their layout at another height and the window ends in a state that differs only in height and line numbers.</returns>
    private static bool CanReplayTail(RichLayout old, FlowBlockLayoutBuilder builder, in FlowDocument.BlockEdit edit)
    {
        var tailStart = edit.Start + edit.OldSpan;
        var boxes = old.Root!.Children;
        if (!builder.MatchesStateAtOtherHeight(old.Checkpoints![tailStart]))
        {
            return false;
        }

        for (var index = tailStart; index < boxes.Count; index++)
        {
            var box = boxes[index];
            if (box.Kind != FlowBlockKind.Paragraph || double.IsNaN(box.LocalHeight) || box.Children.Count != 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Puts the blocks from a block on below a height, the way a layout of them places them: each box, glyph and chunk goes to the place that its paragraph gets.</summary>
    /// <param name="layout">The layout, whose blocks from the first block on are paragraphs that were laid out without anything beside them.</param>
    /// <param name="firstBlock">The index of the first block to move.</param>
    /// <param name="bottom">The bottom of the blocks before it.</param>
    /// <param name="pending">The bottom margin of the block before it.</param>
    /// <param name="contentY">Receives the top of the content of the last block.</param>
    /// <returns>The bottom of the last block.</returns>
    private static double ReplayHeights(RichLayout layout, int firstBlock, double bottom, double pending, out double contentY)
    {
        var checkpoints = layout.Checkpoints!;
        var boxes = layout.Root!.Children;
        var glyphs = layout.Glyphs;
        var chunks = layout.Chunks;
        contentY = 0;
        var y = bottom;
        for (var index = firstBlock; index < boxes.Count; index++)
        {
            var box = boxes[index];
            var state = checkpoints[index];
            state.BlockBottom = y;
            pending = Math.Max(pending, box.Margin.Top);
            y += pending;
            var top = y;
            contentY = top + box.Border.Top + box.Padding.Top;
            var glyphEnd = index + 1 < checkpoints.Count ? checkpoints[index + 1].GlyphCount : glyphs.Count;
            for (var glyph = state.GlyphCount; glyph < glyphEnd; glyph++)
            {
                glyphs[glyph].MoveTo(contentY);
            }

            var chunkEnd = index + 1 < checkpoints.Count ? checkpoints[index + 1].ChunkCount : chunks.Count;
            for (var chunk = state.ChunkCount; chunk < chunkEnd; chunk++)
            {
                chunks[chunk].MoveTo(contentY);
            }

            y = contentY + box.LocalHeight + box.Padding.Bottom + box.Border.Bottom;
            pending = box.Margin.Bottom;
            var bounds = box.Bounds;
            box.Bounds = new(bounds.X, top, bounds.Width, y - top);
        }

        return y;
    }

    /// <summary>Creates the layout that results from the edit when the blocks after the replaced ones moved to another height.</summary>
    /// <param name="old">The layout from before the edit, whose lists, boxes and states were changed.</param>
    /// <param name="builder">The builder that laid the blocks of the window out.</param>
    /// <param name="firstBlock">The index of the first block after the replaced ones.</param>
    /// <param name="extent">The width of the widest content of the new layout.</param>
    /// <param name="key">The inputs of the new layout.</param>
    /// <returns>The layout.</returns>
    private static RichLayout CreateReplayed(RichLayout old, FlowBlockLayoutBuilder builder, int firstBlock, double extent, in RichLayoutKey key)
    {
        var root = old.Root!;
        var y = ReplayHeights(old, firstBlock, builder.WindowBottom, builder.WindowPending, out var contentY);
        var bottom = Math.Max(y, builder.WindowAnchoredBottom);
        root.Bounds = new(0, 0, extent, bottom);
        var end = new Point(old.End.X, contentY + root.Children[^1].LocalEndY);
        return old with
        {
            Generation = key.Generation,
            Width = extent,
            End = end,
            ContentHeight = Math.Max(bottom, end.Y + old.EndHeight),
            SymbolCount = builder.SymbolCount,
        };
    }

    /// <summary>Creates the layout that results from the edit, once its blocks were replaced in the layout from before it.</summary>
    /// <param name="old">The layout from before the edit, whose lists, boxes and states were changed.</param>
    /// <param name="builder">The builder that laid the blocks of the window out.</param>
    /// <param name="after">The state in front of the first block after the replaced ones, or null when the edit replaced the last blocks.</param>
    /// <param name="extent">The width of the widest content of the new layout.</param>
    /// <param name="key">The inputs of the new layout.</param>
    /// <returns>The layout.</returns>
    private static RichLayout CreateUpdated(RichLayout old, FlowBlockLayoutBuilder builder, FlowLayoutCheckpoint? after, double extent, in RichLayoutKey key)
    {
        var root = old.Root!;
        var (end, endHeight) = after is null ? builder.TextEnd : (old.End, old.EndHeight);
        var bottom = after is null ? builder.ContentBottom : root.Bounds.Height;
        root.Bounds = new(0, 0, extent, bottom);
        return old with
        {
            Generation = key.Generation,
            Width = extent,
            End = end,
            EndHeight = endHeight,
            ContentHeight = after is null ? Math.Max(bottom, end.Y + endHeight) : old.ContentHeight,
            LastBlockExtent = after is null ? builder.LastBlockExtent : old.LastBlockExtent,
            SymbolCount = builder.SymbolCount,
        };
    }

    /// <summary>Moves the glyphs, chunks, boxes and states after the replaced blocks by the change that the edit made.</summary>
    /// <param name="layout">The layout, whose blocks were replaced.</param>
    /// <param name="firstBlock">The index of the first block after the replaced ones.</param>
    /// <param name="shift">The changes of the offsets and counts.</param>
    /// <returns>The width of the widest content of the whole layout.</returns>
    private static double ShiftTail(RichLayout layout, int firstBlock, in TailShift shift)
    {
        var checkpoints = layout.Checkpoints!;
        var glyphs = layout.Glyphs;
        var chunks = layout.Chunks;
        var firstGlyph = checkpoints[firstBlock].GlyphCount + shift.Glyphs;
        var firstChunk = checkpoints[firstBlock].ChunkCount + shift.Chunks;
        if (shift.Text != 0)
        {
            for (var index = firstGlyph; index < glyphs.Count; index++)
            {
                glyphs[index].ShiftText(shift.Text);
            }

            var boxes = layout.Root!.Children;
            for (var index = firstBlock; index < boxes.Count; index++)
            {
                ShiftBox(boxes[index], shift.Text);
            }
        }

        if (shift.Text != 0 || shift.Symbol != 0)
        {
            for (var index = firstChunk; index < chunks.Count; index++)
            {
                chunks[index].Shift(shift.Symbol, shift.Text);
            }
        }

        if (shift.Lines != 0)
        {
            for (var index = firstGlyph; index < glyphs.Count; index++)
            {
                glyphs[index].ShiftLine(shift.Lines);
            }

            var boxes = layout.Root!.Children;
            for (var index = firstBlock; index < boxes.Count; index++)
            {
                boxes[index].FirstLine += shift.Lines;
            }
        }

        return ShiftStates(checkpoints, firstBlock, in shift, layout.LastBlockExtent);
    }

    /// <summary>Moves the states in front of the blocks after the replaced ones.</summary>
    /// <param name="checkpoints">The states.</param>
    /// <param name="firstBlock">The index of the first block after the replaced ones.</param>
    /// <param name="shift">The changes of the offsets and counts.</param>
    /// <param name="lastBlockExtent">The width of the widest content of the last block.</param>
    /// <returns>The width of the widest content of the whole layout.</returns>
    private static double ShiftStates(List<FlowLayoutCheckpoint> checkpoints, int firstBlock, in TailShift shift, double lastBlockExtent)
    {
        var widest = shift.WindowExtent;
        for (var index = firstBlock; index < checkpoints.Count; index++)
        {
            var state = checkpoints[index];
            widest = index == firstBlock ? widest : Math.Max(widest, state.PreviousBlockExtent);
            state.PreviousBlockExtent = index == firstBlock ? shift.WindowLast : state.PreviousBlockExtent;
            state.Block += shift.Blocks;
            state.SegmentIndex += shift.Segments;
            state.TextOffset += shift.Text;
            state.GlyphCount += shift.Glyphs;
            state.ChunkCount += shift.Chunks;
            state.LineOrdinal += shift.Lines;
            state.ExtentWidth = widest;
        }

        return Math.Max(widest, lastBlockExtent);
    }

    /// <summary>Moves the offsets of a box and of the boxes inside it.</summary>
    /// <param name="box">The box.</param>
    /// <param name="delta">The change of the text offsets.</param>
    private static void ShiftBox(FlowBlockBox box, int delta)
    {
        if (box.TextStart != 0 || box.TextEnd != 0)
        {
            box.TextStart += delta;
            box.TextEnd += delta;
        }

        if (box.AnchorOffset != 0)
        {
            box.AnchorOffset += delta;
        }

        if (box.FloaterContent != 0)
        {
            box.FloaterContent += delta;
        }

        for (var index = 0; index < box.Children.Count; index++)
        {
            ShiftBox(box.Children[index], delta);
        }
    }

    /// <summary>Checks that the blocks after the replaced ones are laid out as they were, given the state that the laid out window ends in.</summary>
    /// <param name="old">The layout from before the edit.</param>
    /// <param name="builder">The builder that laid the blocks of the window out.</param>
    /// <param name="edit">The blocks that the edit replaced.</param>
    /// <returns>Whether the window ends in the state that the old layout had in front of the first block after it, or the window reaches the end.</returns>
    private static bool MatchesTail(RichLayout old, FlowBlockLayoutBuilder builder, in FlowDocument.BlockEdit edit)
    {
        var tailStart = edit.Start + edit.OldSpan;
        return tailStart == edit.OldCount || builder.MatchesState(old.Checkpoints![tailStart]);
    }

    /// <summary>Widens an edit to the replacement of every block from its first one to the end of the document.</summary>
    /// <param name="edit">The blocks that the edit replaced.</param>
    /// <returns>The edit of the blocks up to the end.</returns>
    private static FlowDocument.BlockEdit ToEnd(in FlowDocument.BlockEdit edit) =>
        edit with { OldSpan = edit.OldCount - edit.Start, NewSpan = edit.OldCount + edit.NewSpan - edit.OldSpan - edit.Start };

    /// <summary>Replaces some items of a list by other items without allocating when the number of items stays the same.</summary>
    /// <typeparam name="T">The type of the items.</typeparam>
    /// <param name="list">The list.</param>
    /// <param name="start">The index of the first item to replace.</param>
    /// <param name="count">The number of items to replace.</param>
    /// <param name="items">The items that take their place.</param>
    private static void ReplaceRange<T>(List<T> list, int start, int count, List<T> items)
    {
        if (count == items.Count)
        {
            for (var index = 0; index < count; index++)
            {
                list[start + index] = items[index];
            }

            return;
        }

        list.RemoveRange(start, count);
        list.InsertRange(start, items);
    }

    /// <summary>Forgets the layout from before an edit.</summary>
    private void DiscardEditBase()
    {
        _editBaseLayout = null;
        _editBaseDocument = null;
        _editBaseMeasurer = null;
    }

    /// <summary>Keeps the retained layout as the one that an edit brings up to date, when an invalidation is about to discard it.</summary>
    private void RememberEditBase()
    {
        if (_cachedLayout is null)
        {
            return;
        }

        if (!CanBeEditBase(_cachedLayout) || _cachedLayoutDocument is not { } document)
        {
            DiscardEditBase();
            return;
        }

        _editBaseLayout = _cachedLayout;
        _editBaseKey = _cachedLayoutKey;
        _editBaseDocument = document;
        _editBaseMeasurer = _cachedLayoutMeasurer;
    }

    /// <summary>Discards the retained geometry and keeps the layout from before the edit that is in progress, which the layout after the edit brings up to date.</summary>
    private void InvalidateRichLayoutKeepingEditBase()
    {
        RememberEditBase();
        var (baseLayout, baseKey, baseDocument, baseMeasurer) = (_editBaseLayout, _editBaseKey, _editBaseDocument, _editBaseMeasurer);
        InvalidateRichLayout();
        (_editBaseLayout, _editBaseKey, _editBaseDocument, _editBaseMeasurer) = (baseLayout, baseKey, baseDocument, baseMeasurer);
    }

    /// <summary>Checks whether a layout can be brought up to date in place: it keeps its states, shows no hosted element, and no other layout or view shares it.</summary>
    /// <param name="layout">The layout.</param>
    /// <returns>Whether the layout can be the base of an edit.</returns>
    private bool CanBeEditBase(RichLayout layout) =>
        layout is { IsOwned: true, Checkpoints: not null, Root: not null } && _cachedInlineMeasureStates is null && PageContext is null && _layoutSource is null && !_isLayoutSource
        && !(_continuableLayout is { } kept && ReferenceEquals(kept.Layout, layout));

    /// <summary>Lays out the blocks that an edit replaced on their own.</summary>
    /// <param name="old">The layout from before the edit.</param>
    /// <param name="document">The document.</param>
    /// <param name="width">The available width.</param>
    /// <param name="measurer">The measurement service.</param>
    /// <param name="isCurrent">Checks whether the source of the layout is still current.</param>
    /// <param name="edit">The blocks that the edit replaced.</param>
    /// <returns>The builder that laid the window out, or null when the blocks cannot be brought up to date on their own.</returns>
    private FlowBlockLayoutBuilder? LayOutWindow(RichLayout old, FlowDocument document, double width, ITextMeasurer? measurer, Func<bool> isCurrent, in FlowDocument.BlockEdit edit)
    {
        var builder = FlowBlockLayoutBuilder.CreateWindow(document, width, measurer, isCurrent, GetHostPixelsPerDip(), old.Checkpoints!, in edit);
        return builder is not null && builder.LayoutWindow() && !HasHostedContent(builder) ? builder : null;
    }

    /// <summary>Lays out only the top level blocks that edits replaced since the retained layout was built.</summary>
    /// <param name="document">The document.</param>
    /// <param name="measurer">The measurement service.</param>
    /// <param name="key">The inputs of the layout.</param>
    /// <param name="width">The available width.</param>
    /// <param name="isCurrent">Checks whether the source of the layout is still current.</param>
    /// <returns>The layout, or null when the layout of the blocks has to be built from the start.</returns>
    private RichLayout? TryUpdateLayout(FlowDocument document, ITextMeasurer? measurer, in RichLayoutKey key, double width, Func<bool> isCurrent)
    {
        var old = TakeEditBase(document, measurer, in key, out var edit);
        if (old is null)
        {
            return null;
        }

        var builder = LayOutWindow(old, document, width, measurer, isCurrent, in edit);
        var replay = false;
        if (builder is not null && !MatchesTail(old, builder, in edit))
        {
            replay = CanReplayTail(old, builder, in edit);
            if (!replay)
            {
                edit = ToEnd(in edit);
                builder = LayOutWindow(old, document, width, measurer, isCurrent, in edit);
            }
        }

        return builder is null ? null : Splice(old, builder, in edit, in key, replay);
    }

    /// <summary>Takes the layout from before the edits when the blocks that the edits replaced can be laid out again on their own.</summary>
    /// <param name="document">The document.</param>
    /// <param name="measurer">The measurement service.</param>
    /// <param name="key">The inputs of the layout that is requested.</param>
    /// <param name="edit">Receives the blocks that the edits replaced.</param>
    /// <returns>The layout, or null when the content differs from the one of the layout in more than the blocks.</returns>
    private RichLayout? TakeEditBase(FlowDocument document, ITextMeasurer? measurer, in RichLayoutKey key, out FlowDocument.BlockEdit edit)
    {
        edit = default;
        var old = _editBaseLayout;
        if (old is null)
        {
            return null;
        }

        var fromKey = _editBaseKey;
        var usable = ReferenceEquals(document, _editBaseDocument) && ReferenceEquals(measurer, _editBaseMeasurer) && fromKey with { Generation = key.Generation } == key
            && !document.HasActiveMutation && CanBeEditBase(old);
        DiscardEditBase();
        return usable && document.TryGetBlockEdit(fromKey.Generation, out edit) && HasBlocks(old, in edit) ? old : null;
    }

    /// <summary>Puts the laid out window in the place of the blocks that the edit replaced and moves what follows by the change of the offsets.</summary>
    /// <param name="old">The layout from before the edit, which is changed in place.</param>
    /// <param name="builder">The builder that laid the blocks of the window out.</param>
    /// <param name="edit">The blocks that the edit replaced.</param>
    /// <param name="key">The inputs of the new layout.</param>
    /// <param name="replay">Whether the blocks after the replaced ones move to the height that the window ends at, which their own heights give.</param>
    /// <returns>The new layout.</returns>
    private RichLayout Splice(RichLayout old, FlowBlockLayoutBuilder builder, in FlowDocument.BlockEdit edit, in RichLayoutKey key, bool replay)
    {
        var checkpoints = old.Checkpoints!;
        var tailStart = edit.Start + edit.OldSpan;
        var after = tailStart == edit.OldCount ? null : checkpoints[tailStart];
        var shift = CreateShift(old, builder, in edit, after);
        var first = checkpoints[edit.Start];
        var root = old.Root!;
        ReplaceRange(old.Glyphs, first.GlyphCount, after is null ? old.Glyphs.Count - first.GlyphCount : after.GlyphCount - first.GlyphCount, builder.WindowGlyphs);
        ReplaceRange(old.Chunks, first.ChunkCount, after is null ? old.Chunks.Count - first.ChunkCount : after.ChunkCount - first.ChunkCount, builder.WindowChunks);
        ReplaceRange(root.Children, edit.Start, edit.OldSpan, builder.WindowBoxes);
        ReplaceRange(checkpoints, edit.Start, edit.OldSpan, builder.WindowCheckpoints);
        var extent = after is null ? builder.ExtentWidth : ShiftTail(old, edit.Start + edit.NewSpan, in shift);
        var updated = replay
            ? CreateReplayed(old, builder, edit.Start + edit.NewSpan, extent, in key)
            : CreateUpdated(old, builder, after, extent, in key);
        StoreCachedLayout(builder.Document, builder.Measurer, in key, updated, null);
        _updatedLayoutCount++;
        return updated;
    }

    /// <summary>The changes that an edit made to the offsets and counts in front of the blocks that follow the replaced ones.</summary>
    /// <param name="Text">The change of the text offsets.</param>
    /// <param name="Symbol">The change of the symbol offsets.</param>
    /// <param name="Glyphs">The change of the number of glyphs.</param>
    /// <param name="Chunks">The change of the number of chunks.</param>
    /// <param name="Segments">The change of the number of segments.</param>
    /// <param name="Blocks">The change of the number of blocks.</param>
    /// <param name="WindowExtent">The width of the widest content up to the end of the replaced blocks.</param>
    /// <param name="WindowLast">The width of the widest content of the last of the replaced blocks.</param>
    /// <param name="Lines">The change of the identities of the visual lines.</param>
    private readonly record struct TailShift(int Text, int Symbol, int Glyphs, int Chunks, int Segments, int Blocks, double WindowExtent, double WindowLast, int Lines);
}

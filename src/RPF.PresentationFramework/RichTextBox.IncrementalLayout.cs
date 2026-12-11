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
    /// <returns>The layout, which is built by repeated calls of <see cref="IncrementalLayout.Step"/>.</returns>
    internal IncrementalLayout BeginIncrementalLayout(double width, RichTextBox? earlier = null)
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
        var reused = earlier is null ? 0 : TryContinue(builder, earlier, in key, pixelsPerDip);
        if (reused < 0)
        {
            builder = new(document, layoutWidth, measurer, IsCurrent, PageContext, pixelsPerDip);
            builder.KeepCheckpoints();
            reused = 0;
        }

        return new(builder.LayoutBlocksUntil, () => CompleteIncrementalLayout(builder, key, pixelsPerDip), reused);
    }

    /// <summary>Takes the blocks of an earlier layout of the same content into a builder, as far as the content did not change.</summary>
    /// <param name="builder">The builder of the layout that starts.</param>
    /// <param name="earlier">The text box that laid out an earlier copy of the content.</param>
    /// <param name="key">The inputs of the layout that starts.</param>
    /// <param name="pixelsPerDip">The device scale of this text box.</param>
    /// <returns>The number of blocks taken; zero when no block could be taken and the builder is untouched, and negative when the builder must not be used.</returns>
    private int TryContinue(FlowBlockLayoutBuilder builder, RichTextBox earlier, in RichLayoutKey key, double pixelsPerDip)
    {
        if (earlier._continuableLayout is not { } kept || !kept.IsSameKind(in key, pixelsPerDip, PageContext) || !ReferenceEquals(kept.Layout.Measurer, TextServices.Measurer)
            || kept.Layout.Checkpoints is not { } checkpoints || earlier.Document is not { } earlierDocument)
        {
            return 0;
        }

        var pairs = new Dictionary<DependencyObject, DependencyObject>(ReferenceEqualityComparer.Instance);
        var blocks = Math.Min(FlowCloneMatcher.MatchBlocks(earlierDocument, Document, pairs), Math.Min(checkpoints.Count, Document.Blocks.Count) - 1);
        while (blocks > 0 && !checkpoints[blocks].IsUsable)
        {
            blocks--;
        }

        if (blocks <= 0)
        {
            return 0;
        }

        return builder.ContinueFrom(kept.Layout, blocks, pairs) ? blocks : -1;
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
        /// <summary>Checks whether the layout was built for the same inputs as another one apart from the content, with a page that has no figure places.</summary>
        /// <param name="other">The inputs of the other layout.</param>
        /// <param name="pixelsPerDip">The device scale of the other layout.</param>
        /// <param name="page">The page of the other layout.</param>
        /// <returns>Whether blocks of this layout can stand in for the blocks of the other one.</returns>
        internal bool IsSameKind(in RichLayoutKey other, double pixelsPerDip, FlowPageContext? page) =>
            Key with { Generation = other.Generation } == other && BitConverter.DoubleToInt64Bits(PixelsPerDip) == BitConverter.DoubleToInt64Bits(pixelsPerDip)
            && Page is { Hints: null } mine && page is { Hints: null } theirs && mine == theirs;
    }
}

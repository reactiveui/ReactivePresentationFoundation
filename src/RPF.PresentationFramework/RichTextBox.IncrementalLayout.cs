// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <content>Lays the document out in slices of time, for the paginator that must not block the dispatcher for the whole layout of a long document.</content>
public partial class RichTextBox
{
    /// <summary>Starts to lay the document out in slices; the layout is the one a measure of this text box at the same width would build.</summary>
    /// <param name="width">The width the document is laid out in.</param>
    /// <returns>The layout, which is built by repeated calls of <see cref="IncrementalLayout.Step"/>.</returns>
    internal IncrementalLayout BeginIncrementalLayout(double width)
    {
        var layoutWidth = Math.Max(1, width);
        var document = Document;
        var measurer = TextServices.Measurer;
        var key = CaptureLayoutKey(document, layoutWidth);
        var invocation = ++_richLayoutInvocation;
        bool IsCurrent() => invocation == _richLayoutInvocation && IsRichSourceCurrent(document, key.Generation, measurer);
        var builder = new FlowBlockLayoutBuilder(document, layoutWidth, measurer, IsCurrent, PageContext, GetHostPixelsPerDip());
        return new(builder.LayoutBlocksUntil, () => CompleteIncrementalLayout(builder, key));
    }

    /// <summary>Completes a layout that was built in slices and hands it to this text box, which uses it for the next layout request with the same inputs.</summary>
    /// <param name="builder">The builder that laid the blocks out.</param>
    /// <param name="key">The inputs of the layout.</param>
    /// <returns>Whether the layout was handed over; false when the document or the measurement service changed meanwhile.</returns>
    private bool CompleteIncrementalLayout(FlowBlockLayoutBuilder builder, in RichLayoutKey key)
    {
        var layout = builder.Finish();
        if (layout is null)
        {
            return false;
        }

        _adoptedLayout = new(layout, key);
        CountLayoutBuild();
        return true;
    }

    /// <summary>A layout of the document of a text box that is built in slices of time.</summary>
    /// <param name="step">Lays out blocks until a time has passed and tells whether blocks remain.</param>
    /// <param name="complete">Completes the layout and hands it to the text box.</param>
    internal sealed class IncrementalLayout(Func<long, bool> step, Func<bool> complete)
    {
        /// <summary>Lays out blocks until a time has passed.</summary>
        /// <param name="deadline">The timestamp after which no further block is started.</param>
        /// <returns>Whether blocks remain to be laid out.</returns>
        internal bool Step(long deadline) => step(deadline);

        /// <summary>Completes the layout and hands it to the text box, which uses it for the next layout request at the same width.</summary>
        /// <returns>Whether the layout was handed over; false when the document or the measurement service changed meanwhile.</returns>
        internal bool Complete() => complete();
    }
}

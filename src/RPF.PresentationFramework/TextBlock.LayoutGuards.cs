// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Preserves native reentrant layout rejection before a new parent constraint is installed.</summary>
public partial class TextBlock
{
    /// <summary>Tracks the active formatter phase independently of baseline property publication.</summary>
    private InlineFormattingPhase _inlineFormattingPhase;

    /// <summary>Tracks native embedded-object callbacks independently of replaceable text backends.</summary>
    private int _inlineChildLayoutDepth;

    /// <summary>Identifies the native formatter operation that owns current callbacks.</summary>
    private enum InlineFormattingPhase
    {
        /// <summary>No text formatter operation is active.</summary>
        None,

        /// <summary>The parent text is being measured.</summary>
        Measure,

        /// <summary>The embedded children are being arranged.</summary>
        Arrange,

        /// <summary>The retained text drawing is being recorded.</summary>
        Render,
    }

    /// <inheritdoc/>
    internal override void OnLayoutStarting()
    {
        VerifyInlineLayoutAccess();
        base.OnLayoutStarting();
    }

    /// <summary>Rejects public layout entry while native text measurement or arrangement owns the formatter.</summary>
    private void VerifyInlineLayoutAccess()
    {
        if (_inlineChildLayoutDepth == 0)
        {
            return;
        }

        if (_inlineFormattingPhase == InlineFormattingPhase.Measure)
        {
            throw new InvalidOperationException("Cannot call method while measure is in progress.");
        }

        if (_inlineFormattingPhase != InlineFormattingPhase.Arrange)
        {
            return;
        }

        throw new InvalidOperationException("Cannot call method while arrange is in progress.");
    }

    /// <summary>Starts one protected text layout phase.</summary>
    /// <param name="phase">The operation entering the formatter.</param>
    /// <returns>The preceding operation to restore when this frame finishes.</returns>
    private InlineFormattingPhase BeginInlineFormatting(InlineFormattingPhase phase)
    {
        VerifyInlineLayoutAccess();
        var previous = _inlineFormattingPhase;
        _inlineFormattingPhase = phase;
        return previous;
    }

    /// <summary>Measures lines while native reentrant public calls remain rejected.</summary>
    /// <param name="width">The original outer measurement width.</param>
    /// <returns>The accepted padded content extent.</returns>
    private Size MeasureInlineLines(double width)
    {
        var previous = BeginInlineFormatting(InlineFormattingPhase.Measure);
        try
        {
            return LayoutInlineContent(width);
        }
        finally
        {
            _inlineFormattingPhase = previous;
        }
    }

    /// <summary>Rejects a committed padding mutation while a formatter callback is active.</summary>
    /// <param name="change">The committed property change.</param>
    private void VerifyInlinePaddingChange(DependencyPropertyChangedEventArgs change)
    {
        if (!change.IsValueChange || !ReferenceEquals(change.Property, PaddingProperty) || _inlineFormattingPhase == InlineFormattingPhase.None)
        {
            return;
        }

        throw new InvalidOperationException("Document tree or properties were modified during measure or arrange.");
    }

    /// <summary>Measures embedded objects during layout and reuses their accepted size during drawing.</summary>
    /// <param name="child">The captured embedded object, if present.</param>
    /// <param name="constraint">Its original content constraint.</param>
    private void MeasureInlineChild(UIElement? child, Size constraint)
    {
        if (child is null || _inlineFormattingPhase == InlineFormattingPhase.Render)
        {
            return;
        }

        _inlineChildLayoutDepth++;
        try
        {
            child.Measure(constraint);
        }
        finally
        {
            _inlineChildLayoutDepth--;
        }
    }

    /// <summary>Accepts retained child geometry during drawing while layout requires a valid measurement.</summary>
    /// <param name="range">The captured inline appearance.</param>
    /// <returns>Whether the child still belongs to the captured container and its phase permits reuse.</returns>
    private bool IsInlineChildAccepted(InlineLayoutRange range)
    {
        return _inlineFormattingPhase == InlineFormattingPhase.Render
            ? range.Child is null || ReferenceEquals(range.Container?.Child, range.Child)
            : IsInlineChildCurrent(range);
    }

    /// <summary>Arranges one embedded object while preserving native parent reentrancy rules.</summary>
    /// <param name="child">The current embedded object.</param>
    /// <param name="size">Its accepted content allocation.</param>
    private void ArrangeInlineChild(UIElement child, Size size)
    {
        _inlineChildLayoutDepth++;
        try
        {
            child.Arrange(new(default(Point), size));
        }
        finally
        {
            _inlineChildLayoutDepth--;
        }
    }

    /// <summary>Positions captured inline visuals while arrangement owns the formatter.</summary>
    /// <param name="finalSize">The allocated content size.</param>
    /// <returns>The retained parent allocation.</returns>
    private Size ArrangeInlineContent(Size finalSize)
    {
        _inlineTrimmingRenderHeight = finalSize.Height;
        _ = LayoutInlineContent(finalSize.Width);
        UpdateTrimmedInlineVisuals();
        var lines = _inlineLines;
        var revision = _inlineLayoutRevision;
        var generation = _inlineLayoutGeneration;
        foreach (var line in lines)
        {
            foreach (var fragment in line.Fragments)
            {
                if (revision != _inlineLayoutRevision || generation != _inlineLayoutGeneration)
                {
                    return finalSize;
                }

                if (fragment.Container is { } container && fragment.Child is { } child && ReferenceEquals(container.Child, child) && GetInlineUIContainerVisual(container) is { } island)
                {
                    var rounder = GetLayoutRounder();
                    island.Offset = new(
                        rounder.RoundX(_inlineContentPadding.Left + fragment.X),
                        rounder.RoundY(_inlineContentPadding.Top + line.Y + line.Baseline + fragment.BaselineDisplacement - fragment.Baseline));
                    ArrangeInlineChild(child, fragment.Size);
                }
            }
        }

        return finalSize;
    }

    /// <summary>Records content while preserving native formatter ownership.</summary>
    /// <param name="drawingContext">The recording target.</param>
    private void RenderInlineContent(DrawingContext drawingContext)
    {
        var lines = _inlineLines;
        var revision = _inlineLayoutRevision;
        var generation = _inlineLayoutGeneration;
        if (_inlineContentBackground is { } background)
        {
            drawingContext.DrawRectangle(background, null, new(0, 0, RenderSize.Width, RenderSize.Height));
        }

        foreach (var line in lines)
        {
            if (!DrawInlineLine(drawingContext, line, revision, generation))
            {
                return;
            }
        }
    }
}

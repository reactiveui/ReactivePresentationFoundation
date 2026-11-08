// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows;

/// <summary>Separates native local layout validity from retained ancestor scheduling.</summary>
public partial class UIElement
{
    /// <summary>Retains structural callback scheduling until its requested measurement completes.</summary>
    private bool _retainedMeasureInvalidation;

    /// <summary>Invalidates arrangement and retained painting for an explicit public visual invalidation.</summary>
    public new void InvalidateVisual()
    {
        InvalidateArrange();
    }

    /// <summary>Requests painting without changing layout flags for internal measure and composition updates.</summary>
    internal void InvalidateRenderOnly() => base.InvalidateVisual();

    /// <summary>Preserves the existing structural and property scheduling path while a layout callback is active.</summary>
    internal void InvalidateMeasureForLayoutChange() => InvalidateMeasureLayout(true);

    /// <summary>Schedules layout after a visual child changes, unless an owning layout host supplies its own policy.</summary>
    internal virtual void OnVisualChildrenLayoutChanged() => InvalidateMeasureForLayoutChange();

    /// <summary>Invalidates measurement locally and queues previously measured elements.</summary>
    /// <param name="preserveActivePass">Whether retained property or structural scheduling must survive an active pass.</param>
    private void InvalidateMeasureLayout(bool preserveActivePass = false)
    {
        if (!preserveActivePass && _measuring)
        {
            return;
        }

        IsMeasureValid = false;
        _measureVersion++;
        _retainedMeasureInvalidation |= preserveActivePass && (_measuring || _arranging);
        if (_hasMeasured)
        {
            GetLayoutState().QueueMeasure(this);
        }

        if (preserveActivePass)
        {
            PreserveActiveAncestorLayout();
        }

        InvalidateRenderOnly();
    }

    /// <summary>Preserves retained owner callbacks while keeping unrelated clean ancestors locally valid.</summary>
    private void PreserveActiveAncestorLayout()
    {
        for (var visual = VisualParent; visual is not null; visual = visual.VisualParent)
        {
            if (visual is UIElement element && (element._measuring || element._arranging))
            {
                element.IsMeasureValid = false;
                element._measureVersion++;
                element._retainedMeasureInvalidation = true;
                if (element._hasMeasured)
                {
                    element.GetLayoutState().QueueMeasure(element);
                }
            }
        }
    }

    /// <summary>Invalidates arrangement locally and queues previously arranged elements.</summary>
    private void InvalidateArrangeLayout()
    {
        if (!_arranging)
        {
            QueueArrangeLayout();
        }

        InvalidateRenderOnly();
    }

    /// <summary>Marks arrangement dirty without changing the retained drawing commands.</summary>
    private void QueueArrangeLayout()
    {
        IsArrangeValid = false;
        _arrangeVersion++;
        if (!_hasArranged)
        {
            return;
        }

        GetLayoutState().QueueArrange(this);
    }

    /// <summary>Accepts a completed standalone arrangement even when its callback requested another measurement.</summary>
    /// <param name="version">The arrangement generation captured before callbacks.</param>
    /// <returns>Whether the completed arrangement remains valid.</returns>
    private bool IsArrangePassCurrent(int version) => version == _arrangeVersion &&
        ((VisualParent is null && !_retainedMeasureInvalidation) || IsMeasureValid);
}

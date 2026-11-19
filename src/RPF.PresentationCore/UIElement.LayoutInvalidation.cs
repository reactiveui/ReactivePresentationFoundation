// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows;

/// <summary>Separates native local layout validity from retained ancestor scheduling.</summary>
public partial class UIElement
{
    /// <summary>The descendants whose layout was invalidated while this element measured; null when there are none.</summary>
    private List<UIElement>? _descendantsInvalidatedDuringMeasure;

    /// <summary>Retains structural callback scheduling until its requested measurement completes.</summary>
    private bool _retainedMeasureInvalidation;

    /// <summary>Whether the measure in progress satisfies the measure invalidations requested for this element while it runs.</summary>
    private bool _absorbMeasureInvalidations;

    /// <summary>Invalidates arrangement and retained painting for an explicit public visual invalidation.</summary>
    public new void InvalidateVisual()
    {
        InvalidateArrange();
    }

    /// <summary>
    /// Lets the measure in progress satisfy the measure invalidations requested for this element while it runs, as WPF's layout does for an
    /// element that is measuring. A scroll viewer uses it for the scroll bar visibilities its own measure passes change.
    /// </summary>
    internal void AbsorbMeasureInvalidationsDuringMeasure()
    {
        if (!_measuring)
        {
            return;
        }

        _absorbMeasureInvalidations = true;
    }

    /// <summary>Requests painting without changing layout flags for internal measure and composition updates.</summary>
    internal void InvalidateRenderOnly() => base.InvalidateVisual();

    /// <summary>Preserves the existing structural and property scheduling path while a layout callback is active.</summary>
    internal void InvalidateMeasureForLayoutChange() => InvalidateMeasureLayout(true);

    /// <summary>
    /// Invalidates measurement for a changed property while a layout callback is active. A measuring ancestor measures again only when this
    /// element is still invalid once the ancestor's measure ends.
    /// </summary>
    internal void InvalidateMeasureForPropertyChange() => InvalidateMeasureLayout(true, true);

    /// <summary>Schedules layout after a visual child changes, unless an owning layout host supplies its own policy.</summary>
    internal virtual void OnVisualChildrenLayoutChanged() => InvalidateMeasureForLayoutChange();

    /// <summary>Invalidates measurement locally and queues previously measured elements.</summary>
    /// <param name="preserveActivePass">Whether retained property or structural scheduling must survive an active pass.</param>
    /// <param name="settleInMeasure">Whether a measuring ancestor measures again only when this element is still invalid after its measure.</param>
    private void InvalidateMeasureLayout(bool preserveActivePass = false, bool settleInMeasure = false)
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
            PreserveActiveAncestorLayout(settleInMeasure);
        }

        InvalidateRenderOnly();
    }

    /// <summary>
    /// Preserves retained owner callbacks while keeping unrelated clean ancestors locally valid: an active ancestor measures again. For a property
    /// change, a measuring ancestor measures again only when this element is still invalid once the ancestor's measure ends, so that a measure
    /// that changes a property of a descendant and measures the descendant again settles, as in WPF, where a measuring element ignores
    /// invalidations.
    /// </summary>
    /// <param name="settleInMeasure">Whether the invalidation is a property change.</param>
    private void PreserveActiveAncestorLayout(bool settleInMeasure)
    {
        for (var visual = ParentVisual; visual is not null; visual = visual.ParentVisual)
        {
            if (visual is not UIElement element)
            {
                continue;
            }

            if (settleInMeasure && element._measuring)
            {
                element.RecordDescendantInvalidation(this);
            }
            else if (element._measuring || element._arranging)
            {
                element.RetainMeasureInvalidation();
            }
        }
    }

    /// <summary>Remembers a descendant whose layout was invalidated while this element measures.</summary>
    /// <param name="descendant">The descendant.</param>
    private void RecordDescendantInvalidation(UIElement descendant)
    {
        var descendants = _descendantsInvalidatedDuringMeasure ??= [];
        if (descendants.Contains(descendant))
        {
            return;
        }

        descendants.Add(descendant);
    }

    /// <summary>Invalidates the measure this element is running when a descendant invalidated during it is still invalid.</summary>
    private void SettleDescendantInvalidations()
    {
        if (_descendantsInvalidatedDuringMeasure is not { } descendants)
        {
            return;
        }

        var unsettled = false;
        for (var index = 0; index < descendants.Count && !unsettled; index++)
        {
            unsettled = !descendants[index].IsMeasureValid;
        }

        descendants.Clear();
        if (!unsettled)
        {
            return;
        }

        RetainMeasureInvalidation();
    }

    /// <summary>Invalidates this element for a retained callback and queues its measure again.</summary>
    private void RetainMeasureInvalidation()
    {
        IsMeasureValid = false;
        _measureVersion++;
        _retainedMeasureInvalidation = true;
        if (!_hasMeasured)
        {
            return;
        }

        GetLayoutState().QueueMeasure(this);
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
        ((ParentVisual is null && !_retainedMeasureInvalidation) || IsMeasureValid);
}

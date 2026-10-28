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

    /// <summary>Invalidates local measurement while preserving the existing ancestor scheduling path.</summary>
    /// <param name="preserveActivePass">Whether retained property or structural scheduling must survive an active pass.</param>
    private void InvalidateMeasureLayout(bool preserveActivePass = false)
    {
        if (!preserveActivePass && _measuring && VisualParent is null)
        {
            return;
        }

        for (Media.Visual? visual = this; visual is not null; visual = visual.VisualParent)
        {
            if (visual is UIElement element)
            {
                element.IsMeasureValid = false;
                element._measureVersion++;
                element._retainedMeasureInvalidation |= preserveActivePass && (element._measuring || element._arranging);
                if (!ReferenceEquals(element, this))
                {
                    element.IsArrangeValid = false;
                    element._arrangeVersion++;
                }
            }
        }

        InvalidateRenderOnly();
    }

    /// <summary>Invalidates local arrangement while retaining ancestor layout requests.</summary>
    private void InvalidateArrangeLayout()
    {
        if (_arranging && VisualParent is null)
        {
            InvalidateRenderOnly();
            return;
        }

        for (Media.Visual? visual = this; visual is not null; visual = visual.VisualParent)
        {
            if (visual is UIElement element)
            {
                element.IsArrangeValid = false;
                element._arrangeVersion++;
            }
        }

        InvalidateRenderOnly();
    }

    /// <summary>Accepts a completed standalone arrangement even when its callback requested another measurement.</summary>
    /// <param name="version">The arrangement generation captured before callbacks.</param>
    /// <returns>Whether the completed arrangement remains valid.</returns>
    private bool IsArrangePassCurrent(int version) => version == _arrangeVersion &&
        ((VisualParent is null && !_retainedMeasureInvalidation) || IsMeasureValid);
}

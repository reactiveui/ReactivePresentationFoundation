// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Tracks retained bounds invalidation for the empty hit-test path.</summary>
public partial class Visual
{
    /// <summary>Gets or sets whether this node's empty inner bounds must be recomputed.</summary>
    internal bool IsEmptyPrecomputeDirty { get; set; } = true;

    /// <summary>Gets or sets whether the last empty bounds walk found drawing in this subtree.</summary>
    internal bool? PrecomputedDrawingSubtreeHasContent { get; set; }

    /// <summary>Gets or sets whether the retained point bounds need a new bounds walk.</summary>
    internal bool IsPointPrecomputeDirty { get; set; } = true;

    /// <summary>Gets or sets the last inner rectangle computed for point hit testing.</summary>
    internal Rect? PrecomputedPointBounds { get; set; }

    /// <summary>Gets or sets whether point precompute has replaced the initial empty bounds.</summary>
    internal bool HasPrecomputedPointBounds { get; set; }

    /// <summary>Gets or sets whether unsupported bounds can be retried without crossing a callback snapshot.</summary>
    internal bool CanRetryPointPrecompute { get; set; }

    /// <summary>Gets or sets whether an empty bounds preflight has admitted this visual.</summary>
    internal bool IsAdmittedToEmptyPrecompute { get; set; }

    /// <summary>Marks cached empty bounds dirty before publishing an invalidation.</summary>
    internal void InvalidateEmptyPrecompute()
    {
        VisualTreeHelper.RecordPrecomputeInvalidation(this);

        for (Visual? current = this; current is { IsEmptyPrecomputeDirty: false }; current = current.ParentVisual)
        {
            current.IsEmptyPrecomputeDirty = true;
        }

        for (Visual? current = this; current is { IsPointPrecomputeDirty: false }; current = current.ParentVisual)
        {
            current.IsPointPrecomputeDirty = true;
        }
    }

    /// <summary>Verifies dispatcher access and prevents retained visual writes during precompute.</summary>
    internal void VerifyVisualWriteAccess()
    {
        VerifyAccess();
        VisualTreeHelper.VerifyEmptyPrecomputeInactive();
    }

    /// <summary>Invalidates retained bounds and requests presentation of a changed resource.</summary>
    private protected void InvalidateVisualBoundsResource()
    {
        InvalidateEmptyPrecompute();
        InvalidateVisualResource();
    }
}

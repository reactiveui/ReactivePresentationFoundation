// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Separates implicit button-gesture ownership from explicit native capture ownership.</summary>
internal sealed partial class WindowInputDispatcher
{
    /// <summary>Checks whether a queued native loss still owns the implicit gesture.</summary>
    /// <param name="generation">The native button-gesture generation.</param>
    /// <returns>Whether this native gesture acquired the current target.</returns>
    private bool OwnsNativeGesture(ulong generation) =>
        generation != 0 && _pointerTarget is not null && generation == _pointerNativeGestureGeneration;

    /// <summary>Ignores wholly stale loss packets before they can invalidate a newer in-flight pointer call.</summary>
    /// <param name="generation">The event's implicit gesture generation.</param>
    /// <param name="releaseCapture">Whether the explicit native capture request remains current.</param>
    /// <returns>Whether either independent ownership can still be retired.</returns>
    private bool ShouldProcessNativeCancellation(ulong generation, bool releaseCapture) =>
        OwnsNativeGesture(generation) ||
        (releaseCapture && Mouse.Captured is not null && ReferenceEquals(Mouse.PrimaryDevice.ActiveSource, PresentationSource.FromVisual(root)));

    /// <summary>Uses stable provider ownership for capable sources and retains portable-host compatibility.</summary>
    /// <param name="deactivate">Whether the reporting source is deactivating.</param>
    /// <param name="ancestry">The legacy implicit gesture ancestry, if still available.</param>
    private void ReleaseWindowMouseCapture(bool deactivate, List<Visual>? ancestry)
    {
        var providerHandled = deactivate ? WindowPointerRouter.SourceDeactivated(root) : WindowPointerRouter.CaptureCanceled(root);
        if (providerHandled || Mouse.Captured is not { } captured || (!BelongsToRoot(captured) && !IsDetachedCapture(captured, ancestry)))
        {
            return;
        }

        _ = Mouse.Capture(null);
    }
}

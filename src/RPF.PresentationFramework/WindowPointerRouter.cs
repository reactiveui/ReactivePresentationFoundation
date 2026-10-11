// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation;

/// <summary>Tells the mouse device what the native window of a window reports about the pointer. This class is an RPF addition to WPF.</summary>
public static class WindowPointerRouter
{
    /// <summary>Registers the presentation source currently reporting mouse input.</summary>
    /// <param name="root">The root visual of the reporting window.</param>
    public static void SourceActivated(Visual root)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (PresentationSource.FromVisual(root) is not { MouseCaptureProvider: not null } source)
        {
            return;
        }

        Mouse.PrimaryDevice.ActivateCaptureSource(source);
    }

    /// <summary>Reports unexpected native capture loss for a source-scoped capture provider.</summary>
    /// <param name="root">The root visual of the reporting window.</param>
    /// <returns>Whether this source tracks capture ownership; stale notifications are ignored by its device.</returns>
    public static bool CaptureCanceled(Visual root)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (PresentationSource.FromVisual(root) is not { MouseCaptureProvider: { } provider } source)
        {
            return false;
        }

        Mouse.PrimaryDevice.CancelProviderCapture(source, provider);
        return true;
    }

    /// <summary>Reports deactivation only for the source that still owns active mouse input.</summary>
    /// <param name="root">The root visual of the reporting window.</param>
    /// <returns>Whether this source tracks capture ownership.</returns>
    public static bool SourceDeactivated(Visual root)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (PresentationSource.FromVisual(root) is not { MouseCaptureProvider: not null } source)
        {
            return false;
        }

        Mouse.PrimaryDevice.DeactivateCaptureSource(source);
        return true;
    }

    /// <summary>Ends the mouse over state of the elements of a window when the pointer left the window, and raises mouse leave on them.</summary>
    /// <param name="root">The root visual of the window the pointer left.</param>
    public static void PointerLeft(Visual root)
    {
        ArgumentNullException.ThrowIfNull(root);
        Mouse.PrimaryDevice.PointerLeft(root);
    }
}

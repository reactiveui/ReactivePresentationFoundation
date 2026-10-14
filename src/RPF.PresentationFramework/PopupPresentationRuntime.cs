// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Connects transient presentation surfaces with desktop host input.</summary>
public static class PopupPresentationRuntime
{
    /// <summary>Stores the transient windows created by this UI thread.</summary>
    [ThreadStatic]
    private static Dictionary<System.Windows.Window, System.Windows.Controls.Primitives.Popup>? _popups;

    /// <summary>Stores the latest screen pointer location reported on this UI thread.</summary>
    [ThreadStatic]
    private static System.Windows.Point? _pointer;

    /// <summary>Gets initial screen bounds before a transient native surface is shown.</summary>
    /// <param name="window">The window being presented.</param>
    /// <param name="bounds">The requested client rectangle in logical screen units.</param>
    /// <returns>Whether the window belongs to an open popup.</returns>
    public static bool TryGetPopupBounds(System.Windows.Window window, out System.Windows.Rect bounds)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.VerifyAccess();
        if (_popups?.TryGetValue(window, out var popup) == true)
        {
            bounds = popup.PresentationBounds;
            return true;
        }

        bounds = default;
        return false;
    }

    /// <summary>Updates the screen pointer used for mouse placement.</summary>
    /// <param name="window">The source window.</param>
    /// <param name="clientPosition">The pointer position in logical client units.</param>
    public static void NotifyPointerMoved(System.Windows.Window window, System.Windows.Point clientPosition)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.VerifyAccess();
        RecordPointer(window, clientPosition);
        System.Windows.Controls.ToolTipService.NotifyPointerMoved(window, clientPosition);
    }

    /// <summary>Cancels hover presentation when the pointer leaves the source surface.</summary>
    /// <param name="window">The source window.</param>
    public static void NotifyPointerExited(System.Windows.Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.VerifyAccess();
        System.Windows.Controls.ToolTipService.NotifyPointerExited(window);
    }

    /// <summary>Dismisses popups when a pointer press belongs to another surface.</summary>
    /// <param name="window">The source window.</param>
    /// <param name="clientPosition">The pointer position in logical client units.</param>
    public static void NotifyPointerPressed(System.Windows.Window window, System.Windows.Point clientPosition)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.VerifyAccess();
        RecordPointer(window, clientPosition);
        System.Windows.Controls.ToolTipService.NotifyPointerExited(window);
        if (_popups is null)
        {
            return;
        }

        // Close callbacks mutate registration; collect only the surfaces that will be dismissed.
        var dismissed = new List<System.Windows.Controls.Primitives.Popup>();
        foreach (var pair in _popups)
        {
            if (!IsOwnedBy(window, pair.Key))
            {
                dismissed.Add(pair.Value);
            }
        }

        foreach (var popup in dismissed)
        {
            popup.Dismiss();
        }
    }

    /// <summary>Dismisses a transient surface when native activation leaves it.</summary>
    /// <param name="window">The deactivated surface.</param>
    public static void NotifyWindowDeactivated(System.Windows.Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.VerifyAccess();
        System.Windows.Controls.ToolTipService.NotifyWindowDeactivated(window);
        if (_popups is null)
        {
            return;
        }

        // Close callbacks mutate registration; collect before starting dismissal.
        var dismissed = new List<System.Windows.Controls.Primitives.Popup>();
        foreach (var pair in _popups)
        {
            if (IsOwnedBy(pair.Key, window))
            {
                dismissed.Add(pair.Value);
            }
        }

        foreach (var popup in dismissed)
        {
            popup.Dismiss();
        }
    }

    /// <summary>Registers a popup before host creation.</summary>
    /// <param name="window">The transient window.</param>
    /// <param name="popup">The controlling popup.</param>
    internal static void Register(System.Windows.Window window, System.Windows.Controls.Primitives.Popup popup) => (_popups ??= []).Add(window, popup);

    /// <summary>Releases transient input routing after close.</summary>
    /// <param name="window">The completed surface.</param>
    internal static void Unregister(System.Windows.Window window) => _popups?.Remove(window);

    /// <summary>Reads the latest pointer coordinate without inventing a native location.</summary>
    /// <returns>The latest screen coordinate, if supplied by a host.</returns>
    internal static System.Windows.Point? GetPointer() => _pointer;

    /// <summary>Records a finite screen coordinate without starting hover presentation.</summary>
    /// <param name="window">The source surface.</param>
    /// <param name="clientPosition">The client coordinate.</param>
    private static void RecordPointer(System.Windows.Window window, System.Windows.Point clientPosition)
    {
        if (window.NativeHost is not IPopupWindowHost host || !double.IsFinite(clientPosition.X) || !double.IsFinite(clientPosition.Y))
        {
            return;
        }

        var origin = host.ClientOrigin;
        _pointer = new(origin.X + clientPosition.X, origin.Y + clientPosition.Y);
    }

    /// <summary>Preserves ancestor popup surfaces during interaction with nested popups.</summary>
    /// <param name="window">The input source.</param>
    /// <param name="ancestor">The candidate transient ancestor.</param>
    /// <returns>Whether the source belongs to that transient ownership subtree.</returns>
    private static bool IsOwnedBy(System.Windows.Window window, System.Windows.Window ancestor)
    {
        for (var current = window; current is not null; current = current.Owner)
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }
        }

        return false;
    }
}

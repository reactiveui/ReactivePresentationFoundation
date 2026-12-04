// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/Popup.cs.
using System.Windows.Input;
using RPF.Presentation;

namespace System.Windows.Controls.Primitives;

/// <summary>Mouse capture of <see cref="Popup"/>: a popup that does not stay open captures the mouse for its surface and closes on input outside it.</summary>
public partial class Popup
{
    /// <summary>Stores whether this popup holds the capture it established for its surface.</summary>
    private bool _captureEngaged;

    /// <summary>Stores whether button input is ignored until both buttons are up, after a nested popup gave the capture back.</summary>
    private bool _ignoringMouseEvents;

    /// <summary>Stores whether this popup is giving its capture up, so that the loss of it is not taken for the capture moving away.</summary>
    private bool _releasingCapture;

    /// <summary>Stores the surface of the popup that this popup took the capture from, which gets the capture back when this popup closes.</summary>
    private Window? _parentCaptureSurface;

    /// <summary>Stores whether a drag and drop operation started from the popup is in progress, which takes the capture away from it without closing it.</summary>
    private bool _isDragDropActive;

    /// <summary>Gets a value indicating whether a press in another window dismisses the popup through the capture it holds, so that no separate path is needed.</summary>
    internal bool DismissesThroughCapture => _captureEngaged && !StaysOpen && _window?.NativeHost is IMouseCaptureWindowHost { SupportsMouseCapture: true };

    /// <summary>Takes the mouse capture for the surface of the popup, when the popup closes on outside input.</summary>
    /// <param name="isRestoringCapture">Whether a nested popup gives the capture back.</param>
    internal void EstablishPopupCapture(bool isRestoringCapture = false)
    {
        if (_captureEngaged || StaysOpen || _window is not { } surface)
        {
            return;
        }

        var captured = Mouse.Captured;
        if (captured is Window parentSurface && PopupPresentationRuntime.TryGetPopupBounds(parentSurface, out _))
        {
            if (isRestoringCapture)
            {
                // Ignore button input until both buttons are up, or a click outside nested popups would close two of them.
                _ignoringMouseEvents = Mouse.LeftButton != MouseButtonState.Released || Mouse.RightButton != MouseButtonState.Released;
            }
            else
            {
                // A nested popup: the capture goes back to the popup it was taken from when this one closes.
                _parentCaptureSurface = parentSurface;
            }

            captured = null;
        }

        if (captured is not null)
        {
            return;
        }

        _ = Mouse.Capture(surface, CaptureMode.SubTree);
        _captureEngaged = true;
    }

    /// <summary>Handles a press of the left button on the popup or outside it while the popup holds the capture.</summary>
    /// <param name="e">The button event.</param>
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        OnPreviewMouseButton(e);
        base.OnPreviewMouseLeftButtonDown(e);
    }

    /// <summary>Handles a press of the right button on the popup or outside it while the popup holds the capture.</summary>
    /// <param name="e">The button event.</param>
    protected override void OnPreviewMouseRightButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseRightButtonDown(e);
        OnPreviewMouseButton(e);
    }

    /// <summary>Handles a release of the left button on the popup or outside it while the popup holds the capture.</summary>
    /// <param name="e">The button event.</param>
    protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        OnPreviewMouseButton(e);
        base.OnPreviewMouseLeftButtonUp(e);
    }

    /// <summary>Handles a release of the right button on the popup or outside it while the popup holds the capture.</summary>
    /// <param name="e">The button event.</param>
    protected override void OnPreviewMouseRightButtonUp(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseRightButtonUp(e);
        OnPreviewMouseButton(e);
    }

    /// <summary>Keeps the capture with the popup while an element of its surface borrows it, and closes the popup when the capture moves out of it.</summary>
    /// <param name="e">The capture event.</param>
    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if (StaysOpen || _releasingCapture || _window is not { } surface)
        {
            return;
        }

        // Re-establish the capture when an element inside the surface lost it and nobody else takes it; not when the surface itself lost it.
        if (!ReferenceEquals(e.OriginalSource, surface) && Mouse.Captured is null)
        {
            EstablishPopupCapture();
            e.Handled = true;
            return;
        }

        if (!ReferenceEquals(Mouse.Captured, surface))
        {
            _captureEngaged = false;
        }

        if (_isDragDropActive || HoldsOrFollowsCapture(surface))
        {
            return;
        }

        // The capture moves outside the popup, which would lose the input that dismisses it, so close it now.
        SetCurrentValue(IsOpenProperty, false);
    }

    /// <summary>Marks that a drag and drop operation started below the popup, which holds the capture while it runs.</summary>
    /// <param name="sender">The popup.</param>
    /// <param name="e">The event data.</param>
    private static void OnDragDropStarted(object sender, RoutedEventArgs e) => ((Popup)sender)._isDragDropActive = true;

    /// <summary>Ends the drag and drop mark and takes the capture back, which the operation took away.</summary>
    /// <param name="sender">The popup.</param>
    /// <param name="e">The event data.</param>
    private static void OnDragDropCompleted(object sender, RoutedEventArgs e)
    {
        var popup = (Popup)sender;
        popup._isDragDropActive = false;
        if (!popup.StaysOpen)
        {
            popup.EstablishPopupCapture();
        }
    }

    /// <summary>Gives up the capture that was established for a surface, and gives it back to the popup it was taken from.</summary>
    /// <param name="surface">The surface of the popup.</param>
    private void ReleasePopupCapture(Window surface)
    {
        if (!_captureEngaged)
        {
            return;
        }

        var parent = _parentCaptureSurface;
        _parentCaptureSurface = null;
        _captureEngaged = false;

        // Only give up the capture when this popup still holds it; something may have taken it.
        if (!ReferenceEquals(Mouse.Captured, surface))
        {
            return;
        }

        _releasingCapture = true;
        try
        {
            if (parent is null)
            {
                _ = Mouse.Capture(null);
                return;
            }

            (LogicalTreeHelper.GetParent(parent) as Popup)?.EstablishPopupCapture(true);
        }
        finally
        {
            _releasingCapture = false;
        }
    }

    /// <summary>Changes the capture when the popup starts or stops staying open while it is open.</summary>
    private void ApplyStaysOpenChange()
    {
        if (_window is not { } surface)
        {
            return;
        }

        if (StaysOpen)
        {
            ReleasePopupCapture(surface);
            return;
        }

        EstablishPopupCapture();
    }

    /// <summary>Checks whether the capture is held inside the surface, or by a popup that was opened from it.</summary>
    /// <param name="surface">The surface of this popup.</param>
    /// <returns>Whether the popup keeps its place in the capture.</returns>
    private bool HoldsOrFollowsCapture(Window surface)
    {
        var captured = Mouse.Captured;
        if (captured is Window childSurface && LogicalTreeHelper.GetParent(childSurface) is Popup { _parentCaptureSurface: { } parent } && ReferenceEquals(parent, surface))
        {
            return true;
        }

        return ReferenceEquals(captured, surface) || (captured is not null && MenuBase.IsDescendant(surface, captured as DependencyObject));
    }

    /// <summary>Closes the popup when a button is pressed or released outside its surface while it holds the capture.</summary>
    /// <param name="e">The button event.</param>
    private void OnPreviewMouseButton(MouseButtonEventArgs e)
    {
        if (_captureEngaged && !StaysOpen && !_ignoringMouseEvents && _window is { } surface && ReferenceEquals(e.OriginalSource, surface)
            && surface.InputHitTest(e.GetPosition(surface)) is null)
        {
            // With sub tree capture the capture element is the source of input outside the popup, and no element is under the pointer.
            SetCurrentValue(IsOpenProperty, false);
        }

        // Once an event arrives with neither button pressed, stop ignoring.
        if (!_ignoringMouseEvents || e.LeftButton != MouseButtonState.Released || e.RightButton != MouseButtonState.Released)
        {
            return;
        }

        _ignoringMouseEvents = false;
    }
}

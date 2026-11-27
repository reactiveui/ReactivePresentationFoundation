// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Window.cs (WmSizeChanged, WmMoveChanged, RestoreBounds, UpdateDimensionsToRestoreBounds).
using RPF.Presentation;

namespace System.Windows;

/// <summary>Provides the window state members of the window.</summary>
public partial class Window
{
    /// <summary>Identifies the WindowState dependency property.</summary>
    public static readonly DependencyProperty WindowStateProperty = DependencyProperty.Register(
        nameof(WindowState),
        typeof(WindowState),
        typeof(Window),
        new FrameworkPropertyMetadata(WindowState.Normal, static (d, e) => ((Window)d).OnWindowStateValueChanged((WindowState)e.NewValue)));

    /// <summary>Stores the state the native window had when it was last sampled.</summary>
    private WindowState _lastNativeWindowState;

    /// <summary>Stores the state for which <see cref="OnStateChanged"/> was last raised, so that a state is reported once.</summary>
    private WindowState _previousWindowState;

    /// <summary>Stores the bounds of the window in its normal state while it is minimized or maximized, and while a host cannot report them.</summary>
    private Rect _restoreBounds = Rect.Empty;

    /// <summary>Gets or sets whether the window is minimized, maximized or restored.</summary>
    public WindowState WindowState
    {
        get => (WindowState)GetValue(WindowStateProperty);
        set => SetValue(WindowStateProperty, value);
    }

    /// <summary>Gets whether the native window is in its normal state, or has no state of its own.</summary>
    private bool IsNativeStateNormal => _host is not IWindowStateHost host || host.NativeWindowState == WindowState.Normal;

    /// <summary>Gets whether the host reports the bounds the native window has in its normal state, as Windows and macOS do.</summary>
    private bool HostReportsRestoreBounds => _host is IWindowPlacementHost host && host.TryGetNativeBounds(out _);

    /// <summary>Gets the size and location of the window in its normal state.</summary>
    /// <returns>The bounds, or an empty rectangle while the window is not shown.</returns>
    private Rect ComputeRestoreBounds()
    {
        if (_host is null)
        {
            return Rect.Empty;
        }

        if (_host is IWindowPlacementHost placement && placement.TryGetNativeBounds(out var native))
        {
            return native;
        }

        return (WindowState == WindowState.Normal && IsNativeStateNormal) || _restoreBounds.IsEmpty ? CurrentNormalBounds() : _restoreBounds;
    }

    /// <summary>Reads the requested bounds of the window from its properties.</summary>
    /// <returns>The bounds.</returns>
    private Rect CurrentNormalBounds() => new(Finite(Left, 0), Finite(Top, 0), Finite(Width, ActualWidth), Finite(Height, ActualHeight));

    /// <summary>Remembers the bounds of the window while it is in its normal state, for <see cref="RestoreBounds"/> after it leaves that state.</summary>
    private void RecordRestoreBounds()
    {
        if (_host is null || WindowState != WindowState.Normal || !IsNativeStateNormal)
        {
            return;
        }

        _restoreBounds = CurrentNormalBounds();
    }

    /// <summary>Takes a position or size that the application set while the window is minimized or maximized into the bounds it will have when restored.</summary>
    /// <param name="property">The property that was set: Left, Top, Width or Height.</param>
    /// <param name="value">The value.</param>
    private void UpdateRestoreBounds(DependencyProperty property, double value)
    {
        if (_restoreBounds.IsEmpty || !double.IsFinite(value))
        {
            return;
        }

        var bounds = _restoreBounds;
        if (ReferenceEquals(property, LeftProperty))
        {
            bounds.X = value;
        }
        else if (ReferenceEquals(property, TopProperty))
        {
            bounds.Y = value;
        }
        else if (ReferenceEquals(property, WidthProperty))
        {
            bounds.Width = value;
        }
        else if (ReferenceEquals(property, HeightProperty))
        {
            bounds.Height = value;
        }

        _restoreBounds = bounds;
    }

    /// <summary>Reports a state to <see cref="OnStateChanged"/> unless it was reported already.</summary>
    /// <param name="state">The state the window has now.</param>
    private void RaiseStateChanged(WindowState state)
    {
        if (_previousWindowState == state)
        {
            return;
        }

        _previousWindowState = state;
        OnStateChanged(EventArgs.Empty);
    }

    /// <summary>Asks the native window to follow the state, and reports the change after the host has been told.</summary>
    /// <param name="state">The new state.</param>
    private void OnWindowStateValueChanged(WindowState state)
    {
        if (state == WindowState.Maximized)
        {
            DisableSizeToContent();
        }

        // As in WPF a state set before the window is shown raises no event; the native window takes it when it is shown.
        if (_host is null)
        {
            _previousWindowState = state;
            return;
        }

        if (_host is IWindowStateHost host && host.NativeWindowState != state)
        {
            // The properties still hold the normal bounds that restoring brings back.
            _restoreBounds = host.NativeWindowState == WindowState.Normal ? CurrentNormalBounds() : _restoreBounds;
            host.SetNativeWindowState(state);
        }

        RaiseStateChanged(state);
        ApplyRestoredPlacement(state);
    }

    /// <summary>Applies a state that was set before the window was shown.</summary>
    /// <param name="host">The host that showed the native window.</param>
    private void ApplyInitialWindowState(IWindowHost host)
    {
        if (WindowState == WindowState.Normal || host is not IWindowStateHost stateHost || stateHost.NativeWindowState == WindowState)
        {
            return;
        }

        stateHost.SetNativeWindowState(WindowState);
    }

    /// <summary>Takes over a state change that the operating system made, such as a click on the maximize button.</summary>
    private void SynchronizeNativeWindowState()
    {
        if (_host is not IWindowStateHost host)
        {
            return;
        }

        var state = host.NativeWindowState;
        if (state == _lastNativeWindowState)
        {
            return;
        }

        _lastNativeWindowState = state;
        if (state == WindowState)
        {
            return;
        }

        // The user changed the state: the properties show the bounds the window has when restored, as in WPF.
        if (state != WindowState.Normal && WindowState == WindowState.Normal)
        {
            ApplyRestoreBoundsToProperties();
        }

        SetCurrentValue(WindowStateProperty, state);
    }

    /// <summary>Remembers the normal bounds while the window is in its normal state, once per pump of the host.</summary>
    private void TrackRestoreBounds() => RecordRestoreBounds();

    /// <summary>Puts the bounds of the normal state into <see cref="Window.Left"/>, <see cref="Window.Top"/>, Width and Height, as WPF does when the user maximizes or minimizes the window.</summary>
    private void ApplyRestoreBoundsToProperties()
    {
        if (_restoreBounds.IsEmpty)
        {
            return;
        }

        var bounds = _restoreBounds;
        _applyingNativePosition = true;
        try
        {
            SetCurrentValue(LeftProperty, bounds.X);
            SetCurrentValue(TopProperty, bounds.Y);
        }
        finally
        {
            _applyingNativePosition = false;
        }

        SetClientDimension(WidthProperty, bounds.Width);
        SetClientDimension(HeightProperty, bounds.Height);
    }

    /// <summary>Sends the position and size that were set while the window was minimized or maximized to a host that cannot keep them for the restore.</summary>
    /// <param name="state">The state the window has now; the placement is sent only when it is the normal state.</param>
    private void ApplyRestoredPlacement(WindowState state)
    {
        if (state != WindowState.Normal || _host is not IWindowPlacementHost placement || HostReportsRestoreBounds)
        {
            return;
        }

        if (TryResolveRequestedPosition(placement, out var position))
        {
            placement.SetNativePosition(position.X, position.Y);
            _lastNativePosition = position;
        }

        if (_host is not IWindowResizeHost resize || !double.IsFinite(Width) || !double.IsFinite(Height))
        {
            return;
        }

        resize.RequestSize(Width, Height);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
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

    /// <summary>Gets or sets whether the window is minimized, maximized or restored.</summary>
    public WindowState WindowState
    {
        get => (WindowState)GetValue(WindowStateProperty);
        set => SetValue(WindowStateProperty, value);
    }

    /// <summary>Raises the state change and asks the native window to follow it.</summary>
    /// <param name="state">The new state.</param>
    private void OnWindowStateValueChanged(WindowState state)
    {
        OnStateChanged(EventArgs.Empty);
        if (state == WindowState.Maximized)
        {
            DisableSizeToContent();
        }

        if (_host is not RPF.Presentation.IWindowStateHost host || host.NativeWindowState == state)
        {
            return;
        }

        host.SetNativeWindowState(state);
    }

    /// <summary>Applies a state that was set before the window was shown.</summary>
    /// <param name="host">The host that showed the native window.</param>
    private void ApplyInitialWindowState(RPF.Presentation.IWindowHost host)
    {
        if (WindowState == WindowState.Normal || host is not RPF.Presentation.IWindowStateHost stateHost || stateHost.NativeWindowState == WindowState)
        {
            return;
        }

        stateHost.SetNativeWindowState(WindowState);
    }

    /// <summary>Takes over a state change that the operating system made, such as a click on the maximize button.</summary>
    private void SynchronizeNativeWindowState()
    {
        if (_host is not RPF.Presentation.IWindowStateHost host)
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

        SetCurrentValue(WindowStateProperty, state);
    }
}

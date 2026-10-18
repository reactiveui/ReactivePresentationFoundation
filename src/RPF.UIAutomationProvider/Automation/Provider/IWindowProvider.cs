// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider;

/// <summary>Exposes a window's visual state, interaction state, and supported operations.</summary>
[ComVisible(true)]
[Guid("987df77b-db06-4d77-8f8a-86a9c3bb90b9")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SuppressMessage(
    "Style",
    "SST1201",
    Justification = "Preserves the canonical WPF COM interface member order.")]
public interface IWindowProvider
{
    /// <summary>Changes the visual state of the window.</summary>
    /// <param name="state">The requested visual state of the window.</param>
    void SetVisualState(WindowVisualState state);

    /// <summary>Requests that the window close without blocking the caller.</summary>
    void Close();

    /// <summary>Waits for the window to enter an idle state.</summary>
    /// <param name="milliseconds">The maximum time to wait, in milliseconds.</param>
    /// <returns>True if the window reaches the idle state; otherwise, false.</returns>
    [return: MarshalAs(UnmanagedType.Bool)]
    bool WaitForInputIdle(int milliseconds);

    /// <summary>Gets a value indicating whether the window can be maximized.</summary>
    bool Maximizable
    {
        [return: MarshalAs(UnmanagedType.Bool)]
        get;
    }

    /// <summary>Gets a value indicating whether the window can be minimized.</summary>
    bool Minimizable
    {
        [return: MarshalAs(UnmanagedType.Bool)]
        get;
    }

    /// <summary>Gets a value indicating whether the window is modal.</summary>
    bool IsModal
    {
        [return: MarshalAs(UnmanagedType.Bool)]
        get;
    }

    /// <summary>Gets the current visual state of the window.</summary>
    WindowVisualState VisualState { get; }

    /// <summary>Gets the current interaction state of the window.</summary>
    WindowInteractionState InteractionState { get; }

    /// <summary>Gets a value indicating whether the window remains above other windows.</summary>
    bool IsTopmost
    {
        [return: MarshalAs(UnmanagedType.Bool)]
        get;
    }
}

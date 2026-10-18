// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider;

/// <summary>Exposes an element's ability to change docking.</summary>
[ComVisible(true)]
[Guid("159bc72c-4ad3-485e-9637-d7052edf0146")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SuppressMessage(
    "Style",
    "SST1201",
    Justification = "Preserves the canonical WPF COM interface member order.")]
public interface IDockProvider
{
    /// <summary>Moves the window to the requested docking position.</summary>
    /// <param name="dockPosition">The docking position requested for the window.</param>
    void SetDockPosition(DockPosition dockPosition);

    /// <summary>Gets the element's current window docking position.</summary>
    DockPosition DockPosition { get; }
}

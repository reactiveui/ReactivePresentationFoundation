// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider;

/// <summary>Exposes a container's selected items and selection requirements.</summary>
[ComVisible(true)]
[Guid("fb8b03af-3bdf-48d4-bd36-1a65793be168")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SuppressMessage(
    "Style",
    "SST1201",
    Justification = "Preserves the canonical WPF COM interface member order.")]
public interface ISelectionProvider
{
    /// <summary>Gets the currently selected elements.</summary>
    /// <returns>The providers for the currently selected elements.</returns>
    IRawElementProviderSimple[] GetSelection();

    /// <summary>Gets a value indicating whether multiple items can be selected.</summary>
    bool CanSelectMultiple
    {
        [return: MarshalAs(UnmanagedType.Bool)]
        get;
    }

    /// <summary>Gets a value indicating whether at least one item must be selected.</summary>
    bool IsSelectionRequired
    {
        [return: MarshalAs(UnmanagedType.Bool)]
        get;
    }
}

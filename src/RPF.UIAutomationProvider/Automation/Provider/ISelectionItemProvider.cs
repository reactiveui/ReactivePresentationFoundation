// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider;

/// <summary>Exposes an item's ability to participate in a container's selection.</summary>
[ComVisible(true)]
[Guid("2acad808-b2d4-452d-a407-91ff1ad167b2")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SuppressMessage(
    "Style",
    "SST1201",
    Justification = "Preserves the canonical WPF COM interface member order.")]
public interface ISelectionItemProvider
{
    /// <summary>Selects this item and clears the container's other selected items.</summary>
    [SuppressMessage(
        "Naming",
        "CA1716",
        Justification = "The canonical WPF public contract names this method Select.")]
    void Select();

    /// <summary>Adds this item to the container's selection.</summary>
    void AddToSelection();

    /// <summary>Removes this item from the container's selection.</summary>
    void RemoveFromSelection();

    /// <summary>Gets a value indicating whether the item is selected.</summary>
    bool IsSelected
    {
        [return: MarshalAs(UnmanagedType.Bool)]
        get;
    }

    /// <summary>Gets the element that provides the containing selection.</summary>
    IRawElementProviderSimple SelectionContainer { get; }
}

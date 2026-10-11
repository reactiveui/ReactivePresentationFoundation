// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider;

/// <summary>Exposes grid dimensions and access to individual cells.</summary>
[ComVisible(true)]
[Guid("b17d6187-0907-464b-a168-0ef17a1572b1")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SuppressMessage(
    "Style",
    "SST1201",
    Justification = "Preserves the canonical WPF COM interface member order.")]
public interface IGridProvider
{
    /// <summary>Gets the element at the specified grid position.</summary>
    /// <param name="row">The zero-based row index of the cell.</param>
    /// <param name="column">The zero-based column index of the cell.</param>
    /// <returns>The provider for the specified cell.</returns>
    IRawElementProviderSimple GetItem(
        int row,
        int column);

    /// <summary>Gets the number of rows in the grid.</summary>
    int RowCount { get; }

    /// <summary>Gets the number of columns in the grid.</summary>
    int ColumnCount { get; }
}

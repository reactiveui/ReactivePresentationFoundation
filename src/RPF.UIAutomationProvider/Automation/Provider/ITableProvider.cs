// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider;

/// <summary>Exposes table headers and the preferred presentation orientation.</summary>
[ComVisible(true)]
[Guid("9c860395-97b3-490a-b52a-858cc22af166")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SuppressMessage(
    "Style",
    "SST1201",
    Justification = "Preserves the canonical WPF COM interface member order.")]
public interface ITableProvider : IGridProvider
{
    /// <summary>Gets all row headers associated with this table.</summary>
    /// <returns>The providers for the table's row headers.</returns>
    IRawElementProviderSimple[] GetRowHeaders();

    /// <summary>Gets all column headers associated with this table.</summary>
    /// <returns>The providers for the table's column headers.</returns>
    IRawElementProviderSimple[] GetColumnHeaders();

    /// <summary>Gets a value indicating whether the table is best presented by row or by column.</summary>
    RowOrColumnMajor RowOrColumnMajor { get; }
}

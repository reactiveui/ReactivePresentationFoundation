// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider;

/// <summary>Exposes row and column headers for a table cell.</summary>
[ComVisible(true)]
[Guid("b9734fa6-771f-4d78-9c90-2517999349cd")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ITableItemProvider : IGridItemProvider
{
    /// <summary>Gets all row headers associated with this cell.</summary>
    /// <returns>The providers for the cell's row headers.</returns>
    IRawElementProviderSimple[] GetRowHeaderItems();

    /// <summary>Gets all column headers associated with this cell.</summary>
    /// <returns>The providers for the cell's column headers.</returns>
    IRawElementProviderSimple[] GetColumnHeaderItems();
}

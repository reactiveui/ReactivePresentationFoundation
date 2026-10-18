// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Table Item pattern provider interface

using System.Runtime.InteropServices;
#nullable disable

namespace System.Windows.Automation.Provider
{
    /// <summary>
    /// Used to expose grid items with header information.
    /// </summary>
    [ComVisible(true)]
    [Guid("b9734fa6-771f-4d78-9c90-2517999349cd")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface ITableItemProvider : IGridItemProvider
    {
        /// <summary>Collection of all row headers for this cell.</summary>
        IRawElementProviderSimple [] GetRowHeaderItems();

        /// <summary>Collection of all column headers for this cell.</summary>
        IRawElementProviderSimple [] GetColumnHeaderItems();
    }
}

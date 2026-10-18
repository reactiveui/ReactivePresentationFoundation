// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Table pattern provider interface

using System.Runtime.InteropServices;
#nullable disable

namespace System.Windows.Automation.Provider
{
    /// <summary>
    /// Identifies a grid that has header information.
    /// </summary>
    [ComVisible(true)]
    [Guid("9c860395-97b3-490a-b52a-858cc22af166")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface ITableProvider : IGridProvider
    {
        /// <summary>Collection of all row headers for this table.</summary>
        IRawElementProviderSimple [] GetRowHeaders();

        /// <summary>Collection of all column headers for this table.</summary>
        IRawElementProviderSimple [] GetColumnHeaders();

        /// <summary>Indicates if the data is best presented by row or column.</summary>
        RowOrColumnMajor RowOrColumnMajor
        {
            get;
        }
    }
}

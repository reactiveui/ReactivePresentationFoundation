// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Grid pattern provider interface

using System.Runtime.InteropServices;
#nullable disable

namespace System.Windows.Automation.Provider
{
    /// <summary>
    /// Exposes basic grid functionality: size and moving to specified cells.
    /// </summary>
    [ComVisible(true)]
    [Guid("b17d6187-0907-464b-a168-0ef17a1572b1")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IGridProvider
    {
        ///<summary>
        /// Obtain the IRawElementProviderSimple at an absolute position.
        /// </summary>
        /// <param name="row">Row of cell to get</param>
        /// <param name="column">Column of cell to get</param>
        IRawElementProviderSimple GetItem(int row, int column); 

        /// <summary>
        /// number of rows in the grid.
        /// </summary>
        int RowCount
        {
            get;
        }

        /// <summary>
        /// number of columns in the grid.
        /// </summary>
        int ColumnCount
        {
            get;
        }
    }
}

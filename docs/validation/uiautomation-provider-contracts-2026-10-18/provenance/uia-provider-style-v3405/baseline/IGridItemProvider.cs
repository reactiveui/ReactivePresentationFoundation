// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Grid Item pattern provider interface

using System.Runtime.InteropServices;
#nullable disable

namespace System.Windows.Automation.Provider
{
    /// <summary>
    /// Represents an item that is within a grid.  Has no methods, only properties.
    /// </summary>
    [ComVisible(true)]
    [Guid("d02541f1-fb81-4d64-ae32-f520f8a6dbd1")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IGridItemProvider
    {
        /// <summary>
        /// the row number of the element.  This is zero based.
        /// </summary>
        int Row
        {
            get;
        }

        /// <summary>
        /// the column number of the element.  This is zero based.
        /// </summary>
        int Column
        {
            get;
        }

        /// <summary>
        /// count of how many rows the element spans
        /// -- non merged cells should always return 1.
        /// </summary>
        int RowSpan
        {
            get;
        }

        /// <summary>
        /// count of how many columns the element spans
        /// -- non merged cells should always return 1.
        ///</summary>
        int ColumnSpan
        {
            get;
        }

        /// <summary>
        /// The logical element that supports the GripPattern for this Item.
        ///</summary>
        IRawElementProviderSimple ContainingGrid
        {
            get;
        }
    }
}

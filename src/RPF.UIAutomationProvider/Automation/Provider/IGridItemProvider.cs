// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider;

/// <summary>Exposes the position, span, and containing grid of an item.</summary>
[ComVisible(true)]
[Guid("d02541f1-fb81-4d64-ae32-f520f8a6dbd1")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IGridItemProvider
{
    /// <summary>Gets the zero-based row index of the item.</summary>
    int Row { get; }

    /// <summary>Gets the zero-based column index of the item.</summary>
    int Column { get; }

    /// <summary>Gets the number of rows spanned by the item.</summary>
    int RowSpan { get; }

    /// <summary>Gets the number of columns spanned by the item.</summary>
    int ColumnSpan { get; }

    /// <summary>Gets the element that provides the containing grid.</summary>
    IRawElementProviderSimple ContainingGrid { get; }
}

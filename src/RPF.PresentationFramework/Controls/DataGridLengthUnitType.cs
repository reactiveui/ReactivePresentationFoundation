// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Defines constants that specify how elements in a <c>System.Windows.Controls.DataGrid</c> are sized.</summary>
public enum DataGridLengthUnitType
{
    /// <summary>The size is based on the contents of both the cells and the column header.</summary>
    Auto = 0,

    /// <summary>The size is a fixed value expressed in pixels.</summary>
    Pixel = 1,

    /// <summary>The size is based on the contents of the cells.</summary>
    SizeToCells = 2,

    /// <summary>The size is based on the contents of the column header.</summary>
    SizeToHeader = 3,

    /// <summary>The size is a weighted proportion of available space.</summary>
    Star = 4,
}

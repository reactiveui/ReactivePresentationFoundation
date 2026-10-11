// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Automation;

/// <summary>Specifies whether table data is best presented by row or column.</summary>
[ComVisible(true)]
[Guid("15fdf2e2-9847-41cd-95dd-510612a025ea")]
public enum RowOrColumnMajor
{
    /// <summary>Data in the table should be read row by row.</summary>
    RowMajor = 0,

    /// <summary>Data in the table should be read column by column.</summary>
    ColumnMajor = 1,

    /// <summary>The best way to present the data cannot be determined.</summary>
    Indeterminate = 2,
}

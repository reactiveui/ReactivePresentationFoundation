// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Automation;

/// <summary>Specifies the dock position of an element.</summary>
[ComVisible(true)]
[Guid("70d46e77-e3a8-449d-913c-e30eb2afecdb")]
public enum DockPosition
{
    /// <summary>The element is docked at the top.</summary>
    Top = 0,

    /// <summary>The element is docked on the left.</summary>
    Left = 1,

    /// <summary>The element is docked at the bottom.</summary>
    Bottom = 2,

    /// <summary>The element is docked on the right.</summary>
    Right = 3,

    /// <summary>The element fills the dock area.</summary>
    Fill = 4,

    /// <summary>The element is not docked.</summary>
    None = 5,
}

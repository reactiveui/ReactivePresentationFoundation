// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Automation.Text;

/// <summary>Specifies the direction in which text flows.</summary>
[System.Flags]
[System.Runtime.InteropServices.ComVisible(true)]
[System.Runtime.InteropServices.Guid("2E22CC6B-7C34-4002-91AA-E103A09D1027")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1008:Enums should have zero value", Justification = "Preserves the canonical WPF Default member name.")]
public enum FlowDirections
{
    /// <summary>No special text direction.</summary>
    Default = 0,

    /// <summary>Text flows right to left.</summary>
    RightToLeft = 1,

    /// <summary>Text flows bottom to top.</summary>
    BottomToTop = 2,

    /// <summary>Text flows vertically.</summary>
    Vertical = 4,
}

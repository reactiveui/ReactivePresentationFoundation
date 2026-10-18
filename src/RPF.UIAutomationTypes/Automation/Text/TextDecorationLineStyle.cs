// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Automation.Text;

/// <summary>Specifies text decoration line styles.</summary>
[System.Runtime.InteropServices.ComVisible(true)]
[System.Runtime.InteropServices.Guid("909D8633-2941-428e-A549-C752E2FC078C")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1154", Justification = "Preserve the genuine WPF declaration order, with Other = -1 last.")]
public enum TextDecorationLineStyle
{
    /// <summary>No decoration line.</summary>
    None = 0,

    /// <summary>Specifies the Single decoration line.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1720:Identifier contains type name", Justification = "Preserves the canonical WPF Single member name.")]
    Single = 1,

    /// <summary>Specifies the WordsOnly decoration line.</summary>
    WordsOnly = 2,

    /// <summary>Specifies the Double decoration line.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1720:Identifier contains type name", Justification = "Preserves the canonical WPF Double member name.")]
    Double = 3,

    /// <summary>Specifies the Dot decoration line.</summary>
    Dot = 4,

    /// <summary>Specifies the Dash decoration line.</summary>
    Dash = 5,

    /// <summary>Specifies the Dash Dot decoration line.</summary>
    DashDot = 6,

    /// <summary>Alternates a dash with two dots.</summary>
    DashDotDot = 7,

    /// <summary>Specifies the Wavy decoration line.</summary>
    Wavy = 8,

    /// <summary>Specifies the ThickSingle decoration line.</summary>
    ThickSingle = 9,

    /// <summary>Specifies the DoubleWavy decoration line.</summary>
    DoubleWavy = 11,

    /// <summary>Specifies the ThickWavy decoration line.</summary>
    ThickWavy = 12,

    /// <summary>Specifies the LongDash decoration line.</summary>
    LongDash = 13,

    /// <summary>Specifies the ThickDash decoration line.</summary>
    ThickDash = 14,

    /// <summary>Specifies the Thick Dash Dot decoration line.</summary>
    ThickDashDot = 15,

    /// <summary>Alternates a thick dash with two dots.</summary>
    ThickDashDotDot = 16,

    /// <summary>Specifies the ThickDot decoration line.</summary>
    ThickDot = 17,

    /// <summary>Specifies the ThickLongDash decoration line.</summary>
    ThickLongDash = 18,

    /// <summary>Another decoration line style.</summary>
    Other = -1,
}

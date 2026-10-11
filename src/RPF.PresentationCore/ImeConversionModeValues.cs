// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Defines the canonical ImeConversionModeValues input values.</summary>
[Flags]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2303", Justification = "Canonical WPF 10.0.13 requires Flags with the signed DoNotCare sentinel.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2329", Justification = "Canonical WPF 10.0.13 ImeConversionModeValues metadata declares no zero member.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1135", Justification = "Canonical WPF 10.0.13 ImeConversionModeValues metadata declares no zero member.")]
public enum ImeConversionModeValues
{
    /// <summary>Identifies DoNotCare.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2461", Justification = "Canonical WPF 10.0.13 requires DoNotCare = Int32.MinValue.")]
    DoNotCare = -2_147_483_648,

    /// <summary>Identifies Native.</summary>
    Native = 1,

    /// <summary>Identifies Katakana.</summary>
    Katakana = 2,

    /// <summary>Identifies FullShape.</summary>
    FullShape = 4,

    /// <summary>Identifies Roman.</summary>
    Roman = 8,

    /// <summary>Identifies CharCode.</summary>
    CharCode = 16,

    /// <summary>Identifies NoConversion.</summary>
    NoConversion = 32,

    /// <summary>Identifies Eudc.</summary>
    Eudc = 64,

    /// <summary>Identifies Symbol.</summary>
    Symbol = 128,

    /// <summary>Identifies Fixed.</summary>
    Fixed = 256,

    /// <summary>Identifies Alphanumeric.</summary>
    Alphanumeric = 512,
}

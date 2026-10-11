// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics.CodeAnalysis;

namespace MS.Internal.FontFace;

#nullable disable

/// <summary>Defines the canonical managed device-font contract.</summary>
internal interface IDeviceFont
{
    /// <summary>Gets the name or identifier of the device font.</summary>
    string Name { get; }

    /// <summary>Checks whether the font maps a character code.</summary>
    /// <param name="unicodeScalar">The character code to inspect.</param>
    /// <returns>Whether metrics exist for the character code.</returns>
    bool ContainsCharacter(int unicodeScalar);

    /// <summary>Computes the advance widths corresponding to a character string.</summary>
    /// <param name="characterString">The input character codes.</param>
    /// <param name="characterLength">The input length.</param>
    /// <param name="emSize">The size used to scale the metrics.</param>
    /// <param name="pAdvances">The destination advance widths.</param>
    [SuppressMessage(
        "Naming",
        "SST1305",
        Justification = "Preserves the genuine WPF internal interface parameter names emSize and pAdvances.")]
    unsafe void GetAdvanceWidths(char* characterString, int characterLength, double emSize, int* pAdvances);
}

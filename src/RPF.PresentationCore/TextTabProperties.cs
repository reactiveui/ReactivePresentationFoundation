// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media.TextFormatting;

#nullable disable

/// <summary>Describes a user-defined tab stop.</summary>
/// <param name="alignment">The alignment of text at the tab location.</param>
/// <param name="location">The tab location.</param>
/// <param name="tabLeader">The character used to display the tab leader.</param>
/// <param name="aligningChar">The character aligned at the tab location.</param>
public class TextTabProperties(TextTabAlignment alignment, double location, int tabLeader, int aligningChar)
{
    /// <summary>Stores the text alignment.</summary>
    private readonly TextTabAlignment _alignment = alignment;

    /// <summary>Stores the tab location.</summary>
    private readonly double _location = location;

    /// <summary>Stores the tab leader character.</summary>
    private readonly int _tabLeader = tabLeader;

    /// <summary>Stores the aligning character.</summary>
    private readonly int _aligningChar = aligningChar;

    /// <summary>Gets the alignment of text at the tab location.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Preserves canonical explicit getter metadata without compiler-generated accessor attributes.")]
    public TextTabAlignment Alignment => _alignment;

    /// <summary>Gets the tab location.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Preserves canonical explicit getter metadata without compiler-generated accessor attributes.")]
    public double Location => _location;

    /// <summary>Gets the character used to display the tab leader.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Preserves canonical explicit getter metadata without compiler-generated accessor attributes.")]
    public int TabLeader => _tabLeader;

    /// <summary>Gets the character aligned at the tab location.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Preserves canonical explicit getter metadata without compiler-generated accessor attributes.")]
    public int AligningCharacter => _aligningChar;
}

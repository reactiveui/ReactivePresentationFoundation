// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 SolidColorBrush.cs under the .NET Foundation MIT license.
using System.Diagnostics.CodeAnalysis;
using System.IO;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Reads WPF's compact BAML solid-color brush representation.</summary>
public sealed partial class SolidColorBrush
{
    /// <summary>The tag preceding an unsigned packed ARGB color.</summary>
    private const byte KnownColorTag = 1;

    /// <summary>The tag preceding a BinaryWriter-encoded color string.</summary>
    private const byte OtherColorTag = 2;

    /// <summary>The bit offset of the alpha channel in packed ARGB.</summary>
    private const int AlphaShift = 24;

    /// <summary>The bit offset of the red channel in packed ARGB.</summary>
    private const int RedShift = 16;

    /// <summary>The bit offset of the green channel in packed ARGB.</summary>
    private const int GreenShift = 8;

    /// <summary>Deserializes a brush from WPF's compact BAML brush representation.</summary>
    /// <param name="reader">The reader positioned at the brush tag.</param>
    /// <returns>The shared frozen packed-color brush or converted string brush.</returns>
    [SuppressMessage("Design", "CA2201", Justification = "WPF throws System.Exception for an unrecognized BAML brush tag.")]
    [SuppressMessage("Design", "SST2409", Justification = "WPF throws System.Exception for an unrecognized BAML brush tag.")]
    public static object DeserializeFrom(BinaryReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        return reader.ReadByte() switch
        {
            KnownColorTag => ReadPackedColor(reader),
            OtherColorTag => new BrushConverter().ConvertFromInvariantString(reader.ReadString()),
            _ => throw new Exception("Unrecognized brush type in BAML file."),
        };
    }

    /// <summary>Reads all four unsigned color channels and reuses the canonical frozen brush cache.</summary>
    /// <param name="reader">The reader positioned at the packed color.</param>
    /// <returns>The shared frozen brush.</returns>
    private static SolidColorBrush ReadPackedColor(BinaryReader reader)
    {
        var argb = reader.ReadUInt32();
        return Brushes.GetFrozenNamed(Color.FromArgb((byte)(argb >> AlphaShift), (byte)(argb >> RedShift), (byte)(argb >> GreenShift), (byte)argb));
    }
}

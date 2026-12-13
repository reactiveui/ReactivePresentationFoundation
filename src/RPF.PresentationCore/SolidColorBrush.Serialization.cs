// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 SolidColorBrush.cs under the .NET Foundation MIT license.
using System.Diagnostics.CodeAnalysis;
using System.IO;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Reads and writes WPF's compact BAML solid-color brush representation.</summary>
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

    /// <summary>The length of the text of a color in the canonical format: a number sign and eight hexadecimal digits.</summary>
    private const int CanonicalArgbLength = 9;

    /// <summary>The length that the text of a color must exceed to be stored as a string when it names no known color.</summary>
    private const int MinimumOtherColorLength = 3;

    /// <summary>The colors of the known brushes that were read from BAML, whose text in the canonical format is written as a known color.</summary>
    private static readonly HashSet<uint> s_readKnownColors = [];

    /// <summary>Guards <see cref="s_readKnownColors"/>, which holds at most one entry for each named color.</summary>
    private static readonly MediaFrameLock s_readKnownColorsLock = new();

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

    /// <summary>Writes the text of a brush in WPF's compact BAML brush representation: the argb value for the name of a known color, otherwise the text.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="stringValue">The text of the brush, already trimmed.</param>
    /// <returns>Whether the text was written, which it is unless it is too short to be a color.</returns>
    internal static bool SerializeOn(BinaryWriter writer, string stringValue)
    {
        ArgumentNullException.ThrowIfNull(writer);
        if (TryGetKnownColor(stringValue, out var argb))
        {
            writer.Write(KnownColorTag);
            writer.Write(argb);
            return true;
        }

        stringValue = stringValue.Trim();
        if (stringValue.Length <= MinimumOtherColorLength)
        {
            return false;
        }

        writer.Write(OtherColorTag);
        writer.Write(stringValue);
        return true;
    }

    /// <summary>Finds the color that a text names: a known color name, or the canonical text of a known brush that was read from BAML.</summary>
    /// <param name="text">The text.</param>
    /// <param name="argb">Receives the packed ARGB color.</param>
    /// <returns>Whether the text names a known color.</returns>
    private static bool TryGetKnownColor(string text, out uint argb)
    {
        argb = 0;
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        var found = GeneratedNamedColor.TryParse(text, out var named);
        if (found)
        {
            argb = Pack(named);
        }

        // WPF's cache of the text of the known brushes that were read decides here, as it does in SolidColorBrush.SerializeOn.
        if (text.Length == CanonicalArgbLength && text[0] == '#'
            && uint.TryParse(text.AsSpan(1), Globalization.NumberStyles.AllowHexSpecifier, Globalization.CultureInfo.InvariantCulture, out var parsed)
            && string.Equals(text, Format(parsed), StringComparison.Ordinal))
        {
            lock (s_readKnownColorsLock)
            {
                if (s_readKnownColors.Contains(parsed))
                {
                    argb = parsed;
                    found = true;
                }
            }
        }

        return found;
    }

    /// <summary>Packs a color into the unsigned integer of the known colors.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The packed alpha, red, green and blue channels.</returns>
    private static uint Pack(Color color) =>
        ((uint)color.A << AlphaShift) | ((uint)color.R << RedShift) | ((uint)color.G << GreenShift) | color.B;

    /// <summary>Formats a packed color as the canonical text of a known brush.</summary>
    /// <param name="argb">The packed color.</param>
    /// <returns>The number sign and eight uppercase hexadecimal digits.</returns>
    private static string Format(uint argb) => string.Create(Globalization.CultureInfo.InvariantCulture, $"#{argb:X8}");

    /// <summary>Reads all four unsigned color channels and reuses the canonical frozen brush cache.</summary>
    /// <param name="reader">The reader positioned at the packed color.</param>
    /// <returns>The shared frozen brush.</returns>
    private static SolidColorBrush ReadPackedColor(BinaryReader reader)
    {
        var argb = reader.ReadUInt32();
        var color = Color.FromArgb((byte)(argb >> AlphaShift), (byte)(argb >> RedShift), (byte)(argb >> GreenShift), (byte)argb);
        if (GeneratedNamedColor.IsKnown(color))
        {
            lock (s_readKnownColorsLock)
            {
                _ = s_readKnownColors.Add(argb);
            }
        }

        return Brushes.GetFrozenNamed(color);
    }
}

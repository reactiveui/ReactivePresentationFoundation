// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/MS/Internal/Printing/Configuration/DevMode.cs.
using System.Buffers.Binary;

namespace System.Printing.Interop;

/// <summary>
/// Reads and writes the public part of a Unicode DEVMODE, the structure Windows printer drivers keep their settings in. The bytes are
/// read as they are laid out on Windows, so the same data is understood on every platform. A field that lies beyond the end of the
/// data reads as zero and is not written.
/// </summary>
/// <param name="data">The bytes of the DEVMODE.</param>
internal sealed class DevMode(byte[] data)
{
    /// <summary>The size of the public part of a DEVMODE.</summary>
    internal const int PublicSize = 220;

    /// <summary>The number of characters of the device name and of the form name, with their terminator.</summary>
    private const int NameLength = 32;

    /// <summary>The version of the DEVMODE layout.</summary>
    private const ushort SpecVersion = 0x0401;

    /// <summary>The offset of the layout version.</summary>
    private const int SpecVersionOffset = 64;

    /// <summary>The offset of the size of the public part.</summary>
    private const int SizeOffset = 68;

    /// <summary>The offset of the flags that say which fields are set.</summary>
    private const int FieldsOffset = 72;

    /// <summary>The offset of the orientation.</summary>
    private const int OrientationOffset = 76;

    /// <summary>The offset of the paper size code.</summary>
    private const int PaperSizeOffset = 78;

    /// <summary>The offset of the paper length.</summary>
    private const int PaperLengthOffset = 80;

    /// <summary>The offset of the paper width.</summary>
    private const int PaperWidthOffset = 82;

    /// <summary>The offset of the scale.</summary>
    private const int ScaleOffset = 84;

    /// <summary>The offset of the number of copies.</summary>
    private const int CopiesOffset = 86;

    /// <summary>The offset of the paper source.</summary>
    private const int DefaultSourceOffset = 88;

    /// <summary>The offset of the print quality.</summary>
    private const int PrintQualityOffset = 90;

    /// <summary>The offset of the color mode.</summary>
    private const int ColorOffset = 92;

    /// <summary>The offset of the duplex mode.</summary>
    private const int DuplexOffset = 94;

    /// <summary>The offset of the vertical resolution.</summary>
    private const int YResolutionOffset = 96;

    /// <summary>The offset of the TrueType option.</summary>
    private const int TrueTypeOptionOffset = 98;

    /// <summary>The offset of the collation.</summary>
    private const int CollateOffset = 100;

    /// <summary>The offset of the media type.</summary>
    private const int MediaTypeOffset = 196;

    /// <summary>Gets the bytes of the DEVMODE.</summary>
    internal byte[] Data { get; } = data;

    /// <summary>Gets or sets the flags that say which fields are set.</summary>
    internal DevModeFields Fields
    {
        get => (DevModeFields)ReadUInt32(FieldsOffset);
        set => WriteUInt32(FieldsOffset, (uint)value);
    }

    /// <summary>Gets or sets the orientation: one for portrait, two for landscape.</summary>
    internal short Orientation
    {
        get => ReadInt16(OrientationOffset);
        set => WriteField(DevModeFields.Orientation, OrientationOffset, value);
    }

    /// <summary>Gets or sets the paper size code.</summary>
    internal short PaperSize
    {
        get => ReadInt16(PaperSizeOffset);
        set => WriteField(DevModeFields.PaperSize, PaperSizeOffset, value);
    }

    /// <summary>Gets or sets the paper length in tenths of a millimeter.</summary>
    internal short PaperLength
    {
        get => ReadInt16(PaperLengthOffset);
        set => WriteField(DevModeFields.PaperLength, PaperLengthOffset, value);
    }

    /// <summary>Gets or sets the paper width in tenths of a millimeter.</summary>
    internal short PaperWidth
    {
        get => ReadInt16(PaperWidthOffset);
        set => WriteField(DevModeFields.PaperWidth, PaperWidthOffset, value);
    }

    /// <summary>Gets or sets the scale in percent.</summary>
    internal short Scale
    {
        get => ReadInt16(ScaleOffset);
        set => WriteField(DevModeFields.Scale, ScaleOffset, value);
    }

    /// <summary>Gets or sets the number of copies.</summary>
    internal short Copies
    {
        get => ReadInt16(CopiesOffset);
        set => WriteField(DevModeFields.Copies, CopiesOffset, value);
    }

    /// <summary>Gets or sets the paper source.</summary>
    internal short DefaultSource
    {
        get => ReadInt16(DefaultSourceOffset);
        set => WriteField(DevModeFields.DefaultSource, DefaultSourceOffset, value);
    }

    /// <summary>Gets or sets the print quality: a negative code for a named quality, or the horizontal resolution in dots per inch.</summary>
    internal short PrintQuality
    {
        get => ReadInt16(PrintQualityOffset);
        set => WriteField(DevModeFields.PrintQuality, PrintQualityOffset, value);
    }

    /// <summary>Gets or sets the color mode: one for monochrome, two for color.</summary>
    internal short Color
    {
        get => ReadInt16(ColorOffset);
        set => WriteField(DevModeFields.Color, ColorOffset, value);
    }

    /// <summary>Gets or sets the duplex mode: one for one side, two for the long edge, three for the short edge.</summary>
    internal short Duplex
    {
        get => ReadInt16(DuplexOffset);
        set => WriteField(DevModeFields.Duplex, DuplexOffset, value);
    }

    /// <summary>Gets or sets the vertical resolution in dots per inch.</summary>
    internal short YResolution
    {
        get => ReadInt16(YResolutionOffset);
        set => WriteField(DevModeFields.YResolution, YResolutionOffset, value);
    }

    /// <summary>Gets or sets how TrueType fonts are printed.</summary>
    internal short TrueTypeOption
    {
        get => ReadInt16(TrueTypeOptionOffset);
        set => WriteField(DevModeFields.TrueTypeOption, TrueTypeOptionOffset, value);
    }

    /// <summary>Gets or sets the collation: zero for uncollated, one for collated.</summary>
    internal short Collate
    {
        get => ReadInt16(CollateOffset);
        set => WriteField(DevModeFields.Collate, CollateOffset, value);
    }

    /// <summary>Gets or sets the media type.</summary>
    internal uint MediaType
    {
        get => ReadUInt32(MediaTypeOffset);
        set
        {
            Fields |= DevModeFields.MediaType;
            WriteUInt32(MediaTypeOffset, value);
        }
    }

    /// <summary>Creates a DEVMODE for a device with no field set.</summary>
    /// <param name="deviceName">The name of the device, of which the first 31 characters are kept.</param>
    /// <returns>The DEVMODE.</returns>
    internal static DevMode Create(string deviceName)
    {
        var data = new byte[PublicSize];
        var name = deviceName.AsSpan(0, Math.Min(deviceName.Length, NameLength - 1));
        for (var index = 0; index < name.Length; index++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(index * sizeof(char)), name[index]);
        }

        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(SpecVersionOffset), SpecVersion);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(SizeOffset), PublicSize);
        return new(data);
    }

    /// <summary>Determines whether every field of a set is marked as set.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether all of them are set.</returns>
    internal bool HasFields(DevModeFields fields) => (Fields & fields) == fields;

    /// <summary>Determines whether any field of a set is marked as set.</summary>
    /// <param name="fields">The fields.</param>
    /// <returns>Whether one of them is set.</returns>
    internal bool HasAnyField(DevModeFields fields) => (Fields & fields) != 0;

    /// <summary>Reads a 16-bit value.</summary>
    /// <param name="offset">The offset of the value.</param>
    /// <returns>The value, or zero when it lies beyond the end of the data.</returns>
    private short ReadInt16(int offset) => offset + sizeof(short) <= Data.Length ? BinaryPrimitives.ReadInt16LittleEndian(Data.AsSpan(offset)) : (short)0;

    /// <summary>Reads a 32-bit value.</summary>
    /// <param name="offset">The offset of the value.</param>
    /// <returns>The value, or zero when it lies beyond the end of the data.</returns>
    private uint ReadUInt32(int offset) => offset + sizeof(uint) <= Data.Length ? BinaryPrimitives.ReadUInt32LittleEndian(Data.AsSpan(offset)) : 0;

    /// <summary>Writes a 32-bit value, unless it lies beyond the end of the data.</summary>
    /// <param name="offset">The offset of the value.</param>
    /// <param name="value">The value.</param>
    private void WriteUInt32(int offset, uint value)
    {
        if (offset + sizeof(uint) > Data.Length)
        {
            return;
        }

        BinaryPrimitives.WriteUInt32LittleEndian(Data.AsSpan(offset), value);
    }

    /// <summary>Writes a 16-bit field and marks it as set, unless it lies beyond the end of the data.</summary>
    /// <param name="field">The flag of the field.</param>
    /// <param name="offset">The offset of the field.</param>
    /// <param name="value">The value.</param>
    private void WriteField(DevModeFields field, int offset, short value)
    {
        if (offset + sizeof(short) > Data.Length)
        {
            return;
        }

        Fields |= field;
        BinaryPrimitives.WriteInt16LittleEndian(Data.AsSpan(offset), value);
    }
}

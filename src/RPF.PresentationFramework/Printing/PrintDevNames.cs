// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Printing/PrintDlgExMarshaler.cs.
using System.Buffers.Binary;
using System.Text;

namespace MS.Internal.Printing;

/// <summary>Writes and reads the DEVNAMES structure of Windows, which names the printer a print dialog selects.</summary>
internal static class PrintDevNames
{
    /// <summary>The size of the header: four 16-bit offsets.</summary>
    private const int HeaderSize = 8;

    /// <summary>The offset of the driver name offset in the header.</summary>
    private const int DriverOffsetField = 0;

    /// <summary>The offset of the device name offset in the header.</summary>
    private const int DeviceOffsetField = 2;

    /// <summary>The offset of the output port offset in the header.</summary>
    private const int OutputOffsetField = 4;

    /// <summary>The number of terminators after the device name: its own, and one for each of the two empty strings after it.</summary>
    private const int Terminators = 3;

    /// <summary>The offset of the device name in characters: it follows the header.</summary>
    private const ushort DeviceOffset = HeaderSize / sizeof(char);

    /// <summary>Creates the structure for a printer, with the driver name and the port empty.</summary>
    /// <param name="deviceName">The full name of the printer.</param>
    /// <returns>The bytes of the structure, with 16-bit characters.</returns>
    internal static byte[] Create(string deviceName)
    {
        var data = new byte[HeaderSize + ((deviceName.Length + Terminators) * sizeof(char))];
        var driverOffset = (ushort)(DeviceOffset + deviceName.Length + 1);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(DriverOffsetField), driverOffset);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(DeviceOffsetField), DeviceOffset);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(OutputOffsetField), (ushort)(driverOffset + 1));
        for (var index = 0; index < deviceName.Length; index++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(HeaderSize + (index * sizeof(char))), deviceName[index]);
        }

        return data;
    }

    /// <summary>Reads the name of the printer from the structure.</summary>
    /// <param name="data">The bytes of the structure.</param>
    /// <returns>The name; empty when the structure has none.</returns>
    internal static string ReadDeviceName(ReadOnlySpan<byte> data)
    {
        if (data.Length < HeaderSize)
        {
            return string.Empty;
        }

        var start = BinaryPrimitives.ReadUInt16LittleEndian(data[DeviceOffsetField..]) * sizeof(char);
        if (start >= data.Length)
        {
            return string.Empty;
        }

        var length = 0;
        while (start + ((length + 1) * sizeof(char)) <= data.Length && BinaryPrimitives.ReadUInt16LittleEndian(data[(start + (length * sizeof(char)))..]) != 0)
        {
            length++;
        }

        return Encoding.Unicode.GetString(data.Slice(start, length * sizeof(char)));
    }
}

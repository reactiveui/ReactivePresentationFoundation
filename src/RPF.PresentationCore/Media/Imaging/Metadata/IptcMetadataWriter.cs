// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace System.Windows.Media.Imaging;

/// <summary>Writes an <c>iptc</c> metadata block as IPTC-NAA information interchange model records.</summary>
internal static class IptcMetadataWriter
{
    /// <summary>The tag marker that starts every dataset.</summary>
    private const byte TagMarker = 0x1C;

    /// <summary>The application record that carries the descriptive datasets.</summary>
    private const byte ApplicationRecord = 2;

    /// <summary>The largest dataset length that fits the two-byte length field.</summary>
    private const int MaxDatasetLength = 0x7FFF;

    /// <summary>The Photoshop image resource type of IPTC-NAA records.</summary>
    private const ushort IptcResource = 0x0404;

    /// <summary>The identifier type of IPTC datasets.</summary>
    private const string DatasetType = "{ushort=";

    /// <summary>Gets the signature of an image resource.</summary>
    private static ReadOnlySpan<byte> ResourceSignature => "8BIM"u8;

    /// <summary>Gets the signature of a Photoshop APP13 segment.</summary>
    private static ReadOnlySpan<byte> PhotoshopSignature => "Photoshop 3.0\0"u8;

    /// <summary>Writes the datasets of a block.</summary>
    /// <param name="iptc">The <c>iptc</c> block.</param>
    /// <returns>The IIM bytes.</returns>
    internal static byte[] Write(MetadataNode iptc)
    {
        using var output = new MemoryStream();
        foreach (var (key, value) in iptc.Values)
        {
            if (!TryGetDataset(key, out var dataset))
            {
                continue;
            }

            if (value is string[] many)
            {
                foreach (var text in many)
                {
                    WriteDataset(output, dataset, Encoding.UTF8.GetBytes(text));
                }
            }
            else if (value is string single)
            {
                WriteDataset(output, dataset, Encoding.UTF8.GetBytes(single));
            }
            else if (value is ushort number)
            {
                var bytes = new byte[sizeof(ushort)];
                BinaryPrimitives.WriteUInt16BigEndian(bytes, number);
                WriteDataset(output, dataset, bytes);
            }
        }

        return output.ToArray();
    }

    /// <summary>Wraps IIM bytes in a Photoshop APP13 payload with one image resource.</summary>
    /// <param name="iim">The IIM bytes.</param>
    /// <returns>The segment payload, without marker and length.</returns>
    internal static byte[] WritePhotoshopPayload(byte[] iim)
    {
        using var output = new MemoryStream();
        output.Write(PhotoshopSignature);
        output.Write(ResourceSignature);
        Span<byte> header = stackalloc byte[sizeof(ushort) + sizeof(ushort) + sizeof(uint)];
        BinaryPrimitives.WriteUInt16BigEndian(header, IptcResource);
        header[sizeof(ushort)] = 0;
        header[sizeof(ushort) + 1] = 0;
        BinaryPrimitives.WriteUInt32BigEndian(header[(sizeof(ushort) + sizeof(ushort))..], (uint)iim.Length);
        output.Write(header);
        output.Write(iim);
        if ((iim.Length & 1) != 0)
        {
            output.WriteByte(0);
        }

        return output.ToArray();
    }

    /// <summary>Parses a <c>{ushort=n}</c> dataset key.</summary>
    /// <param name="key">The item key.</param>
    /// <param name="dataset">The dataset number.</param>
    /// <returns>Whether the key addresses a dataset.</returns>
    private static bool TryGetDataset(string key, out byte dataset)
    {
        dataset = 0;
        return key.StartsWith(DatasetType, StringComparison.Ordinal) && key.EndsWith('}')
            && byte.TryParse(key.AsSpan(DatasetType.Length, key.Length - DatasetType.Length - 1), NumberStyles.None, CultureInfo.InvariantCulture, out dataset);
    }

    /// <summary>Writes one dataset.</summary>
    /// <param name="output">The destination.</param>
    /// <param name="dataset">The dataset number.</param>
    /// <param name="data">The dataset bytes.</param>
    private static void WriteDataset(Stream output, byte dataset, byte[] data)
    {
        var length = (ushort)Math.Min(data.Length, MaxDatasetLength);
        Span<byte> header = stackalloc byte[sizeof(ushort) + sizeof(ushort) + 1];
        header[0] = TagMarker;
        header[1] = ApplicationRecord;
        header[sizeof(ushort)] = dataset;
        BinaryPrimitives.WriteUInt16BigEndian(header[(sizeof(ushort) + 1)..], length);
        output.Write(header);
        output.Write(data, 0, length);
    }
}

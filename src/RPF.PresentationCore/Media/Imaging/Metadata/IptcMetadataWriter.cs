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

    /// <summary>The identifier type of IPTC datasets.</summary>
    private const string DatasetType = "{ushort=";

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
            else if (value is byte[] raw)
            {
                WriteDataset(output, dataset, raw);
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

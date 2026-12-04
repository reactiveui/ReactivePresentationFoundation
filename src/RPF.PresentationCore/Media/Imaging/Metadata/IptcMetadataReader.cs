// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Text;

namespace System.Windows.Media.Imaging;

/// <summary>Reads IPTC-NAA information interchange model (IIM) records without throwing on malformed data.</summary>
internal static class IptcMetadataReader
{
    /// <summary>The tag marker that starts every dataset.</summary>
    private const byte TagMarker = 0x1C;

    /// <summary>The application record that carries the descriptive datasets.</summary>
    private const byte ApplicationRecord = 2;

    /// <summary>The offset of the record number within a dataset header.</summary>
    private const int RecordOffset = 1;

    /// <summary>The offset of the dataset number within a dataset header.</summary>
    private const int DatasetOffset = 2;

    /// <summary>The offset of the length within a dataset header.</summary>
    private const int LengthOffset = 3;

    /// <summary>The size of a dataset header with a two-byte length.</summary>
    private const int HeaderSize = 5;

    /// <summary>The flag of the length field that announces an extended length.</summary>
    private const int ExtendedFlag = 0x8000;

    /// <summary>The maximum number of datasets read from one block.</summary>
    private const int MaxDatasets = 4096;

    /// <summary>The identifier type of IPTC datasets.</summary>
    private const string DatasetType = "ushort";

    /// <summary>Parses the datasets of the application record.</summary>
    /// <param name="data">The IIM bytes.</param>
    /// <returns>The <c>iptc</c> block, or null when no dataset was found.</returns>
    internal static MetadataNode? Read(ReadOnlySpan<byte> data)
    {
        var node = new MetadataNode { Format = "iptc" };
        var position = 0;
        var count = 0;
        while (position <= data.Length - HeaderSize && count < MaxDatasets && data[position] == TagMarker)
        {
            count++;
            var record = data[position + RecordOffset];
            var dataset = data[position + DatasetOffset];
            var length = BinaryPrimitives.ReadUInt16BigEndian(data[(position + LengthOffset)..]);
            if ((length & ExtendedFlag) != 0)
            {
                break;
            }

            position += HeaderSize;
            if (length > data.Length - position)
            {
                break;
            }

            if (record == ApplicationRecord)
            {
                AddDataset(node, dataset, data.Slice(position, length));
            }

            position += length;
        }

        return node.Values.Count == 0 ? null : node;
    }

    /// <summary>Adds a dataset; repeated datasets become a string array.</summary>
    /// <param name="node">The block.</param>
    /// <param name="dataset">The dataset number.</param>
    /// <param name="value">The dataset bytes.</param>
    private static void AddDataset(MetadataNode node, byte dataset, ReadOnlySpan<byte> value)
    {
        var key = MetadataNode.ItemKey(DatasetType, dataset);
        if (IptcNames.IsNumber(dataset) && value.Length == sizeof(ushort))
        {
            node.AddItem(key, BinaryPrimitives.ReadUInt16BigEndian(value));
            return;
        }

        if (IptcNames.IsBinary(dataset))
        {
            node.AddItem(key, value.ToArray());
            return;
        }

        var text = Encoding.UTF8.GetString(value);
        if (!node.Values.TryGetValue(key, out var existing))
        {
            node.Values.Add(key, text);
        }
        else if (existing is string single)
        {
            node.Values[key] = new[] { single, text };
        }
        else if (existing is string[] many)
        {
            var grown = new string[many.Length + 1];
            many.CopyTo(grown, 0);
            grown[^1] = text;
            node.Values[key] = grown;
        }
    }
}

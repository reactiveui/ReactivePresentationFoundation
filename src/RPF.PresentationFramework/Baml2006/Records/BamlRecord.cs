// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Baml;

/// <summary>Holds the fields of one BAML record in stream order, split into numeric and string fields.</summary>
internal sealed class BamlRecord
{
    /// <summary>Initializes a new instance of the <see cref="BamlRecord"/> class with empty fields.</summary>
    /// <param name="type">The record type.</param>
    internal BamlRecord(BamlRecordType type)
    {
        Type = type;
        var numbers = 0;
        var strings = 0;
        foreach (var field in BamlRecordLayout.Fields(type))
        {
            if (field == BamlFieldKind.String)
            {
                strings++;
            }
            else if (field != BamlFieldKind.ShortList)
            {
                numbers++;
            }
        }

        Numbers = new long[numbers];
        Strings = new string[strings];
        Array.Fill(Strings, string.Empty);
    }

    /// <summary>Gets the record type.</summary>
    internal BamlRecordType Type { get; }

    /// <summary>Gets the integer, byte and boolean fields in stream order.</summary>
    internal long[] Numbers { get; }

    /// <summary>Gets the string fields in stream order.</summary>
    internal string[] Strings { get; }

    /// <summary>Gets the list of 16-bit integers of a namespace declaration.</summary>
    internal short[] Ids { get; private set; } = [];

    /// <summary>Gets the bytes that follow the declared fields, such as the payload of a custom property.</summary>
    internal byte[] Data { get; private set; } = [];

    /// <summary>Gets or sets the record whose stream offset this record stores relative to <see cref="AnchorBase"/>.</summary>
    internal BamlRecord? Anchor { get; set; }

    /// <summary>Gets or sets the record that the stored offset is measured from.</summary>
    internal BamlRecord? AnchorBase { get; set; }

    /// <summary>Gets the first numeric field as a 16-bit identifier.</summary>
    internal short FirstId => (short)Numbers[0];

    /// <summary>Gets the first string field, or an empty string when the record has none.</summary>
    internal string Value => Strings.Length > 0 ? Strings[0] : string.Empty;

    /// <summary>Creates a record with the given fields.</summary>
    /// <param name="type">The record type.</param>
    /// <param name="numbers">The numeric fields in stream order.</param>
    /// <param name="strings">The string fields in stream order.</param>
    /// <returns>The record.</returns>
    internal static BamlRecord Create(BamlRecordType type, long[] numbers, params string[] strings)
    {
        BamlRecord record = new(type);
        numbers.CopyTo(record.Numbers, 0);
        strings.CopyTo(record.Strings, 0);
        return record;
    }

    /// <summary>Sets the list of 16-bit integers of a namespace declaration.</summary>
    /// <param name="ids">The integers.</param>
    internal void SetIds(short[] ids) => Ids = ids;

    /// <summary>Sets the bytes that follow the declared fields.</summary>
    /// <param name="data">The bytes.</param>
    internal void SetData(byte[] data) => Data = data;

    /// <summary>Creates a copy of the record with its own field arrays; anchors are shared.</summary>
    /// <returns>The copy.</returns>
    internal BamlRecord Copy()
    {
        var copy = Create(Type, Numbers, Strings);
        copy.SetIds(Ids);
        copy.SetData(Data);
        copy.Anchor = Anchor;
        copy.AnchorBase = AnchorBase;
        return copy;
    }
}

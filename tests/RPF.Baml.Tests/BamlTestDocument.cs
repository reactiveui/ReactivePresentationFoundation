// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Baml.Tests;

/// <summary>Builds BAML documents from records, using the identifiers of the known types and properties.</summary>
internal sealed class BamlTestDocument
{
    /// <summary>The records of the document.</summary>
    private readonly List<BamlRecord> _records = [];

    /// <summary>Gets the records of the document.</summary>
    internal List<BamlRecord> Records => _records;

    /// <summary>Gets the identifier of a known type.</summary>
    /// <param name="fullName">The full name of the type.</param>
    /// <returns>The negative identifier.</returns>
    internal static short KnownType(string fullName)
    {
        for (var index = 1; index < BamlKnownTypes.GetCount(); index++)
        {
            if (BamlKnownTypes.GetName(index) == fullName)
            {
                return (short)-index;
            }
        }

        throw new InvalidOperationException($"{fullName} is not a known type.");
    }

    /// <summary>Gets the identifier of a known property.</summary>
    /// <param name="name">The name of the property, with the simple name of its owner and an underscore.</param>
    /// <returns>The negative identifier.</returns>
    internal static short KnownProperty(string name)
    {
        for (var index = 1; index < BamlKnownProperties.GetCount(); index++)
        {
            if (BamlKnownProperties.GetName(index) == name)
            {
                return (short)-index;
            }
        }

        throw new InvalidOperationException($"{name} is not a known property.");
    }

    /// <summary>Creates a record.</summary>
    /// <param name="type">The record type.</param>
    /// <param name="numbers">The numeric fields.</param>
    /// <param name="strings">The string fields.</param>
    /// <returns>The record.</returns>
    internal static BamlRecord Record(BamlRecordType type, long[] numbers, params string[] strings) => BamlRecord.Create(type, numbers, strings);

    /// <summary>Adds a record.</summary>
    /// <param name="type">The record type.</param>
    /// <param name="numbers">The numeric fields.</param>
    /// <param name="strings">The string fields.</param>
    /// <returns>The record.</returns>
    internal BamlRecord Add(BamlRecordType type, long[] numbers, params string[] strings)
    {
        var record = Record(type, numbers, strings);
        _records.Add(record);
        return record;
    }

    /// <summary>Adds the start of the document.</summary>
    /// <returns>This builder.</returns>
    internal BamlTestDocument Start()
    {
        _ = Add(BamlRecordType.DocumentStart, [0, 0, 0]);
        return this;
    }

    /// <summary>Adds the end of the document.</summary>
    /// <returns>This builder.</returns>
    internal BamlTestDocument End()
    {
        _ = Add(BamlRecordType.DocumentEnd, []);
        return this;
    }

    /// <summary>Adds the start of an element of a known type.</summary>
    /// <param name="fullName">The full name of the type.</param>
    /// <param name="uid">The x:Uid of the element, or null.</param>
    /// <returns>This builder.</returns>
    internal BamlTestDocument Element(string fullName, string? uid = null)
    {
        _ = Add(BamlRecordType.ElementStart, [KnownType(fullName), 0]);
        if (uid is not null)
        {
            _ = Add(BamlRecordType.DefAttribute, [BamlMapTable.UidStringId], uid);
        }

        return this;
    }

    /// <summary>Adds the end of an element.</summary>
    /// <returns>This builder.</returns>
    internal BamlTestDocument EndElement()
    {
        _ = Add(BamlRecordType.ElementEnd, []);
        return this;
    }

    /// <summary>Adds a property with a string value.</summary>
    /// <param name="property">The known property.</param>
    /// <param name="value">The value.</param>
    /// <returns>This builder.</returns>
    internal BamlTestDocument Property(string property, string value)
    {
        _ = Add(BamlRecordType.Property, [KnownProperty(property)], value);
        return this;
    }

    /// <summary>Adds a text.</summary>
    /// <param name="value">The text.</param>
    /// <returns>This builder.</returns>
    internal BamlTestDocument Text(string value)
    {
        _ = Add(BamlRecordType.Text, [], value);
        return this;
    }

    /// <summary>Writes the document.</summary>
    /// <returns>The bytes.</returns>
    internal byte[] ToBytes()
    {
        using MemoryStream stream = new();
        BamlRecordWriter.Write(new(BamlDocument.CreateVersion(), _records), stream);
        return stream.ToArray();
    }

    /// <summary>Writes the document to a new readable stream.</summary>
    /// <returns>The stream.</returns>
    internal MemoryStream ToStream() => new(ToBytes());
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Baml2006;
using System.Windows.Controls;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the node stream produced by <see cref="Baml2006Reader"/> from hand-built BAML.</summary>
public sealed class Baml2006ReaderTests
{
    /// <summary>The DocumentStart record type.</summary>
    private const byte DocumentStart = 1;

    /// <summary>The DocumentEnd record type.</summary>
    private const byte DocumentEnd = 2;

    /// <summary>The ElementStart record type.</summary>
    private const byte ElementStart = 3;

    /// <summary>The ElementEnd record type.</summary>
    private const byte ElementEnd = 4;

    /// <summary>The Property record type.</summary>
    private const byte Property = 5;

    /// <summary>The Text record type.</summary>
    private const byte Text = 16;

    /// <summary>The AssemblyInfo record type.</summary>
    private const byte AssemblyInfo = 28;

    /// <summary>The TypeInfo record type.</summary>
    private const byte TypeInfo = 29;

    /// <summary>The AttributeInfo record type.</summary>
    private const byte AttributeInfo = 31;

    /// <summary>The ContentProperty record type.</summary>
    private const byte ContentProperty = 46;

    /// <summary>The length of the signature in the header.</summary>
    private const int SignatureLength = 12;

    /// <summary>The number of bytes of the DocumentStart payload.</summary>
    private const int DocumentStartPayload = 6;

    /// <summary>The number of version bytes of the header.</summary>
    private const int VersionBytes = 12;

    /// <summary>The size in bytes of a 16-bit identifier.</summary>
    private const int ShortSize = 2;

    /// <summary>The fixed bytes of a TypeInfo record.</summary>
    private const int TypeInfoFixed = 4;

    /// <summary>The fixed bytes of an AttributeInfo record.</summary>
    private const int AttributeInfoFixed = 5;

    /// <summary>The number of nodes of a single element with one member and one value.</summary>
    private const int ExpectedNodeCount = 5;

    /// <summary>A Button with a Content property record yields the object, member and value nodes.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task PropertyRecordProducesMemberAndValue()
    {
        await using var stream = Build(static writer =>
        {
            WriteElementStart(writer);
            Table(writer, Property, "Hello", ShortSize);
            writer.Write(ElementEnd);
        });

        var nodes = ReadAll(stream, out var values);

        await Assert.That(nodes.Count).IsEqualTo(ExpectedNodeCount);
        await Assert.That(nodes[0]).IsEqualTo(XamlNodeType.StartObject);
        await Assert.That(nodes[1]).IsEqualTo(XamlNodeType.StartMember);
        await Assert.That(nodes[2]).IsEqualTo(XamlNodeType.Value);
        await Assert.That(nodes[3]).IsEqualTo(XamlNodeType.EndMember);
        await Assert.That(nodes[4]).IsEqualTo(XamlNodeType.EndObject);
        await Assert.That((string)values[0]).IsEqualTo("Hello");
    }

    /// <summary>Text after a content property record is written into that property.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task TextUsesTheContentProperty()
    {
        await using var stream = Build(static writer =>
        {
            WriteElementStart(writer);
            writer.Write(ContentProperty);
            writer.Write((short)0);
            Table(writer, Text, "Body", 0);
            writer.Write(ElementEnd);
        });

        var nodes = ReadAll(stream, out var values);

        await Assert.That(nodes.Count).IsEqualTo(ExpectedNodeCount);
        await Assert.That(nodes[1]).IsEqualTo(XamlNodeType.StartMember);
        await Assert.That((string)values[0]).IsEqualTo("Body");
    }

    /// <summary>The reader exposes the schema context and reaches the end of the stream.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ReaderReportsEndOfFile()
    {
        await using var stream = Build(static writer =>
        {
            WriteElementStart(writer);
            writer.Write(ElementEnd);
        });
        using Baml2006Reader reader = new(stream);
        var count = 0;
        while (reader.Read())
        {
            count++;
        }

        await Assert.That(count).IsGreaterThan(0);

        await Assert.That(reader.IsEof).IsTrue();
        await Assert.That(reader.SchemaContext).IsNotNull();
    }

    /// <summary>Records are ignored by the node stream: a stream with only a header produces no nodes.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task EmptyDocumentProducesNoNodes()
    {
        await using var stream = Build(static _ => { });
        using Baml2006Reader reader = new(stream);

        await Assert.That(reader.Read()).IsFalse();
    }

    /// <summary>Builds a BAML stream with the Button type tables.</summary>
    /// <param name="body">Writes the element records.</param>
    /// <returns>The positioned stream.</returns>
    private static MemoryStream Build(Action<BinaryWriter> body)
    {
        MemoryStream stream = new();
        using (BinaryWriter writer = new(stream, Encoding.UTF8, true))
        {
            writer.Write(SignatureLength);
            writer.Write(new byte[SignatureLength + VersionBytes]);
            writer.Write(DocumentStart);
            writer.Write(new byte[DocumentStartPayload]);
            Table(writer, AssemblyInfo, typeof(Button).Assembly.GetName().Name!, ShortSize);
            Table(writer, TypeInfo, typeof(Button).FullName!, TypeInfoFixed);
            Table(writer, AttributeInfo, nameof(Button.Content), AttributeInfoFixed);
            body(writer);
            writer.Write(DocumentEnd);
        }

        stream.Position = 0;
        return stream;
    }

    /// <summary>Writes the Button ElementStart record.</summary>
    /// <param name="writer">The writer.</param>
    private static void WriteElementStart(BinaryWriter writer)
    {
        writer.Write(ElementStart);
        writer.Write((short)0);
        writer.Write((sbyte)0);
    }

    /// <summary>Writes a variable-size record with zeroed fixed bytes and a string.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="type">The record type.</param>
    /// <param name="text">The string.</param>
    /// <param name="fixedLength">The number of zero bytes before the string.</param>
    private static void Table(BinaryWriter writer, byte type, string text, int fixedLength)
    {
        writer.Write(type);
        writer.Write((byte)0);
        writer.Write(new byte[fixedLength]);
        writer.Write(text);
    }

    /// <summary>Reads every node of a stream.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="values">Receives the value nodes.</param>
    /// <returns>The node types.</returns>
    private static List<XamlNodeType> ReadAll(Stream stream, out List<object> values)
    {
        List<XamlNodeType> nodes = [];
        values = [];
        using Baml2006Reader reader = new(stream);
        while (reader.Read())
        {
            nodes.Add(reader.NodeType);
            if (reader.NodeType == XamlNodeType.Value)
            {
                values.Add(reader.Value);
            }
        }

        return nodes;
    }
}

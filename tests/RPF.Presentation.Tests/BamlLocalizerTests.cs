// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Controls;
using System.Windows.Markup.Localizer;

namespace RPF.Presentation.Tests;

/// <summary>Verifies <see cref="BamlLocalizer"/> against hand-built BAML.</summary>
public sealed class BamlLocalizerTests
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

    /// <summary>The AssemblyInfo record type.</summary>
    private const byte AssemblyInfo = 28;

    /// <summary>The TypeInfo record type.</summary>
    private const byte TypeInfo = 29;

    /// <summary>The AttributeInfo record type.</summary>
    private const byte AttributeInfo = 31;

    /// <summary>The DefAttribute record type.</summary>
    private const byte DefAttribute = 25;

    /// <summary>The string identifier of the Uid directive.</summary>
    private const short UidId = -2;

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

    /// <summary>A string property of an element with an x:Uid becomes a localizable resource.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ExtractsStringPropertyOfUidElement()
    {
        await using var stream = Build();
        BamlLocalizer localizer = new(stream);

        var dictionary = localizer.ExtractResources();

        await Assert.That(dictionary.Count).IsEqualTo(1);
        var found = false;
        foreach (System.Collections.DictionaryEntry entry in dictionary)
        {
            found = ((BamlLocalizableResourceKey)entry.Key).Uid == "Button_1"
                && ((BamlLocalizableResource)entry.Value!).Content == "Hello";
        }

        await Assert.That(found).IsTrue();
    }

    /// <summary>Writing localized BAML is not supported.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task UpdateBamlIsNotSupported()
    {
        await using var stream = Build();
        await using MemoryStream target = new();
        BamlLocalizer localizer = new(stream);
        var dictionary = localizer.ExtractResources();

        await Assert.That(() => localizer.UpdateBaml(target, dictionary)).Throws<NotSupportedException>();
    }

    /// <summary>Builds a BAML stream with a Button that has an x:Uid and Content.</summary>
    /// <returns>The positioned stream.</returns>
    private static MemoryStream Build()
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
            writer.Write(ElementStart);
            writer.Write((short)0);
            writer.Write((sbyte)0);
            writer.Write(DefAttribute);
            using (MemoryStream payload = new())
            {
                using BinaryWriter inner = new(payload, Encoding.UTF8, true);
                inner.Write("Button_1");
                inner.Write(UidId);
                inner.Flush();
                writer.Write((byte)payload.Length);
                writer.Write(payload.ToArray());
            }

            Table(writer, Property, "Hello", ShortSize);
            writer.Write(ElementEnd);
            writer.Write(DocumentEnd);
        }

        stream.Position = 0;
        return stream;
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
}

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

    /// <summary>The minor version of the supported format.</summary>
    private const ushort VersionMinor = 96;

    /// <summary>The number of version pairs of the header.</summary>
    private const int VersionPairs = 3;

    /// <summary>The number of bytes of the DocumentStart payload.</summary>
    private const int DocumentStartPayload = 6;

    /// <summary>The largest body that a record with a one byte size field can have.</summary>
    private const int LargestSmallBody = 126;

    /// <summary>The number of resources of the button: its content and its property.</summary>
    private const int ResourceCount = 2;

    /// <summary>The Uid of the button.</summary>
    private const string ButtonUid = "Button_1";

    /// <summary>The name of the content property.</summary>
    private const string ContentName = "Content";

    /// <summary>A string property of an element with an x:Uid becomes a localizable resource.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ExtractsStringPropertyOfUidElement()
    {
        await using var stream = Build();
        BamlLocalizer localizer = new(stream);

        var dictionary = localizer.ExtractResources();

        await Assert.That(dictionary.Count).IsEqualTo(ResourceCount);
        var found = false;
        foreach (System.Collections.DictionaryEntry entry in dictionary)
        {
            var key = (BamlLocalizableResourceKey)entry.Key;
            found |= key.Uid == ButtonUid && key.PropertyName == ContentName && ((BamlLocalizableResource)entry.Value!).Content == "Hello";
        }

        await Assert.That(found).IsTrue();
    }

    /// <summary>A localized property is written into BAML that the localizer reads back with the translation.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task UpdatesTheStringPropertyOfUidElement()
    {
        await using var stream = Build();
        BamlLocalizer localizer = new(stream);
        var dictionary = localizer.ExtractResources();
        foreach (System.Collections.DictionaryEntry entry in dictionary)
        {
            if (((BamlLocalizableResourceKey)entry.Key).PropertyName == ContentName)
            {
                ((BamlLocalizableResource)entry.Value!).Content = "Bonjour";
            }
        }

        await using MemoryStream target = new();
        localizer.UpdateBaml(target, dictionary);
        target.Position = 0;
        var updated = new BamlLocalizer(target).ExtractResources();

        var found = false;
        foreach (System.Collections.DictionaryEntry entry in updated)
        {
            found |= ((BamlLocalizableResourceKey)entry.Key).PropertyName == ContentName && ((BamlLocalizableResource)entry.Value!).Content == "Bonjour";
        }

        await Assert.That(found).IsTrue();
    }

    /// <summary>Builds a BAML stream with a Button that has an x:Uid and Content.</summary>
    /// <returns>The positioned stream.</returns>
    private static MemoryStream Build()
    {
        MemoryStream stream = new();
        using (BinaryWriter writer = new(stream, Encoding.UTF8, true))
        {
            writer.Write(SignatureLength);
            writer.Write(Encoding.Unicode.GetBytes("MSBAML"));
            for (var pair = 0; pair < VersionPairs; pair++)
            {
                writer.Write((ushort)0);
                writer.Write(VersionMinor);
            }

            writer.Write(DocumentStart);
            writer.Write(new byte[DocumentStartPayload]);
            Variable(writer, AssemblyInfo, static body =>
            {
                body.Write((short)0);
                body.Write(typeof(Button).Assembly.GetName().Name!);
            });
            Variable(writer, TypeInfo, static body =>
            {
                body.Write((short)0);
                body.Write((short)0);
                body.Write(typeof(Button).FullName!);
            });
            Variable(writer, AttributeInfo, static body =>
            {
                body.Write((short)0);
                body.Write((short)0);
                body.Write((byte)0);
                body.Write(ContentName);
            });
            writer.Write(ElementStart);
            writer.Write((short)0);
            writer.Write((byte)0);
            Variable(writer, DefAttribute, static body =>
            {
                body.Write(ButtonUid);
                body.Write(UidId);
            });
            Variable(writer, Property, static body =>
            {
                body.Write((short)0);
                body.Write("Hello");
            });
            writer.Write(ElementEnd);
            writer.Write(DocumentEnd);
        }

        stream.Position = 0;
        return stream;
    }

    /// <summary>Writes a record that has a size field, which counts the size field itself.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="type">The record type.</param>
    /// <param name="writeBody">The action that writes the fields of the record, which must be shorter than the largest small body.</param>
    private static void Variable(BinaryWriter writer, byte type, Action<BinaryWriter> writeBody)
    {
        using MemoryStream payload = new();
        using (BinaryWriter inner = new(payload, Encoding.UTF8, true))
        {
            writeBody(inner);
        }

        if (payload.Length >= LargestSmallBody)
        {
            throw new InvalidOperationException("The record is too long for a one byte size field.");
        }

        writer.Write(type);
        writer.Write((byte)(payload.Length + 1));
        writer.Write(payload.ToArray());
    }
}

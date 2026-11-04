// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Documents.Serialization;
using System.Xml;
using System.Xml.Linq;

namespace RPF.Presentation.Tests;

/// <summary>Checks lossless portable persistence, legacy migration and failed-update preservation.</summary>
public sealed partial class SerializerCatalogTests
{
    /// <summary>The portable document version attribute.</summary>
    private const string VersionAttribute = "version";

    /// <summary>The portable registration key attribute.</summary>
    private const string KeyAttribute = "key";

    /// <summary>The current portable format version.</summary>
    private const string EncodedVersion = "2";

    /// <summary>The exact portable metadata encoding marker.</summary>
    private const string MetadataEncoding = "base64-utf16le";

    /// <summary>The portable metadata-encoding attribute name.</summary>
    private const string EncodingAttributeName = "encoding";

    /// <summary>The unknown XML fixture text preserved by migration and overwrite.</summary>
    private const string PreservedText = "retained";

    /// <summary>A malformed Base64 fixture that cannot be mistaken for a missing record.</summary>
    private const string InvalidBase64 = "!invalid!";

    /// <summary>Checks every UTF-16 code unit, including NUL, isolated surrogates and XML line breaks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PortableCatalogPreservesEveryUtf16CodeUnit()
    {
        using var directory = new CatalogDirectory();
        var value = string.Create(char.MaxValue + 1, 0, static (characters, _) =>
        {
            for (var index = 0; index < characters.Length; index++)
            {
                characters[index] = (char)index;
            }
        });
        Dictionary<string, string> values = [with(comparer: StringComparer.Ordinal)];
        foreach (var name in SerializerCatalogEntry.ValueNames)
        {
            values.Add(name, value);
        }

        var entry = new SerializerCatalogEntry(values, value);
        new PortableSerializerCatalog(directory.Path).Register(entry, false);
        var reopened = new PortableSerializerCatalog(directory.Path);
        var actual = reopened.ReadEntries()[0];
        await Assert.That(actual.Key).IsEqualTo(value);
        foreach (var name in SerializerCatalogEntry.ValueNames)
        {
            await Assert.That(actual[name]).IsEqualTo(value);
        }

        var document = XDocument.Load(directory.Path);
        await Assert.That((string?)document.Root!.Attribute(VersionAttribute)).IsEqualTo(EncodedVersion);
        var duplicate = await Assert.That(() => reopened.Register(entry, false)).Throws<ArgumentException>();
        await Assert.That(duplicate!.ParamName).IsEqualTo(value);
        reopened.Unregister(value);
        await Assert.That(new PortableSerializerCatalog(directory.Path).ReadEntries().Count).IsEqualTo(0);
    }

    /// <summary>Checks legacy reads are read-only and migration preserves incomplete and unknown XML.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PortableCatalogMigratesLegacyWithoutDiscardingRecords()
    {
        using var directory = new CatalogDirectory();
        var original = CreateEntry(DefaultName, "Legacy\r\n\tManufacturer");
        var document = LegacyDocument(original);
        var incomplete = new XElement(SerializerElement, new XAttribute(KeyAttribute, IncompleteKey), new XElement(DisplayName, IncompleteName));
        var unknown = new XElement("extension", new XElement("nested", "preserved"));
        document.Root!.Add(incomplete, unknown, new XComment(PreservedText));
        document.Root.Element(SerializerElement)!.Add(new XElement("extra", "unchanged"));
        await using (var writer = XmlWriter.Create(directory.Path, new XmlWriterSettings { Async = true, NewLineHandling = NewLineHandling.Entitize }))
        {
            document.Save(writer);
        }

        var before = await File.ReadAllTextAsync(directory.Path);
        var catalog = new PortableSerializerCatalog(directory.Path);
        await Assert.That(catalog.ReadEntries()[0][ManufacturerName]).IsEqualTo(original[ManufacturerName]);
        await Assert.That(await File.ReadAllTextAsync(directory.Path)).IsEqualTo(before);
        var called = false;
        var duplicate = await Assert.That(() => catalog.Register(original.Key, false, _ => called = true)).Throws<ArgumentException>();
        await Assert.That(duplicate!.ParamName).IsEqualTo(original.Key);
        await Assert.That(called).IsFalse();
        await Assert.That(await File.ReadAllTextAsync(directory.Path)).IsEqualTo(before);

        catalog.Register(CreateEntry("Added"), false);
        var migrated = XDocument.Load(directory.Path);
        const int migratedRecordCount = 3;
        const int completeRecordCount = 2;
        var actualRecordCount = 0;
        foreach (var element in migrated.Root!.Elements())
        {
            if (element.Name == SerializerElement)
            {
                actualRecordCount++;
            }
        }

        await Assert.That((string?)migrated.Root!.Attribute(VersionAttribute)).IsEqualTo(EncodedVersion);
        await Assert.That(actualRecordCount).IsEqualTo(migratedRecordCount);
        await Assert.That(migrated.Root.Element("extension")!.ToString()).IsEqualTo(unknown.ToString());
        await Assert.That(migrated.Root.Element(SerializerElement)!.Element("extra")!.Value).IsEqualTo("unchanged");
        var retainedCommentCount = 0;
        foreach (var node in migrated.Root.Nodes())
        {
            if (node is XComment comment)
            {
                retainedCommentCount++;
                await Assert.That(comment.Value).IsEqualTo(PreservedText);
            }
        }

        await Assert.That(retainedCommentCount).IsEqualTo(1);
        var entries = new PortableSerializerCatalog(directory.Path).ReadEntries();
        await Assert.That(entries.Count).IsEqualTo(completeRecordCount);
        await Assert.That(entries[0].Key).IsEqualTo(original.Key);
        await Assert.That(entries[0][ManufacturerName]).IsEqualTo(original[ManufacturerName]);
    }

    /// <summary>Checks malformed current-format keys and fields block reads and all mutations.</summary>
    /// <param name="encoded">Invalid Base64 or a truncated UTF-16 byte sequence.</param>
    /// <param name="invalidKey">Whether to corrupt the key rather than a metadata field.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(InvalidBase64, false)]
    [Arguments(InvalidBase64, true)]
    [Arguments("AA==", false)]
    [Arguments("AA==", true)]
    public async Task PortableCatalogRejectsCorruptEncodingWithoutMutation(string encoded, bool invalidKey)
    {
        using var directory = new CatalogDirectory();
        var element = new XElement(SerializerElement, new XAttribute(KeyAttribute, invalidKey ? encoded : string.Empty));
        if (!invalidKey)
        {
            element.Add(new XElement(DisplayName, encoded));
        }

        var document = new XDocument(new XElement("serializers", new XAttribute(VersionAttribute, EncodedVersion), new XAttribute(EncodingAttributeName, MetadataEncoding), element));
        document.Save(directory.Path);
        var before = await File.ReadAllTextAsync(directory.Path);
        var catalog = new PortableSerializerCatalog(directory.Path);
        await Assert.That(() => catalog.ReadEntries()).Throws<InvalidDataException>();
        await Assert.That(() => catalog.Register(CreateEntry(DefaultName), true)).Throws<InvalidDataException>();
        await Assert.That(() => catalog.Unregister(DefaultName)).Throws<InvalidDataException>();
        await Assert.That(await File.ReadAllTextAsync(directory.Path)).IsEqualTo(before);
    }

    /// <summary>Checks null metadata is validated lazily and a failed migration remains byte-for-byte unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PortableCatalogFailedWritesPreserveLegacyDocument()
    {
        using var directory = new CatalogDirectory();
        var entry = CreateEntry(DefaultName);
        LegacyDocument(entry).Save(directory.Path);
        var before = await File.ReadAllTextAsync(directory.Path);
        var catalog = new PortableSerializerCatalog(directory.Path);
        const string stagedDisplayName = "Staged";
        var failure = await Assert.That(() => catalog.Register(entry.Key, true, static setValue =>
        {
            setValue(DisplayName, stagedDisplayName);
            setValue(ManufacturerName, null!);
        })).Throws<ArgumentNullException>();
        await Assert.That(failure!.ParamName).IsEqualTo("value");
        await Assert.That(await File.ReadAllTextAsync(directory.Path)).IsEqualTo(before);
        await Assert.That(() => catalog.Register(entry.Key, true, static setValue =>
        {
            setValue(DisplayName, stagedDisplayName);
            throw new IOException("Metadata callback failed.");
        })).Throws<IOException>();
        await Assert.That(await File.ReadAllTextAsync(directory.Path)).IsEqualTo(before);
        await Assert.That(catalog.ReadEntries()[0][DisplayName]).IsEqualTo(DefaultName);
        await Assert.That(Directory.GetFiles(directory.DirectoryPath).Length).IsEqualTo(1);
    }

    /// <summary>Checks a new failed registration creates no catalog and overwrites retain untouched fields.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PortableCatalogStagesWritesAndRetainsUntouchedFields()
    {
        using var directory = new CatalogDirectory();
        var entry = CreateEntry(DefaultName);
        var catalog = new PortableSerializerCatalog(directory.Path);
        await Assert.That(() => catalog.Register(entry.Key, false, static setValue => setValue(DisplayName, null!))).Throws<ArgumentNullException>();
        await Assert.That(File.Exists(directory.Path)).IsFalse();
        catalog.Register(entry, false);
        catalog.Register(entry.Key, true, static setValue => setValue(DisplayName, "Localized"));
        await Assert.That(catalog.ReadEntries()[0][DisplayName]).IsEqualTo("Localized");
        await Assert.That(catalog.ReadEntries()[0][ManufacturerName]).IsEqualTo(entry[ManufacturerName]);
        await Assert.That(catalog.ReadEntries()[0].Key).IsEqualTo(entry.Key);
    }

    /// <summary>Checks ambiguous duplicate identities or fields fail before any catalog mutation.</summary>
    /// <param name="duplicateKey">Whether to duplicate a registration rather than a known field.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PortableCatalogRejectsAmbiguousDocuments(bool duplicateKey)
    {
        using var directory = new CatalogDirectory();
        var entry = CreateEntry(DefaultName);
        var catalog = new PortableSerializerCatalog(directory.Path);
        catalog.Register(entry, false);
        var document = XDocument.Load(directory.Path);
        var element = document.Root!.Element(SerializerElement)!;
        if (duplicateKey)
        {
            document.Root.Add(new XElement(element));
        }
        else
        {
            element.Add(new XElement(element.Element(DisplayName)!));
        }

        document.Save(directory.Path);
        var before = await File.ReadAllTextAsync(directory.Path);
        await Assert.That(() => catalog.ReadEntries()).Throws<InvalidDataException>();
        await Assert.That(() => catalog.Register(entry, true)).Throws<InvalidDataException>();
        await Assert.That(await File.ReadAllTextAsync(directory.Path)).IsEqualTo(before);
    }

    /// <summary>Checks version-two documents require the declared lossless encoding marker.</summary>
    /// <param name="encoding">An unsupported marker or null to omit it.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(null)]
    [Arguments("utf-8")]
    public async Task PortableCatalogRejectsMissingOrUnknownEncoding(string? encoding)
    {
        using var directory = new CatalogDirectory();
        var entry = CreateEntry(DefaultName);
        var catalog = new PortableSerializerCatalog(directory.Path);
        catalog.Register(entry, false);
        var document = XDocument.Load(directory.Path);
        document.Root!.SetAttributeValue(EncodingAttributeName, encoding);
        document.Save(directory.Path);
        var before = await File.ReadAllTextAsync(directory.Path);
        await Assert.That(() => catalog.ReadEntries()).Throws<InvalidDataException>();
        await Assert.That(() => catalog.Register(entry, true)).Throws<InvalidDataException>();
        await Assert.That(await File.ReadAllTextAsync(directory.Path)).IsEqualTo(before);
    }

    /// <summary>Checks malformed legacy metadata cannot be flattened or discarded during migration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PortableCatalogRejectsNestedLegacyMetadata()
    {
        using var directory = new CatalogDirectory();
        var entry = CreateEntry(DefaultName);
        var document = LegacyDocument(entry);
        document.Root!.Element(SerializerElement)!.Element(DisplayName)!.Add(new XElement("nested", PreservedText));
        document.Save(directory.Path);
        var before = await File.ReadAllTextAsync(directory.Path);
        var catalog = new PortableSerializerCatalog(directory.Path);
        await Assert.That(() => catalog.Register(entry, true)).Throws<InvalidDataException>();
        await Assert.That(await File.ReadAllTextAsync(directory.Path)).IsEqualTo(before);
    }

    /// <summary>Checks both migration and field replacement preserve non-text child nodes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PortableCatalogRetainsFieldCommentsAndProcessingInstructions()
    {
        using var directory = new CatalogDirectory();
        var entry = CreateEntry(DefaultName);
        var document = LegacyDocument(entry);
        var field = document.Root!.Element(SerializerElement)!.Element(DisplayName)!;
        field.Add(new XComment(PreservedText), new XProcessingInstruction("metadata", PreservedText));
        document.Save(directory.Path);
        new PortableSerializerCatalog(directory.Path).Register(entry, true);
        var actual = XDocument.Load(directory.Path).Root!.Element(SerializerElement)!.Element(DisplayName)!;
        var commentCount = 0;
        var instructionCount = 0;
        foreach (var node in actual.Nodes())
        {
            if (node is XComment comment)
            {
                commentCount++;
                await Assert.That(comment.Value).IsEqualTo(PreservedText);
            }
            else if (node is XProcessingInstruction instruction)
            {
                instructionCount++;
                await Assert.That(instruction.Data).IsEqualTo(PreservedText);
            }
        }

        await Assert.That(commentCount).IsEqualTo(1);
        await Assert.That(instructionCount).IsEqualTo(1);
        await Assert.That(new PortableSerializerCatalog(directory.Path).ReadEntries()[0][DisplayName]).IsEqualTo(DefaultName);
    }

    /// <summary>Checks migration does not overwrite a previously unknown legacy encoding attribute.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PortableCatalogPreservesLegacyEncodingAttributeOnFailure()
    {
        using var directory = new CatalogDirectory();
        var entry = CreateEntry(DefaultName);
        var document = LegacyDocument(entry);
        document.Root!.SetAttributeValue(EncodingAttributeName, PreservedText);
        document.Save(directory.Path);
        var before = await File.ReadAllTextAsync(directory.Path);
        var catalog = new PortableSerializerCatalog(directory.Path);
        await Assert.That(() => catalog.Register(entry, true)).Throws<InvalidDataException>();
        await Assert.That(() => catalog.Unregister(entry.Key)).Throws<InvalidDataException>();
        await Assert.That(await File.ReadAllTextAsync(directory.Path)).IsEqualTo(before);
    }
}

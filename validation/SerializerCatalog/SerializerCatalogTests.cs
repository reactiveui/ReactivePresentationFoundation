// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.Versioning;
using System.Windows.Documents.Serialization;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Win32;
using SerializerCatalogStore = System.Windows.Documents.Serialization.SerializerCatalog;

namespace RPF.Presentation.Tests;

/// <summary>Tests the independent serializer metadata persistence foundations.</summary>
public sealed partial class SerializerCatalogTests
{
    /// <summary>The default display name used by fixtures.</summary>
    private const string DefaultName = "Serializer";

    /// <summary>The manufacturer metadata value name.</summary>
    private const string ManufacturerName = "manufacturerName";

    /// <summary>The display metadata value name.</summary>
    private const string DisplayName = "displayName";

    /// <summary>The catalog registration element name.</summary>
    private const string SerializerElement = "serializer";

    /// <summary>The incomplete registration fixture's key.</summary>
    private const string IncompleteKey = "incomplete";

    /// <summary>The incomplete registration fixture's display name.</summary>
    private const string IncompleteName = "Incomplete";

    /// <summary>Checks the default store routes by operating system without reading or writing registrations.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task DefaultCatalogUsesPlatformStorage()
    {
        var catalog = SerializerCatalogStore.CreateDefault();
        var expectedType = OperatingSystem.IsWindows() ? nameof(RegistrySerializerCatalog) : nameof(PortableSerializerCatalog);
        await Assert.That(catalog.GetType().Name).IsEqualTo(expectedType);
    }

    /// <summary>Checks the default location stays within the current user's application-data directory.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PortableCatalogDefaultPathIsUserScoped()
    {
        var userData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create);
        await Assert.That(PortableSerializerCatalog.DefaultPath).IsEqualTo(Path.Combine(userData, "RPF", "Serializers", "catalog.xml"));
        await Assert.That(Path.IsPathFullyQualified(PortableSerializerCatalog.DefaultPath)).IsTrue();
    }

    /// <summary>Checks persistence across catalog instances and exact metadata preservation.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PortableCatalogPersistsCompleteMetadata()
    {
        using var directory = new CatalogDirectory();
        var entry = CreateEntry("../serializer/<name>", "& manufacturer", string.Empty);
        new PortableSerializerCatalog(directory.Path).Register(entry, false);
        var entries = new PortableSerializerCatalog(directory.Path).ReadEntries();
        await Assert.That(entries.Count).IsEqualTo(1);
        foreach (var name in SerializerCatalogEntry.ValueNames)
        {
            await Assert.That(entries[0][name]).IsEqualTo(entry[name]);
        }

        await Assert.That(Directory.GetFiles(directory.DirectoryPath).Length).IsEqualTo(1);
    }

    /// <summary>Checks replacement, duplicate rejection and removal use WPF registration identity.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PortableCatalogUsesRegistrationIdentity()
    {
        using var directory = new CatalogDirectory();
        var first = CreateEntry(DefaultName, "First", ".first");
        var replacement = CreateEntry("serializer", "Replacement", ".second");
        var catalog = new PortableSerializerCatalog(directory.Path);
        catalog.Register(first, false);
        var duplicate = await Assert.That(() => catalog.Register(replacement, false)).Throws<ArgumentException>();
        await Assert.That(duplicate!.ParamName).IsEqualTo(replacement.Key);
        await Assert.That(catalog.ReadEntries()[0][ManufacturerName]).IsEqualTo("First");
        catalog.Register(replacement, true);
        await Assert.That(catalog.ReadEntries().Count).IsEqualTo(1);
        await Assert.That(catalog.ReadEntries()[0]["defaultFileExtension"]).IsEqualTo(".second");
        catalog.Unregister(first.Key);
        await Assert.That(new PortableSerializerCatalog(directory.Path).ReadEntries().Count).IsEqualTo(0);
        var missing = await Assert.That(() => catalog.Unregister(first.Key)).Throws<ArgumentException>();
        await Assert.That(missing!.ParamName).IsEqualTo(first.Key);
    }

    /// <summary>Checks invalid catalog files fail without being replaced by writes.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PortableCatalogPreservesInvalidFiles()
    {
        using var directory = new CatalogDirectory();
        const string invalid = "<serializers version=\"3\" />";
        await File.WriteAllTextAsync(directory.Path, invalid);
        var catalog = new PortableSerializerCatalog(directory.Path);
        await Assert.That(() => catalog.Register(CreateEntry(DefaultName), true)).Throws<InvalidDataException>();
        await Assert.That(await File.ReadAllTextAsync(directory.Path)).IsEqualTo(invalid);
        await File.WriteAllTextAsync(directory.Path, "<!DOCTYPE serializers [<!ENTITY external SYSTEM 'file:///unavailable'>]><serializers version=\"1\">&external;</serializers>");
        await Assert.That(() => catalog.ReadEntries()).Throws<XmlException>();
    }

    /// <summary>Checks missing required values are skipped and empty strings remain valid.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PortableCatalogSkipsIncompleteMetadata()
    {
        using var directory = new CatalogDirectory();
        var catalog = new PortableSerializerCatalog(directory.Path);
        var document = LegacyDocument(CreateEntry("Complete"));
        document.Root!.Add(new XElement(SerializerElement, new XAttribute(KeyAttribute, IncompleteKey), new XElement(DisplayName, IncompleteName)));
        var withoutIdentity = new XElement(document.Root.Element(SerializerElement)!);
        withoutIdentity.Attribute(KeyAttribute)!.Remove();
        document.Root.Add(withoutIdentity);
        document.Save(directory.Path);
        await Assert.That(catalog.ReadEntries().Count).IsEqualTo(1);
    }

    /// <summary>Checks original registration identity survives localized metadata refresh.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PortableCatalogPreservesOriginalKey()
    {
        using var directory = new CatalogDirectory();
        var catalog = new PortableSerializerCatalog(directory.Path);
        var original = CreateEntry(DefaultName);
        var document = LegacyDocument(original);
        document.Root!.Element(SerializerElement)!.Element(DisplayName)!.Value = "Localized name";
        document.Save(directory.Path);
        var localized = catalog.ReadEntries()[0];
        await Assert.That(localized.Key).IsEqualTo(original.Key);
        await Assert.That(localized[DisplayName]).IsEqualTo("Localized name");
        catalog.Register(localized, true);
        await Assert.That(catalog.ReadEntries().Count).IsEqualTo(1);
        catalog.Unregister(original.Key);
        await Assert.That(catalog.ReadEntries().Count).IsEqualTo(0);
    }

    /// <summary>Checks independently created instances serialize concurrent updates without lost registrations.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PortableCatalogSerializesConcurrentUpdates()
    {
        using var directory = new CatalogDirectory();
        const int registrationCount = 12;
        List<Task> tasks = [];
        for (var index = 0; index < registrationCount; index++)
        {
            var entry = CreateEntry($"Serializer{index}");
            tasks.Add(Task.Run(() => new PortableSerializerCatalog(directory.Path).Register(entry, false)));
        }

        await Task.WhenAll(tasks);
        await Assert.That(new PortableSerializerCatalog(directory.Path).ReadEntries().Count).IsEqualTo(registrationCount);
        await Assert.That(Directory.GetFiles(directory.DirectoryPath).Length).IsEqualTo(1);
    }

    /// <summary>Checks Windows registry persistence without touching machine-wide registrations.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task RegistryCatalogPersistsAndFiltersMetadata()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var path = @"SOFTWARE\RPF.Tests\SerializerCatalog\" + Guid.NewGuid().ToString("N");
        try
        {
            var catalog = new RegistrySerializerCatalog(Registry.CurrentUser, path);
            var entry = CreateEntry(DefaultName);
            catalog.Register(entry, false);
            var duplicate = await Assert.That(() =>
            {
                if (!OperatingSystem.IsWindows())
                {
                    return;
                }

                catalog.Register(entry, false);
            }).Throws<ArgumentException>();
            await Assert.That(duplicate!.ParamName).IsEqualTo(entry.Key);
            AddIncompleteRegistryEntries(path, entry);

            await Assert.That(catalog.ReadEntries().Count).IsEqualTo(1);
            foreach (var name in SerializerCatalogEntry.ValueNames)
            {
                await Assert.That(catalog.ReadEntries()[0][name]).IsEqualTo(entry[name]);
            }

            using (var key = Registry.CurrentUser.OpenSubKey($"{path}\\{entry.Key}", true)!)
            {
                key.SetValue(DisplayName, "Localized");
            }

            await Assert.That(catalog.ReadEntries()[0].Key).IsEqualTo(entry.Key);
            await Assert.That(catalog.ReadEntries()[0][DisplayName]).IsEqualTo("Localized");

            catalog.Register(CreateEntry(DefaultName, "Changed"), true);
            await Assert.That(catalog.ReadEntries()[0][ManufacturerName]).IsEqualTo("Changed");
            catalog.Unregister(entry.Key);
            await Assert.That(catalog.ReadEntries().Count).IsEqualTo(0);
            var missing = await Assert.That(() =>
            {
                if (!OperatingSystem.IsWindows())
                {
                    return;
                }

                catalog.Unregister(entry.Key);
            }).Throws<ArgumentException>();
            await Assert.That(missing!.ParamName).IsEqualTo(entry.Key);
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(path, false);
        }
    }

    /// <summary>Creates metadata deliberately referencing an unavailable assembly to detect accidental activation.</summary>
    /// <param name="displayName">The display name.</param>
    /// <param name="manufacturer">The manufacturer name.</param>
    /// <param name="extension">The default extension.</param>
    /// <returns>The complete metadata snapshot.</returns>
    internal static SerializerCatalogEntry CreateEntry(string displayName, string manufacturer = "Manufacturer", string extension = ".document") => new(
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["uiLanguage"] = "en-GB",
            [DisplayName] = displayName,
            [ManufacturerName] = manufacturer,
            ["manufacturerWebsite"] = "https://example.com/",
            ["defaultFileExtension"] = extension,
            ["assemblyName"] = "Serializer, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null",
            ["assemblyPath"] = "/does/not/exist/plugin.dll",
            ["factoryInterfaceName"] = "Unknown.Factory",
            ["assemblyVersion"] = "1.0.0.0",
            ["winFXVersion"] = "10.0.0.0",
        });

    /// <summary>Creates a legacy catalog independently of the current-format writer.</summary>
    /// <param name="entry">The legacy record's metadata and original registration key.</param>
    /// <returns>A version-one XML document.</returns>
    private static XDocument LegacyDocument(SerializerCatalogEntry entry)
    {
        var element = new XElement(SerializerElement, new XAttribute(KeyAttribute, entry.Key));
        foreach (var name in SerializerCatalogEntry.ValueNames)
        {
            element.Add(new XElement(name, entry[name]));
        }

        return new(new XElement("serializers", new XAttribute(VersionAttribute, "1"), element));
    }

    /// <summary>Creates incomplete and non-string registrations for the registry filtering test.</summary>
    /// <param name="path">The isolated registry path.</param>
    /// <param name="entry">The complete fixture supplying all other metadata.</param>
    [SupportedOSPlatform("windows")]
    private static void AddIncompleteRegistryEntries(string path, SerializerCatalogEntry entry)
    {
        using var root = Registry.CurrentUser.OpenSubKey(path, true)!;
        using var incomplete = root.CreateSubKey(IncompleteKey);
        incomplete.SetValue(DisplayName, IncompleteName);
        using var wrongType = root.CreateSubKey("wrong-type");
        foreach (var name in SerializerCatalogEntry.ValueNames)
        {
            wrongType.SetValue(name, entry[name]);
        }

        wrongType.SetValue("assemblyVersion", 1);
    }

    /// <summary>Owns a unique isolated test catalog directory.</summary>
    private sealed class CatalogDirectory : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="CatalogDirectory"/> class.</summary>
        internal CatalogDirectory()
        {
            DirectoryPath = Directory.CreateTempSubdirectory("rpf-serializer-catalog-").FullName;
            Path = System.IO.Path.Combine(DirectoryPath, "catalog.xml");
        }

        /// <summary>Gets the isolated directory path.</summary>
        internal string DirectoryPath { get; }

        /// <summary>Gets the catalog file path.</summary>
        internal string Path { get; }

        /// <inheritdoc/>
        public void Dispose() => Directory.Delete(DirectoryPath, true);
    }
}

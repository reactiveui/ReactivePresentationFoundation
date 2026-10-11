// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Windows.Documents.Serialization;
using TUnit.Core.Executors;

namespace RPF.Presentation.Tests;

/// <summary>Checks descriptor export and catalog updates without serializer activation.</summary>
public sealed class SerializerCatalogRegistrationTests
{
    /// <summary>The UI-language registry value name.</summary>
    private const string UiLanguageValueName = "uiLanguage";

    /// <summary>The manufacturer registry value name.</summary>
    private const string ManufacturerNameValueName = "manufacturerName";

    /// <summary>The manufacturer-website registry value name.</summary>
    private const string ManufacturerWebsiteValueName = "manufacturerWebsite";

    /// <summary>The default fixture manufacturer.</summary>
    private const string DefaultManufacturer = "Manufacturer";

    /// <summary>The combined validation and capture getter count.</summary>
    private const int DescriptorMetadataReadCount = 8;

    /// <summary>Checks captured metadata and WPF's ten field names, including URI string formatting.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Culture("en-GB")]
    public async Task ExportPreservesCapturedMetadata()
    {
        var factory = new RecordingFactory();
        var descriptor = SerializerDescriptor.CreateFromFactoryInstance(factory);
        factory.Name = "Changed";
        var entry = SerializerCatalogRegistration.Export(descriptor);
        await Assert.That(string.Join(",", SerializerCatalogEntry.ValueNames)).IsEqualTo(
            "uiLanguage,displayName,manufacturerName,manufacturerWebsite,defaultFileExtension,assemblyName,assemblyPath,factoryInterfaceName,assemblyVersion,winFXVersion");
        await Assert.That(entry[UiLanguageValueName]).IsEqualTo("en-GB");
        await Assert.That(entry["displayName"]).IsEqualTo("Serializer");
        await Assert.That(entry[ManufacturerNameValueName]).IsEqualTo(DefaultManufacturer);
        await Assert.That(entry[ManufacturerWebsiteValueName]).IsEqualTo(descriptor.ManufacturerWebsite.ToString());
        await Assert.That(entry["defaultFileExtension"]).IsEqualTo(".document");
        await Assert.That(entry["assemblyName"]).IsEqualTo(typeof(RecordingFactory).Assembly.FullName);
        await Assert.That(entry["assemblyPath"]).IsEqualTo(descriptor.AssemblyPath);
        await Assert.That(entry["factoryInterfaceName"]).IsEqualTo(typeof(RecordingFactory).FullName);
        await Assert.That(entry["assemblyVersion"]).IsEqualTo(descriptor.AssemblyVersion.ToString());
        await Assert.That(entry["winFXVersion"]).IsEqualTo(descriptor.WinFXVersion.ToString());
        await Assert.That(entry.Key).IsEqualTo(Identity(descriptor));
        await Assert.That(factory.MetadataReads).IsEqualTo(DescriptorMetadataReadCount);
        await Assert.That(factory.WriterCalls).IsEqualTo(0);
    }

    /// <summary>Checks export accepts WPF's empty and relative metadata without hydration parsing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExportPreservesEmptyAndRelativeMetadata()
    {
        var descriptor = SerializerDescriptor.CreateFromFactoryInstance(new RecordingFactory
        {
            Name = string.Empty,
            Manufacturer = string.Empty,
            Extension = string.Empty,
            Website = new("relative/path%20value", UriKind.Relative),
        });
        var entry = SerializerCatalogRegistration.Export(descriptor);
        await Assert.That(entry["displayName"]).IsEqualTo(string.Empty);
        await Assert.That(entry[ManufacturerNameValueName]).IsEqualTo(string.Empty);
        await Assert.That(entry["defaultFileExtension"]).IsEqualTo(string.Empty);
        await Assert.That(entry[ManufacturerWebsiteValueName]).IsEqualTo("relative/path%20value");
    }

    /// <summary>Checks language is captured when exporting, rather than when creating the descriptor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Culture("en-GB")]
    public async Task ExportUsesCurrentUiCulture()
    {
        var descriptor = SerializerDescriptor.CreateFromFactoryInstance(new RecordingFactory());
        var first = SerializerCatalogRegistration.Export(descriptor);
        var previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-FR");
            var second = SerializerCatalogRegistration.Export(descriptor);
            await Assert.That(first[UiLanguageValueName]).IsEqualTo("en-GB");
            await Assert.That(second[UiLanguageValueName]).IsEqualTo("fr-FR");
            await Assert.That(second.Key).IsEqualTo(first.Key);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    /// <summary>Checks an explicit snapshot rejects null captured metadata at its ordered setter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExportRejectsNullCapturedMetadata()
    {
        var descriptor = SerializerDescriptor.CreateFromFactoryInstance(new RecordingFactory { NullWebsiteOnSecondRead = true });
        var exception = await Assert.That(() => SerializerCatalogRegistration.Export(descriptor)).Throws<ArgumentNullException>();
        await Assert.That(exception!.ParamName).IsEqualTo("value");
    }

    /// <summary>Checks overwrite and the exported registration are forwarded to the supplied store.</summary>
    /// <param name="overwrite">The replacement policy.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RegisterUsesSuppliedCatalog(bool overwrite)
    {
        var catalog = new RecordingCatalog();
        var descriptor = SerializerDescriptor.CreateFromFactoryInstance(new RecordingFactory());
        SerializerCatalogRegistration.Register(catalog, descriptor, overwrite);
        await Assert.That(catalog.RegisteredEntry!.Key).IsEqualTo(Identity(descriptor));
        await Assert.That(catalog.RegisteredEntry[ManufacturerWebsiteValueName]).IsEqualTo(descriptor.ManufacturerWebsite.ToString());
        await Assert.That(catalog.Overwrite).IsEqualTo(overwrite);
        await Assert.That(string.Join(",", catalog.WrittenNames)).IsEqualTo(string.Join(",", SerializerCatalogEntry.ValueNames));
        await Assert.That(ReferenceEquals(catalog.WebsiteValue, descriptor.ManufacturerWebsite)).IsTrue();
    }

    /// <summary>Checks unregister needs only identity, even if unrelated second-read metadata was null.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnregisterUsesOnlyDescriptorIdentity()
    {
        var catalog = new RecordingCatalog();
        var factory = new RecordingFactory { NullWebsiteOnSecondRead = true };
        var descriptor = SerializerDescriptor.CreateFromFactoryInstance(factory);
        await Assert.That(descriptor.ManufacturerWebsite).IsNull();
        SerializerCatalogRegistration.Unregister(catalog, descriptor);
        await Assert.That(catalog.UnregisteredKey).IsEqualTo(Identity(descriptor));
        await Assert.That(catalog.RegisteredEntry).IsNull();
        await Assert.That(factory.MetadataReads).IsEqualTo(DescriptorMetadataReadCount);
        await Assert.That(factory.WriterCalls).IsEqualTo(0);
    }

    /// <summary>Checks descriptor-null validation happens before interacting with a catalog.</summary>
    /// <param name="operation">The export, registration or removal operation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task NullDescriptorThrowsBeforeCatalogAccess(int operation)
    {
        Action action = operation switch
        {
            0 => static () => _ = SerializerCatalogRegistration.Export(null!),
            1 => static () => SerializerCatalogRegistration.Register(null!, null!, false),
            _ => static () => SerializerCatalogRegistration.Unregister(null!, null!),
        };
        var exception = await Assert.That(action).Throws<ArgumentNullException>();
        await Assert.That(exception!.ParamName).IsEqualTo("serializerDescriptor");
    }

    /// <summary>Checks a missing internal store is rejected without creating a default store.</summary>
    /// <param name="unregister">Whether to remove rather than register metadata.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NullCatalogThrows(bool unregister)
    {
        var descriptor = SerializerDescriptor.CreateFromFactoryInstance(new RecordingFactory());
        var exception = await Assert.That(() =>
        {
            if (unregister)
            {
                SerializerCatalogRegistration.Unregister(null!, descriptor);
            }
            else
            {
                SerializerCatalogRegistration.Register(null!, descriptor, false);
            }
        }).Throws<ArgumentNullException>();
        await Assert.That(exception!.ParamName).IsEqualTo("catalog");
    }

    /// <summary>Checks duplicate, replacement and removal behavior across persistent catalog instances.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisterAndUnregisterPersistDescriptorMetadata()
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF.SerializerRegistration", Guid.NewGuid().ToString("N"));
        var path = Path.Combine(directory, "catalog.xml");
        try
        {
            var first = SerializerDescriptor.CreateFromFactoryInstance(new RecordingFactory());
            var replacement = SerializerDescriptor.CreateFromFactoryInstance(new RecordingFactory { Manufacturer = "Replacement" });
            SerializerCatalogRegistration.Register(new PortableSerializerCatalog(path), first, false);
            var invalid = SerializerDescriptor.CreateFromFactoryInstance(new RecordingFactory { NullWebsiteOnSecondRead = true });
            var before = await File.ReadAllTextAsync(path);
            var duplicateInvalid = await Assert.That(() => SerializerCatalogRegistration.Register(new PortableSerializerCatalog(path), invalid, false)).Throws<ArgumentException>();
            await Assert.That(duplicateInvalid!.ParamName).IsEqualTo(Identity(invalid));
            var invalidOverwrite = await Assert.That(() => SerializerCatalogRegistration.Register(new PortableSerializerCatalog(path), invalid, true)).Throws<ArgumentNullException>();
            await Assert.That(invalidOverwrite!.ParamName).IsEqualTo("value");
            await Assert.That(await File.ReadAllTextAsync(path)).IsEqualTo(before);
            var duplicate = await Assert.That(() => SerializerCatalogRegistration.Register(new PortableSerializerCatalog(path), replacement, false)).Throws<ArgumentException>();
            await Assert.That(duplicate!.ParamName).IsEqualTo(Identity(replacement));
            await Assert.That(new PortableSerializerCatalog(path).ReadEntries()[0][ManufacturerNameValueName]).IsEqualTo(DefaultManufacturer);
            SerializerCatalogRegistration.Register(new PortableSerializerCatalog(path), replacement, true);
            await Assert.That(new PortableSerializerCatalog(path).ReadEntries()[0][ManufacturerNameValueName]).IsEqualTo("Replacement");
            SerializerCatalogRegistration.Unregister(new PortableSerializerCatalog(path), first);
            await Assert.That(new PortableSerializerCatalog(path).ReadEntries().Count).IsEqualTo(0);
            var missing = await Assert.That(() => SerializerCatalogRegistration.Unregister(new PortableSerializerCatalog(path), first)).Throws<ArgumentException>();
            await Assert.That(missing!.ParamName).IsEqualTo(Identity(first));
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }

    /// <summary>Computes the WPF registration key independently of the bridge implementation.</summary>
    /// <param name="descriptor">The descriptor.</param>
    /// <returns>The registration identity.</returns>
    private static string Identity(SerializerDescriptor descriptor) => $"{descriptor.DisplayName}/{descriptor.AssemblyName}/{descriptor.AssemblyVersion}/{descriptor.WinFXVersion}";

    /// <summary>Records catalog calls without accessing the operating system's default catalog.</summary>
    private sealed class RecordingCatalog : ISerializerCatalog
    {
        /// <summary>Gets the names in actual setter invocation order.</summary>
        internal List<string> WrittenNames { get; } = [];

        /// <summary>Gets the unconverted manufacturer website passed to the store.</summary>
        internal object? WebsiteValue { get; private set; }

        /// <summary>Gets the last registered entry.</summary>
        internal SerializerCatalogEntry? RegisteredEntry { get; private set; }

        /// <summary>Gets the replacement policy.</summary>
        internal bool Overwrite { get; private set; }

        /// <summary>Gets the last removed registration key.</summary>
        internal string? UnregisteredKey { get; private set; }

        /// <inheritdoc/>
        public IReadOnlyList<SerializerCatalogEntry> ReadEntries() => throw new NotSupportedException();

        /// <inheritdoc/>
        public void Register(SerializerCatalogEntry entry, bool overwrite)
        {
            RegisteredEntry = entry;
            Overwrite = overwrite;
        }

        /// <inheritdoc/>
        public void Register(string registrationKey, bool overwrite, Action<SerializerMetadataSetter> writeMetadata)
        {
            Dictionary<string, string> values = [with(comparer: StringComparer.Ordinal)];
            writeMetadata((name, value) =>
            {
                WrittenNames.Add(name);
                if (name == ManufacturerWebsiteValueName)
                {
                    WebsiteValue = value;
                }

                values.Add(name, value.ToString()!);
            });
            RegisteredEntry = new(values, registrationKey);
            Overwrite = overwrite;
        }

        /// <inheritdoc/>
        public void Unregister(string registrationKey) => UnregisteredKey = registrationKey;
    }

    /// <summary>Records metadata access while ensuring a registration never constructs a writer.</summary>
    private sealed class RecordingFactory : ISerializerFactory
    {
        /// <summary>The number of metadata getters validated before descriptor capture.</summary>
        private const int MetadataGetterCount = 4;

        /// <inheritdoc/>
        public string DisplayName => Read(Name);

        /// <inheritdoc/>
        public string ManufacturerName => Read(Manufacturer);

        /// <inheritdoc/>
        public Uri ManufacturerWebsite => Read(NullWebsiteOnSecondRead && MetadataReads >= MetadataGetterCount ? null! : Website);

        /// <inheritdoc/>
        public string DefaultFileExtension => Read(Extension);

        /// <summary>Gets or sets the captured display name.</summary>
        internal string Name { get; set; } = "Serializer";

        /// <summary>Gets or sets the manufacturer.</summary>
        internal string Manufacturer { get; set; } = DefaultManufacturer;

        /// <summary>Gets or sets the file extension.</summary>
        internal string Extension { get; set; } = ".document";

        /// <summary>Gets or sets the website, including relative URI fixtures.</summary>
        internal Uri Website { get; set; } = new("https://example.com/path%20value?q=%2F");

        /// <summary>Gets or sets a value indicating whether the captured website is null after validation.</summary>
        internal bool NullWebsiteOnSecondRead { get; set; }

        /// <summary>Gets the total number of factory property reads.</summary>
        internal int MetadataReads { get; private set; }

        /// <summary>Gets the total number of writer construction calls.</summary>
        internal int WriterCalls { get; private set; }

        /// <inheritdoc/>
        public SerializerWriter CreateSerializerWriter(Stream stream)
        {
            WriterCalls++;
            throw new NotSupportedException();
        }

        /// <summary>Counts a factory property read.</summary>
        /// <typeparam name="T">The metadata type.</typeparam>
        /// <param name="value">The configured metadata.</param>
        /// <returns>The metadata.</returns>
        private T Read<T>(T value)
        {
            MetadataReads++;
            return value;
        }
    }
}

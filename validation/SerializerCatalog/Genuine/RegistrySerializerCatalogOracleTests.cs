// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.Versioning;
using System.Windows.Documents.Serialization;
using System.Windows.Xps.Serialization;
using Microsoft.Win32;
using TUnit.Core.Executors;

namespace RPF.WpfValidation;

/// <summary>Compares the storage foundation against genuine Windows WPF 10.0.13.</summary>
[SupportedOSPlatform("windows")]
public sealed partial class RegistrySerializerCatalogOracleTests
{
    /// <summary>Checks all stored strings against WPF's own registry writer.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task RegistryValuesMatchGenuineWpf()
    {
        var descriptor = SerializerDescriptor.CreateFromFactoryInstance(new XpsSerializerFactory());
        var entry = SerializerCatalogRegistration.Export(descriptor);
        var path = @"SOFTWARE\RPF.Tests\SerializerCatalogOracle\" + Guid.NewGuid().ToString("N");
        try
        {
            var catalog = new RegistrySerializerCatalog(Registry.CurrentUser, path);
            catalog.Register(entry, false);
            using var root = Registry.CurrentUser.OpenSubKey(path, true)!;
            using var expected = root.CreateSubKey("oracle");
            var write = typeof(SerializerDescriptor).GetMethod("WriteToRegistryKey", BindingFlags.Instance | BindingFlags.NonPublic)!;
            _ = write.Invoke(descriptor, [expected]);
            using var actual = root.OpenSubKey(entry.Key)!;
            foreach (var name in SerializerCatalogEntry.ValueNames)
            {
                await Assert.That(actual.GetValue(name)).IsEqualTo(expected.GetValue(name));
                await Assert.That(actual.GetValueKind(name)).IsEqualTo(expected.GetValueKind(name));
            }
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(path, false);
        }
    }

    /// <summary>Confirms the genuine registry reader remains unsupported on modern .NET.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task GenuineWpfRegistryHydrationThrowsPlatformNotSupported()
    {
        var descriptor = SerializerDescriptor.CreateFromFactoryInstance(new XpsSerializerFactory());
        var entry = SerializerCatalogRegistration.Export(descriptor);
        var path = @"SOFTWARE\RPF.Tests\SerializerCatalogOracle\" + Guid.NewGuid().ToString("N");
        try
        {
            new RegistrySerializerCatalog(Registry.CurrentUser, path).Register(entry, false);
            using var root = Registry.CurrentUser.OpenSubKey(path)!;
            var create = typeof(SerializerDescriptor).GetMethod("CreateFromRegistry", BindingFlags.Static | BindingFlags.NonPublic)!;
            var exception = await Assert.That(() => create.Invoke(null, [root, entry.Key])).Throws<TargetInvocationException>();
            await Assert.That(exception!.InnerException).IsTypeOf<PlatformNotSupportedException>();
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(path, false);
        }
    }

    /// <summary>Checks URI formatting, empty strings and registration-time culture against the genuine writer.</summary>
    /// <param name="website">The absolute or relative manufacturer URI.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("https://example.com/path%20value?q=%2F")]
    [Arguments("relative/path%20value")]
    [Culture("fr-FR")]
    public async Task ExportMatchesGenuineMetadataFormatting(string website)
    {
        var descriptor = SerializerDescriptor.CreateFromFactoryInstance(new MetadataFactory(new(website, UriKind.RelativeOrAbsolute)));
        var entry = SerializerCatalogRegistration.Export(descriptor);
        var path = @"SOFTWARE\RPF.Tests\SerializerCatalogExportOracle\" + Guid.NewGuid().ToString("N");
        try
        {
            using var expected = Registry.CurrentUser.CreateSubKey(path);
            var write = typeof(SerializerDescriptor).GetMethod("WriteToRegistryKey", BindingFlags.Instance | BindingFlags.NonPublic)!;
            _ = write.Invoke(descriptor, [expected]);
            await Assert.That(entry["uiLanguage"]).IsEqualTo("fr-FR");
            foreach (var name in SerializerCatalogEntry.ValueNames)
            {
                await Assert.That(entry[name]).IsEqualTo(expected.GetValue(name));
                await Assert.That(expected.GetValueKind(name)).IsEqualTo(RegistryValueKind.String);
            }
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(path, false);
        }
    }

    /// <summary>Supplies accepted metadata that makes URI serialization and empty values observable.</summary>
    /// <param name="website">The manufacturer URI.</param>
    private sealed class MetadataFactory(Uri website) : ISerializerFactory
    {
        /// <inheritdoc/>
        public string DisplayName => string.Empty;

        /// <inheritdoc/>
        public string ManufacturerName => string.Empty;

        /// <inheritdoc/>
        public Uri ManufacturerWebsite => website;

        /// <inheritdoc/>
        public string DefaultFileExtension => string.Empty;

        /// <inheritdoc/>
        public SerializerWriter CreateSerializerWriter(System.IO.Stream stream) => throw new NotSupportedException();
    }
}

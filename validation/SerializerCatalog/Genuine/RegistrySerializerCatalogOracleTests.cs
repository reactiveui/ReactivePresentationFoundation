// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Runtime.Versioning;
using System.Windows.Documents.Serialization;
using System.Windows.Xps.Serialization;
using Microsoft.Win32;

namespace RPF.WpfValidation;

/// <summary>Compares the storage foundation against genuine Windows WPF 10.0.13.</summary>
[SupportedOSPlatform("windows")]
public sealed class RegistrySerializerCatalogOracleTests
{
    /// <summary>Checks all stored strings against WPF's own registry writer.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task RegistryValuesMatchGenuineWpf()
    {
        var descriptor = SerializerDescriptor.CreateFromFactoryInstance(new XpsSerializerFactory());
        var entry = CreateEntry(descriptor);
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
        var entry = CreateEntry(descriptor);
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

    /// <summary>Snapshots the same ten fields that WPF writes.</summary>
    /// <param name="descriptor">The genuine descriptor.</param>
    /// <returns>The independent storage metadata.</returns>
    private static SerializerCatalogEntry CreateEntry(SerializerDescriptor descriptor) => new(
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["uiLanguage"] = CultureInfo.CurrentUICulture.Name,
            ["displayName"] = descriptor.DisplayName,
            ["manufacturerName"] = descriptor.ManufacturerName,
            ["manufacturerWebsite"] = descriptor.ManufacturerWebsite.ToString(),
            ["defaultFileExtension"] = descriptor.DefaultFileExtension,
            ["assemblyName"] = descriptor.AssemblyName,
            ["assemblyPath"] = descriptor.AssemblyPath,
            ["factoryInterfaceName"] = descriptor.FactoryInterfaceName,
            ["assemblyVersion"] = descriptor.AssemblyVersion.ToString(),
            ["winFXVersion"] = descriptor.WinFXVersion.ToString(),
        });
}

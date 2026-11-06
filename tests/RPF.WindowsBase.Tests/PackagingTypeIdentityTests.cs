// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Packaging;

namespace RPF.WindowsBase.Tests;

/// <summary>Verifies WPF's shared enum identity across OPC and compound storage APIs.</summary>
public sealed class PackagingTypeIdentityTests
{
    /// <summary>The complete WPF 10.0.13 WindowsBase packaging forwarding surface.</summary>
    private static readonly Type[] ExpectedPackagingForwarders =
    [
        typeof(CompressionOption),
        typeof(EncryptionOption),
        typeof(Package),
        typeof(PackagePart),
        typeof(PackagePartCollection),
        typeof(PackageProperties),
        typeof(PackageRelationship),
        typeof(PackageRelationshipCollection),
        typeof(PackageRelationshipSelector),
        typeof(PackageRelationshipSelectorType),
        typeof(PackUriHelper),
        typeof(TargetMode),
        typeof(ZipPackage),
        typeof(ZipPackagePart),
    ];

    /// <summary>WindowsBase exports every packaging forwarder present in WPF 10.0.13.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PackagingForwarderSetMatchesWpf()
    {
        var forwarded = new List<Type>();
        foreach (var type in typeof(StorageInfo).Assembly.GetForwardedTypes())
        {
            if (type.Namespace == "System.IO.Packaging")
            {
                forwarded.Add(type);
            }
        }

        await Assert.That(forwarded).IsEquivalentTo(ExpectedPackagingForwarders);
        foreach (var type in forwarded)
        {
            await Assert.That(type.Assembly).IsEqualTo(typeof(Package).Assembly);
        }
    }

    /// <summary>Historical WindowsBase-qualified names resolve to the package's canonical types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HistoricalWindowsBaseQualifiedPackagingNamesResolve()
    {
        var windowsBase = typeof(StorageInfo).Assembly;
        foreach (var type in ExpectedPackagingForwarders)
        {
            await Assert.That(windowsBase.GetType(type.FullName!)).IsEqualTo(type);
            await Assert.That(Type.GetType($"{type.FullName}, {windowsBase.FullName}")).IsEqualTo(type);
        }
    }

    /// <summary>WindowsBase resolves its historical enum names to the OPC package definitions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowsBaseForwardsPackagingEnumsToTheirDefiningAssembly()
    {
        var windowsBase = typeof(StorageInfo).Assembly;
        await Assert.That(windowsBase.GetType("System.IO.Packaging.CompressionOption")).IsEqualTo(typeof(CompressionOption));
        await Assert.That(windowsBase.GetType("System.IO.Packaging.EncryptionOption")).IsEqualTo(typeof(EncryptionOption));
        await Assert.That(typeof(CompressionOption).Assembly).IsEqualTo(typeof(Package).Assembly);
        await Assert.That(typeof(EncryptionOption).Assembly).IsEqualTo(typeof(Package).Assembly);
        await Assert.That(typeof(CompressionOption).Assembly.GetName().Name).IsEqualTo("System.IO.Packaging");
    }

    /// <summary>The compound storage member signatures use the same enum identities as OPC.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompoundStorageSignaturesUsePackageEnumTypes()
    {
        await Assert.That(typeof(StorageInfo).GetMethod(nameof(StorageInfo.CreateStream), [typeof(string), typeof(CompressionOption), typeof(EncryptionOption)])).IsNotNull();
        await Assert.That(typeof(StreamInfo).GetProperty(nameof(StreamInfo.CompressionOption))!.PropertyType).IsEqualTo(typeof(CompressionOption));
        await Assert.That(typeof(StreamInfo).GetProperty(nameof(StreamInfo.EncryptionOption))!.PropertyType).IsEqualTo(typeof(EncryptionOption));
    }

    /// <summary>A consumer can pass one compression value to both APIs without aliases or conversion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PackageAndCompoundStreamsAcceptTheSameCompressionValue()
    {
        const CompressionOption compression = CompressionOption.NotCompressed;
        await using var compoundImage = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(compoundImage);
        try
        {
            var compoundStream = container.Root.CreateStream("shared", compression, EncryptionOption.None);
            await using var packageImage = new MemoryStream();
            using var package = Package.Open(packageImage, FileMode.Create, FileAccess.ReadWrite);
            var part = package.CreatePart(new("/shared.bin", UriKind.Relative), "application/octet-stream", compression);
            await Assert.That(compoundStream.CompressionOption).IsEqualTo(part.CompressionOption);
            await Assert.That(compoundStream.EncryptionOption).IsEqualTo(EncryptionOption.None);
            container.Root.DeleteStream("shared");
            await Assert.That(compoundStream.CompressionOption).IsEqualTo(compression);
            await Assert.That(compoundStream.EncryptionOption).IsEqualTo(EncryptionOption.None);
        }
        finally
        {
            container.Close();
        }
    }
}

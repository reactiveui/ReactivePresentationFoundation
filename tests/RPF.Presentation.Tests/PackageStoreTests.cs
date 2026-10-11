// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the package store that holds packages by URI.</summary>
public sealed class PackageStoreTests
{
    /// <summary>A package added under a URI is returned for that URI.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task AddedPackageIsReturnedForItsUri()
    {
        var uri = UniqueUri();
        using var package = CreatePackage();

        PackageStore.AddPackage(uri, package);

        await Assert.That(PackageStore.GetPackage(uri)).IsSameReferenceAs(package);
        PackageStore.RemovePackage(uri);
    }

    /// <summary>A URI with no stored package reports none.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task UnknownUriReportsNoPackage()
    {
        await Assert.That(PackageStore.GetPackage(UniqueUri())).IsNull();
    }

    /// <summary>A removed package is no longer returned.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task RemovedPackageIsNoLongerReturned()
    {
        var uri = UniqueUri();
        using var package = CreatePackage();
        PackageStore.AddPackage(uri, package);

        PackageStore.RemovePackage(uri);

        await Assert.That(PackageStore.GetPackage(uri)).IsNull();
    }

    /// <summary>Adding a second package under the same URI is rejected.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DuplicateUriIsRejected()
    {
        var uri = UniqueUri();
        using var first = CreatePackage();
        using var second = CreatePackage();
        PackageStore.AddPackage(uri, first);

        await Assert.That(() => PackageStore.AddPackage(uri, second)).Throws<ArgumentException>();
        await Assert.That(PackageStore.GetPackage(uri)).IsSameReferenceAs(first);
        PackageStore.RemovePackage(uri);
    }

    /// <summary>The store rejects null arguments.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task StoreRejectsNullArguments()
    {
        await Assert.That(static () => PackageStore.AddPackage(null!, null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => PackageStore.GetPackage(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => PackageStore.RemovePackage(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Creates a new empty package in memory.</summary>
    /// <returns>The package.</returns>
    private static Package CreatePackage() => Package.Open(new MemoryStream(), FileMode.Create, FileAccess.ReadWrite);

    /// <summary>Creates a URI that no other test uses.</summary>
    /// <returns>The URI.</returns>
    private static Uri UniqueUri() => new($"pack://tests/{Guid.NewGuid():N}.zip");
}

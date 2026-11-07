// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Windows.Media;
using MS.Internal;

namespace RPF.Presentation.Tests;

/// <summary>Checks reopening font sources and ownership of returned streams.</summary>
public sealed class OpenTypeFontSourceReadTests
{
    /// <summary>Reopening a file observes a replacement made after the previous stream was closed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpenReadFileReplacedReturnsCurrentBytes()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"RPF font reopen {Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "font.ttf");
        var replacement = Path.Combine(directory, "replacement.ttf");
        try
        {
            var initial = Convert.FromHexString("010203");
            var updated = Convert.FromHexString("040506");
            await File.WriteAllBytesAsync(path, initial);
            var source = new OpenTypeFontSource(new Uri(path), 1);
            await using (var first = source.OpenRead())
            {
                await Assert.That(first.ReadByte()).IsEqualTo(initial[0]);
            }

            await File.WriteAllBytesAsync(replacement, updated);
            File.Move(replacement, path, overwrite: true);
            await using var second = source.OpenRead();
            await Assert.That(second.Position).IsEqualTo(0L);
            await Assert.That(second.ReadByte()).IsEqualTo(updated[0]);
        }
        finally
        {
            File.Delete(path);
            File.Delete(replacement);
            Directory.Delete(directory);
        }
    }

    /// <summary>File streams have independent positions and disposing one leaves another usable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpenReadFileStreamsHaveIndependentPositionsAndLifetimes()
    {
        var path = Path.Combine(Path.GetTempPath(), $"rpf-font-{Guid.NewGuid():N}.ttf");
        try
        {
            var bytes = Convert.FromHexString("0A141E");
            await File.WriteAllBytesAsync(path, bytes);
            var source = new OpenTypeFontSource(new Uri(path), 1);
            await using var first = source.OpenRead();
            await using var second = source.OpenRead();
            await Assert.That(first.ReadByte()).IsEqualTo(bytes[0]);
            await Assert.That(first.ReadByte()).IsEqualTo(bytes[1]);
            await Assert.That(second.Position).IsEqualTo(0L);
            await first.DisposeAsync();
            await Assert.That(second.ReadByte()).IsEqualTo(bytes[0]);
            await Assert.That(second.CanWrite).IsFalse();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Disposing a package part stream leaves the registered package usable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpenReadPackagePartDisposesOnlyReturnedStream()
    {
        var packageUri = new Uri($"https://font-tests.invalid/{Guid.NewGuid():N}.xps");
        var partUri = new Uri("/Fonts/face.ttf", UriKind.Relative);
        await using var storage = new MemoryStream();
        using var package = Package.Open(storage, FileMode.Create, FileAccess.ReadWrite);
        var part = package.CreatePart(partUri, "application/vnd.ms-opentype");
        var bytes = Convert.FromHexString("0B1621");
        await using (var writer = part.GetStream(FileMode.Create, FileAccess.Write))
        {
            await writer.WriteAsync(bytes);
        }

        PackageStore.AddPackage(packageUri, package);
        try
        {
            var source = new OpenTypeFontSource(PackUriHelper.Create(packageUri, partUri), 1);
            await using (var first = source.OpenRead())
            {
                await Assert.That(first.ReadByte()).IsEqualTo(bytes[0]);
                await Assert.That(first.CanWrite).IsFalse();
            }

            await Assert.That(package.PartExists(partUri)).IsTrue();
            await Assert.That(PackageStore.GetPackage(packageUri)).IsSameReferenceAs(package);
            await using var second = source.OpenRead();
            await Assert.That(second.Position).IsEqualTo(0L);
            await Assert.That(second.ReadByte()).IsEqualTo(bytes[0]);
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>Obfuscated package reads decode within the limit and leave the package caller-owned.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpenReadObfuscatedPartDecodesAndEnforcesLimit()
    {
        var packageUri = new Uri($"https://font-tests.invalid/{Guid.NewGuid():N}.xps");
        var partUri = new Uri("/Fonts/00112233-4455-6677-8899-aabbccddeeff.odttf", UriKind.Relative);
        const int obfuscatedByteCount = 32;
        var decoded = Convert.FromHexString("000102030405060708090A0B0C0D0E0F101112131415161718191A1B1C1D1E1F2021222324252627");
        var encoded = (byte[])decoded.Clone();
        var key = Convert.FromHexString("FFEEDDCCBBAA99887766554433221100");
        for (var index = 0; index < obfuscatedByteCount; index++)
        {
            encoded[index] ^= key[index % key.Length];
        }

        await using var storage = new MemoryStream();
        using var package = Package.Open(storage, FileMode.Create, FileAccess.ReadWrite);
        var part = package.CreatePart(partUri, "application/vnd.ms-package.obfuscated-opentype");
        await using (var writer = part.GetStream(FileMode.Create, FileAccess.Write))
        {
            await writer.WriteAsync(encoded);
        }

        PackageStore.AddPackage(packageUri, package);
        try
        {
            var uri = PackUriHelper.Create(packageUri, partUri);
            var source = new OpenTypeFontSource(uri, decoded.Length);
            await using (var stream = source.OpenRead())
            {
                await Assert.That(stream.Position).IsEqualTo(0L);
                await Assert.That(stream.CanWrite).IsFalse();
                await using var actual = new MemoryStream();
                await stream.CopyToAsync(actual);
                await Assert.That(Convert.ToHexString(actual.ToArray())).IsEqualTo(Convert.ToHexString(decoded));
            }

            await Assert.That(package.PartExists(partUri)).IsTrue();
            await Assert.That(PackageStore.GetPackage(packageUri)).IsSameReferenceAs(package);
            var limited = new OpenTypeFontSource(uri, decoded.Length - 1);
            await Assert.That(() => limited.OpenRead()).Throws<InvalidDataException>();
            await Assert.That(package.PartExists(partUri)).IsTrue();
            await using var reopened = source.OpenRead();
            await Assert.That(reopened.ReadByte()).IsEqualTo(decoded[0]);
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>A captured XPS origin rejects a font outside its package on each reopen.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task OpenReadCapturedDifferentPackageRejectsResource()
    {
        var origin = new Uri($"https://font-tests.invalid/{Guid.NewGuid():N}.xps");
        var other = new Uri($"https://font-tests.invalid/{Guid.NewGuid():N}.xps");
        var previous = XpsLoadingContext.ActivePackageUri;
        OpenTypeFontSource source;
        try
        {
            XpsLoadingContext.ActivePackageUri = origin;
            source = new(PackUriHelper.Create(other, new("/Fonts/face.ttf", UriKind.Relative)), 1);
        }
        finally
        {
            XpsLoadingContext.ActivePackageUri = previous;
        }

        await Assert.That(() => source.OpenRead()).Throws<FileFormatException>();
    }
}

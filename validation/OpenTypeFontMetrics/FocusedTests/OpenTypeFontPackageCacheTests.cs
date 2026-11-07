// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Windows.Media;
using MS.Internal;

namespace RPF.Presentation.Tests;

/// <summary>Checks package font cache boundaries and concurrent initialization.</summary>
[NotInParallel]
public sealed class OpenTypeFontPackageCacheTests
{
    /// <summary>The fixture length used to keep concurrent readers active during cold loads.</summary>
    private const int PaddedFontSize = 1024 * 1024;

    /// <summary>The number of callers released simultaneously to load the same package font.</summary>
    private const int ConcurrentLoadCount = 8;

    /// <summary>A cached entry remains inaccessible from an unrelated captured XPS package.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public Task WarmCacheHonorsCapturedPackageOrigin() => WithPackageFontAsync(static async (uri, length) =>
    {
        _ = new OpenTypeFontSource(uri, length).Load();

        var previousOrigin = XpsLoadingContext.ActivePackageUri;
        OpenTypeFontSource restricted;
        try
        {
            XpsLoadingContext.ActivePackageUri = NewPackageUri();
            restricted = new(uri, length);
        }
        finally
        {
            XpsLoadingContext.ActivePackageUri = previousOrigin;
        }

        await Assert.That(() => restricted.Load()).Throws<FileFormatException>();
        await Assert.That(restricted.OpenRead).Throws<FileFormatException>();
    });

    /// <summary>A source with a smaller budget rejects an already cached package entry.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public Task WarmCacheHonorsSourceByteLimit() => WithPackageFontAsync(static async (uri, length) =>
    {
        _ = new OpenTypeFontSource(uri, length).Load();
        var restricted = new OpenTypeFontSource(uri, length - 1);

        await Assert.That(() => restricted.Load()).Throws<InvalidDataException>();
        await Assert.That(restricted.OpenRead).Throws<InvalidDataException>();
    });

    /// <summary>Simultaneous cold loads can all open a font from a ZIP package in update mode.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public Task ConcurrentColdLoadsShareCompletedPackageEntry() => WithPackageFontAsync(
        static async (uri, length) =>
        {
            var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var loads = new Task<OpenTypeFontData>[ConcurrentLoadCount];
            for (var i = 0; i < loads.Length; i++)
            {
                loads[i] = LoadWhenReadyAsync(new(uri, length), start.Task);
            }

            start.SetResult();
            var snapshots = await Task.WhenAll(loads);
            foreach (var snapshot in snapshots)
            {
                await Assert.That(snapshot.Metrics.MapCharacter('A')).IsEqualTo((ushort)1);
            }

            var source = new OpenTypeFontSource(uri, length);
            await using var first = source.OpenRead();
            await using var second = source.OpenRead();
            await Assert.That(first.CanWrite).IsTrue();
            await Assert.That(second.CanWrite).IsTrue();
            first.Position = first.Length - 1;
            first.WriteByte(0x5a);
            await Assert.That(second.Position).IsEqualTo(0L);
            second.Position = second.Length - 1;
            await Assert.That(second.ReadByte()).IsEqualTo(0x5a);
        },
        minimumLength: PaddedFontSize);

    /// <summary>Starts a load when all the other loads are ready.</summary>
    /// <param name="source">The font source to load.</param>
    /// <param name="start">The shared start signal.</param>
    /// <returns>The loaded font snapshot.</returns>
    private static async Task<OpenTypeFontData> LoadWhenReadyAsync(OpenTypeFontSource source, Task start)
    {
        await start.ConfigureAwait(false);
        return source.Load();
    }

    /// <summary>Registers an isolated ZIP package and runs a test with its font URI and size.</summary>
    /// <param name="test">The test that uses the registered font.</param>
    /// <param name="minimumLength">The minimum fixture length, including trailing padding.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    private static async Task WithPackageFontAsync(Func<Uri, int, Task> test, int minimumLength = 0)
    {
        var bytes = OpenTypeFontMetricsTests.CreateFont(OpenTypeFontMetricsTests.CreateTables("bmp"));
        if (bytes.Length < minimumLength)
        {
            Array.Resize(ref bytes, minimumLength);
        }

        await using var storage = new MemoryStream();
        using var package = Package.Open(storage, FileMode.Create, FileAccess.ReadWrite);
        var packageUri = NewPackageUri();
        var partUri = new Uri("/Fonts/face.ttf", UriKind.Relative);
        var part = package.CreatePart(partUri, "application/vnd.ms-opentype");
        await using (var stream = part.GetStream(FileMode.Create, FileAccess.Write))
        {
            await stream.WriteAsync(bytes);
        }

        PackageStore.AddPackage(packageUri, package);
        try
        {
            await test(PackUriHelper.Create(packageUri, partUri), bytes.Length);
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>Creates a unique package identity that will be resolved through the package store.</summary>
    /// <returns>The package identity URI.</returns>
    private static Uri NewPackageUri() => new($"https://font-cache-tests.invalid/{Guid.NewGuid():N}.xps");
}

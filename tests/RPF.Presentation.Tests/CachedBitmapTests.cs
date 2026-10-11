// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace RPF.Presentation.Tests;

/// <summary>Checks the public shape and snapshot behavior of a cached bitmap.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class CachedBitmapTests
{
    /// <summary>The one-pixel, opaque red BMP used by the portable encoded bitmap source.</summary>
    private const string EncodedRedPixel = "Qk06AAAAAAAAADYAAAAoAAAAAQAAAAEAAAABABgAAAAAAAQAAAAAAAAAAAAAAAAAAAAAAAAAAAD/AA==";

    /// <summary>The source resolution along the horizontal axis.</summary>
    private const double HorizontalDpi = 192;

    /// <summary>The source resolution along the vertical axis.</summary>
    private const double VerticalDpi = 144;

    /// <summary>Verifies the public constructor and the two declared clone methods.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PublicSurfaceMatchesWpf()
    {
        const int constructorParameterCount = 3;
        const int publicMethodCount = 2;
        var type = typeof(CachedBitmap);
        await Assert.That(type.IsPublic && type.IsSealed).IsTrue();
        await Assert.That(type.BaseType).IsEqualTo(typeof(BitmapSource));

        var constructors = type.GetConstructors();
        await Assert.That(constructors.Length).IsEqualTo(1);
        var parameters = constructors[0].GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(constructorParameterCount);
        await AssertParameter(parameters[0], "source", typeof(BitmapSource));
        await AssertParameter(parameters[1], "createOptions", typeof(BitmapCreateOptions));
        await AssertParameter(parameters[^1], "cacheOption", typeof(BitmapCacheOption));

        const BindingFlags publicDeclared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        await Assert.That(type.GetMethods(publicDeclared).Length).IsEqualTo(publicMethodCount);
        foreach (var name in new[] { nameof(CachedBitmap.Clone), nameof(CachedBitmap.CloneCurrentValue) })
        {
            var method = type.GetMethod(name, publicDeclared, Type.EmptyTypes);
            await Assert.That(method).IsNotNull();
            await Assert.That(method!.ReturnType).IsEqualTo(type);
            await Assert.That(method.IsStatic).IsFalse();
        }
    }

    /// <summary>Verifies that the constructor identifies the absent source.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NullSourceNamesTheSourceParameter()
    {
        var exception = await Assert.That(static () => new CachedBitmap(null!, BitmapCreateOptions.None, BitmapCacheOption.OnLoad))
            .Throws<ArgumentNullException>();
        await Assert.That(exception!.ParamName).IsEqualTo("source");
    }

    /// <summary>Verifies that immediate creation requires an initialized source.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ImmediateCreationRejectsAnUninitializedSource()
    {
        var source = new BitmapImage();
        await Assert.That(() => new CachedBitmap(source, BitmapCreateOptions.None, BitmapCacheOption.OnLoad))
            .Throws<InvalidOperationException>();
    }

    /// <summary>Verifies that the supported fixture retains its dimensions, resolution, and image content.</summary>
    /// <param name="creation">The bitmap creation options.</param>
    /// <param name="cache">The cache mode.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(BitmapCreateOptions.None, BitmapCacheOption.Default)]
    [Arguments(BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad)]
    [Arguments(BitmapCreateOptions.DelayCreation, BitmapCacheOption.None)]
    [Arguments(BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnDemand)]
    [Arguments(BitmapCreateOptions.IgnoreImageCache, BitmapCacheOption.OnLoad)]
    [Arguments((BitmapCreateOptions)256, (BitmapCacheOption)256)]
    public async Task CacheOptionsPreserveDimensionsAndContent(BitmapCreateOptions creation, BitmapCacheOption cache)
    {
        var source = CreateSource();
        var bitmap = new CachedBitmap(source, creation, cache);
        await AssertSnapshot(bitmap, source);
        await Assert.That(bitmap.IsFrozen).IsFalse();
    }

    /// <summary>Verifies snapshot retention through the four Freezable copy paths.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CloneAndFrozenCopiesPreserveTheSnapshot()
    {
        var source = CreateSource();
        var bitmap = new CachedBitmap(source, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnDemand);
        CachedBitmap clone = bitmap.Clone();
        CachedBitmap current = bitmap.CloneCurrentValue();
        var frozen = (CachedBitmap)bitmap.GetAsFrozen();
        var currentFrozen = (CachedBitmap)bitmap.GetCurrentValueAsFrozen();

        foreach (var copy in new[] { clone, current, frozen, currentFrozen })
        {
            await Assert.That(copy).IsNotSameReferenceAs(bitmap);
            await AssertSnapshot(copy, source);
        }

        await Assert.That(clone.IsFrozen).IsFalse();
        await Assert.That(current.IsFrozen).IsFalse();
        await Assert.That(frozen.IsFrozen).IsTrue();
        await Assert.That(currentFrozen.IsFrozen).IsTrue();
        await Assert.That(bitmap.IsFrozen).IsFalse();
        bitmap.Freeze();
        await Assert.That(bitmap.IsFrozen).IsTrue();
        await Assert.That(bitmap.GetAsFrozen()).IsSameReferenceAs(bitmap);
        await Assert.That(bitmap.GetCurrentValueAsFrozen()).IsSameReferenceAs(bitmap);
        var expectedWidth = source.Width;
        await RunOnForeignThread(async () => await Assert.That(bitmap.Width).IsEqualTo(expectedWidth));
    }

    /// <summary>Verifies dispatcher access for cached bitmap metrics until the cache is frozen.</summary>
    /// <param name="frozen">Whether the cache is frozen before the foreign thread reads it.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BitmapMetricsFollowDispatcherAccess(bool frozen)
    {
        var bitmap = new CachedBitmap(CreateSource(), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        if (frozen)
        {
            bitmap.Freeze();
        }

        await RunOnForeignThread(async () =>
        {
            if (frozen)
            {
                await Assert.That(bitmap.PixelWidth).IsEqualTo(1);
                await Assert.That(bitmap.PixelHeight).IsEqualTo(1);
                await Assert.That(bitmap.DpiX).IsEqualTo(HorizontalDpi);
                await Assert.That(bitmap.DpiY).IsEqualTo(VerticalDpi);
                return;
            }

            await Assert.That(() => bitmap.PixelWidth).Throws<InvalidOperationException>();
            await Assert.That(() => bitmap.PixelHeight).Throws<InvalidOperationException>();
            await Assert.That(() => bitmap.DpiX).Throws<InvalidOperationException>();
            await Assert.That(() => bitmap.DpiY).Throws<InvalidOperationException>();
        });
    }

    /// <summary>Verifies foreign-thread cloning of a frozen cache over a frozen source.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FrozenCacheWithFrozenSourceCanBeClonedOnAnotherThread()
    {
        var source = CreateSource();
        source.Freeze();
        var bitmap = new CachedBitmap(source, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        bitmap.Freeze();

        await RunOnForeignThread(async () =>
        {
            var clone = bitmap.Clone();
            var current = bitmap.CloneCurrentValue();
            await Assert.That(clone.IsFrozen).IsFalse();
            await Assert.That(current.IsFrozen).IsFalse();
            await AssertSnapshot(clone, bitmap);
            await AssertSnapshot(current, bitmap);
        });
    }

    /// <summary>Verifies the clone dependency on the original unfrozen bitmap's dispatcher.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FrozenCacheWithUnfrozenSourceStillUsesTheSourceDispatcherForCloning()
    {
        var source = CreateSource();
        var bitmap = new CachedBitmap(source, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        bitmap.Freeze();
        await Assert.That(source.IsFrozen).IsFalse();

        await RunOnForeignThread(async () =>
        {
            await Assert.That(() => bitmap.Clone()).Throws<InvalidOperationException>();
            await Assert.That(() => bitmap.CloneCurrentValue()).Throws<InvalidOperationException>();
        });
    }

#if NATIVE_WPF
    /// <summary>Confirms that the oracle loaded the pinned native Windows WPF runtime.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OracleLoadsWpfTenZeroThirteen()
    {
        await Assert.That(Environment.Version.ToString()).IsEqualTo("10.0.13");
        await Assert.That(typeof(CachedBitmap).Assembly.Location.Replace('\\', '/'))
            .Contains("/Microsoft.WindowsDesktop.App/10.0.13/PresentationCore.dll");
    }

    /// <summary>Verifies that an eager native cache keeps the original pixels of a writable bitmap.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OnLoadSnapshotsWritableSourcePixels()
    {
        byte[] originalPixel = [0, 0, byte.MaxValue, byte.MaxValue];
        byte[] replacementPixel = [byte.MaxValue, 0, 0, byte.MaxValue];
        var source = new WriteableBitmap(1, 1, HorizontalDpi, VerticalDpi, PixelFormats.Bgra32, null);
        var rectangle = new Int32Rect(0, 0, 1, 1);
        source.WritePixels(rectangle, originalPixel, originalPixel.Length, 0);
        var bitmap = new CachedBitmap(source, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        source.WritePixels(rectangle, replacementPixel, replacementPixel.Length, 0);

        var pixels = new byte[originalPixel.Length];
        source.CopyPixels(pixels, pixels.Length, 0);
        await Assert.That(pixels.AsSpan().SequenceEqual(replacementPixel)).IsTrue();
        bitmap.CopyPixels(pixels, pixels.Length, 0);
        await Assert.That(pixels.AsSpan().SequenceEqual(originalPixel)).IsTrue();
    }
#else
    /// <summary>Verifies that caller-owned and returned arrays cannot mutate the portable cached bytes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PortableEncodedBytesAreDefensiveCopies()
    {
        var input = Convert.FromBase64String(EncodedRedPixel);
        var source = RPF.Presentation.BitmapSourceHost.CreateEncoded(input, 1, 1, HorizontalDpi, VerticalDpi);
        var bitmap = new CachedBitmap(source, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        input[0] = 0;
        var sourceCopy = source.GetEncodedBytes();
        sourceCopy[0] = 0;
        var cacheCopy = bitmap.GetEncodedBytes();
        cacheCopy[0] = 0;

        var expected = Convert.FromBase64String(EncodedRedPixel);
        await Assert.That(bitmap.GetEncodedBytes().AsSpan().SequenceEqual(expected)).IsTrue();
        await Assert.That(bitmap.Clone().GetEncodedBytes().AsSpan().SequenceEqual(expected)).IsTrue();
    }
#endif

    /// <summary>Creates a source with one opaque red pixel and different resolutions on each axis.</summary>
    /// <returns>The initialized bitmap source.</returns>
    private static BitmapSource CreateSource()
    {
#if NATIVE_WPF
        byte[] pixel = [0, 0, byte.MaxValue, byte.MaxValue];
        return BitmapSource.Create(1, 1, HorizontalDpi, VerticalDpi, PixelFormats.Bgra32, null, pixel, pixel.Length);
#else
        return RPF.Presentation.BitmapSourceHost.CreateEncoded(Convert.FromBase64String(EncodedRedPixel), 1, 1, HorizontalDpi, VerticalDpi);
#endif
    }

    /// <summary>Starts the assertion on a dedicated thread outside the bitmap's dispatcher.</summary>
    /// <param name="assertion">The foreign-thread operation and assertions.</param>
    /// <returns>A task that represents the operation and propagates assertion failures.</returns>
    private static Task RunOnForeignThread(Func<Task> assertion) =>
        Task.Factory.StartNew(assertion, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default).Unwrap();

    /// <summary>Checks the constructor parameter name and type.</summary>
    /// <param name="parameter">The public constructor parameter.</param>
    /// <param name="name">The native parameter name.</param>
    /// <param name="type">The native parameter type.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    private static async Task AssertParameter(ParameterInfo parameter, string name, Type type)
    {
        await Assert.That(parameter.Name).IsEqualTo(name);
        await Assert.That(parameter.ParameterType).IsEqualTo(type);
    }

    /// <summary>Checks bitmap dimensions, resolution, and content against the initialized source.</summary>
    /// <param name="bitmap">The cached snapshot.</param>
    /// <param name="source">The original bitmap.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    private static async Task AssertSnapshot(CachedBitmap bitmap, BitmapSource source)
    {
        await Assert.That(bitmap.PixelWidth).IsEqualTo(source.PixelWidth);
        await Assert.That(bitmap.PixelHeight).IsEqualTo(source.PixelHeight);
        await Assert.That(bitmap.DpiX).IsEqualTo(HorizontalDpi);
        await Assert.That(bitmap.DpiY).IsEqualTo(VerticalDpi);
        await Assert.That(bitmap.Width).IsEqualTo(source.Width);
        await Assert.That(bitmap.Height).IsEqualTo(source.Height);
#if NATIVE_WPF
        await Assert.That(bitmap.Format).IsEqualTo(source.Format);
        byte[] expected = [0, 0, byte.MaxValue, byte.MaxValue];
        var pixels = new byte[expected.Length];
        bitmap.CopyPixels(pixels, pixels.Length, 0);
        await Assert.That(pixels.AsSpan().SequenceEqual(expected)).IsTrue();
#else
        await Assert.That(bitmap.GetEncodedBytes().AsSpan().SequenceEqual(source.GetEncodedBytes())).IsTrue();
#endif
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Runtime.InteropServices;
using System.Windows.Markup;
using System.Windows.Media.Imaging;
using RPF.BitmapComponentFixture;
using ReflectionAssembly = System.Reflection.Assembly;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies the application resource assembly when invoked from a native .NET host.</summary>
public static class NativeHostResourceAssemblyProbe
{
    /// <summary>The active verification task.</summary>
    private static Task? _verification;

    /// <summary>Starts the TUnit assertions for the native validation host.</summary>
    /// <returns>Zero when the verification was started.</returns>
    [UnmanagedCallersOnly]
    public static int Run()
    {
        _verification = Verify();
        return 0;
    }

    /// <summary>Starts the component-resource assertions without assigning an application resource assembly.</summary>
    /// <returns>Zero when the verification was started.</returns>
    [UnmanagedCallersOnly]
    public static int RunComponent()
    {
        _verification = VerifyComponent();
        return 0;
    }

    /// <summary>Starts an intentionally failing assertion to verify the host reports failures.</summary>
    /// <returns>Zero when the verification was started.</returns>
    [UnmanagedCallersOnly]
    public static int RunFailure()
    {
        _verification = VerifyFailure();
        return 0;
    }

    /// <summary>Reports the asynchronous assertion state to the native host.</summary>
    /// <returns>Zero on success, one while pending, and minus one on failure.</returns>
    [UnmanagedCallersOnly]
    public static int Poll()
    {
        if (_verification is not { IsCompleted: true } task)
        {
            return 1;
        }

        return task.IsCompletedSuccessfully ? 0 : -1;
    }

    /// <summary>Returns an allocated UTF-8 description of a failed verification.</summary>
    /// <returns>The failure text, or zero when no failure is available.</returns>
    [UnmanagedCallersOnly]
    public static nint Failure() => _verification?.Exception is { } exception ? Marshal.StringToCoTaskMemUTF8(exception.ToString()) : 0;

    /// <summary>Checks the public setter and unqualified image and profile resources.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task Verify()
    {
        await Assert.That(ReflectionAssembly.GetEntryAssembly()).IsNull();
        await Assert.That(Application.ResourceAssembly).IsNull();
        Application.ResourceAssembly = null!;
        var fixture = typeof(ComponentResourceMarker).Assembly;
        Application.ResourceAssembly = fixture;
        await Assert.That(Application.ResourceAssembly).IsSameReferenceAs(fixture);
        Application.ResourceAssembly = fixture;
        await Assert.That(static () => Application.ResourceAssembly = typeof(BitmapSource).Assembly).Throws<InvalidOperationException>();
        await Assert.That(static () => Application.ResourceAssembly = null!).Throws<InvalidOperationException>();
        await Assert.That(Application.ResourceAssembly).IsSameReferenceAs(fixture);
        await VerifyPixels(string.Empty);
    }

    /// <summary>Checks a named component when there is no application resource assembly.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyComponent()
    {
        await Assert.That(ReflectionAssembly.GetEntryAssembly()).IsNull();
        await Assert.That(Application.ResourceAssembly).IsNull();
        string name = typeof(ComponentResourceMarker).Assembly.GetName().Name!;
        await VerifyPixels($"/{name};component");
        await Assert.That(Application.ResourceAssembly).IsNull();
    }

    /// <summary>Confirms an assertion failure reaches the native caller.</summary>
    /// <returns>The asynchronous assertion.</returns>
    private static async Task VerifyFailure() => await Assert.That(ReflectionAssembly.GetEntryAssembly()).IsNotNull();

    /// <summary>Checks image and profile resource loading through the color conversion extension.</summary>
    /// <param name="component">The optional component prefix.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyPixels(string component)
    {
        const int Stride = 8;
        ImageServices.Decoder = new SkiaImageDecoder();
        var package = new Uri("application:///");
        var image = PackUriHelper.Create(package, new($"{component}/rpf-generated-image.bmp", UriKind.Relative));
        var profile = PackUriHelper.Create(package, new($"{component}/rpf-generated-profile.icc", UriKind.Relative));
        var page = PackUriHelper.Create(package, new("/page.xaml", UriKind.Relative));
        var extension = new ColorConvertedBitmapExtension($"{image.AbsoluteUri} {profile.AbsoluteUri} {profile.AbsoluteUri}");
        var result = (ColorConvertedBitmap)extension.ProvideValue(new UriServices(new Uri(page, ".")));
        byte[] pixels = new byte[Stride];
        result.Source.CopyPixels(pixels, Stride, 0);
        await Assert.That(Convert.ToHexString(pixels)).IsEqualTo("0000FFFF0000FFFF");
        Array.Clear(pixels);
        result.CopyPixels(pixels, Stride, 0);
        await Assert.That(Convert.ToHexString(pixels)).IsEqualTo("0000FFFF0000FFFF");
    }

    /// <summary>Supplies the XAML base URI.</summary>
    /// <param name="baseUri">The base URI.</param>
    private sealed class UriServices(Uri baseUri) : IServiceProvider, IUriContext
    {
        /// <inheritdoc/>
        public Uri BaseUri { get; set; } = baseUri;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IUriContext) ? this : null;
    }
}

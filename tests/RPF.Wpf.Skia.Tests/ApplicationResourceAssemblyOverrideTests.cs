// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Reflection;
using System.Windows.Markup;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using RPF.BitmapComponentFixture;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks the resource-assembly handoff used by hosted applications without an entry assembly.</summary>
[NotInParallel]
public sealed class ApplicationResourceAssemblyOverrideTests
{
    /// <summary>Unqualified application image and profile resources use the supplied resource assembly.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostedResourceAssemblySuppliesImageAndProfile()
    {
        const int Stride = 8;
        ImageServices.Decoder = new SkiaImageDecoder();
        var property = typeof(BaseUriHelper).GetProperty("ResourceAssembly", BindingFlags.Static | BindingFlags.NonPublic)!;
        var previous = property.GetValue(null);
        try
        {
            property.SetValue(null, typeof(ComponentResourceMarker).Assembly);
            var package = new Uri("application:///");
            var image = PackUriHelper.Create(package, new("/rpf-generated-image.bmp", UriKind.Relative));
            var profile = PackUriHelper.Create(package, new("/rpf-generated-profile.icc", UriKind.Relative));
            var page = PackUriHelper.Create(package, new("/page.xaml", UriKind.Relative));
            var extension = new ColorConvertedBitmapExtension($"{image.AbsoluteUri} {profile.AbsoluteUri} {profile.AbsoluteUri}");
            var result = (ColorConvertedBitmap)extension.ProvideValue(new UriServices(new Uri(page, ".")));
            byte[] pixels = new byte[Stride];
            result.Source.CopyPixels(pixels, Stride, 0);
            await Assert.That(Convert.ToHexString(pixels)).IsEqualTo("0000FFFF0000FFFF");
        }
        finally
        {
            property.SetValue(null, previous);
        }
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

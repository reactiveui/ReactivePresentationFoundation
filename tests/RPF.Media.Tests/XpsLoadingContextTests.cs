// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MS.Internal;

namespace RPF.Media.Tests;

/// <summary>Verifies XPS package containment and asynchronous loading origins.</summary>
[NotInParallel]
public sealed class XpsLoadingContextTests
{
    /// <summary>The first package location.</summary>
    private const string FirstPackage = "https://example.test/a.xps";

    /// <summary>The second package location.</summary>
    private const string SecondPackage = "https://example.test/b.xps";

    /// <summary>The external resource location.</summary>
    private const string ExternalResource = "https://example.test/image.png";

    /// <summary>The resource part name.</summary>
    private const string ResourcePart = "/Resources/image.png";

    /// <summary>The page part name.</summary>
    private const string PagePart = "/page.fpage";

    /// <summary>Rejects a bitmap package outside the active XPS origin before opening it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BitmapImageRejectsAnotherPackageDuringXpsLoad()
    {
        var previous = XpsLoadingContext.ActivePackageUri;
        try
        {
            XpsLoadingContext.ActivePackageUri = new(FirstPackage);
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = Part(SecondPackage, ResourcePart);
            await Assert.That(image.EndInit).Throws<FileFormatException>();
        }
        finally
        {
            XpsLoadingContext.ActivePackageUri = previous;
        }
    }

    /// <summary>Rejects external bitmap URIs before reading or contacting them.</summary>
    /// <param name="uri">The external bitmap location.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("file:///rpf-nonexistent-image.png")]
    [Arguments("rpf-nonexistent-image.png")]
    [Arguments("http://127.0.0.1:1/image.png")]
    [Arguments("https://127.0.0.1:1/image.png")]
    public async Task BitmapImageRejectsExternalUriDuringXpsLoad(string uri)
    {
        var previous = XpsLoadingContext.ActivePackageUri;
        try
        {
            XpsLoadingContext.ActivePackageUri = new(FirstPackage);
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new(uri, UriKind.RelativeOrAbsolute);
            await Assert.That(image.EndInit).Throws<FileFormatException>();
        }
        finally
        {
            XpsLoadingContext.ActivePackageUri = previous;
        }
    }

    /// <summary>Retains the XPS boundary when delayed bitmap creation runs after parsing.</summary>
    /// <param name="uri">The external bitmap location.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("rpf-nonexistent-image.png")]
    [Arguments("http://127.0.0.1:1/image.png")]
    public async Task DelayedBitmapRetainsItsXpsOrigin(string uri)
    {
        var previous = XpsLoadingContext.ActivePackageUri;
        try
        {
            XpsLoadingContext.ActivePackageUri = new(FirstPackage);
            var image = new BitmapImage();
            image.BeginInit();
            image.CreateOptions = BitmapCreateOptions.DelayCreation;
            image.UriSource = new(uri, UriKind.RelativeOrAbsolute);
            image.EndInit();
            XpsLoadingContext.ActivePackageUri = null;
            await Assert.That(() => image.PixelWidth).Throws<FileFormatException>();
        }
        finally
        {
            XpsLoadingContext.ActivePackageUri = previous;
        }
    }

    /// <summary>Rejects an HTTP color profile outside the active XPS origin.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ColorContextRejectsHttpDuringXpsLoad()
    {
        var previous = XpsLoadingContext.ActivePackageUri;
        try
        {
            XpsLoadingContext.ActivePackageUri = new(FirstPackage);
            await Assert.That(static () => new ColorContext(new Uri(ExternalResource))).Throws<FileFormatException>();
        }
        finally
        {
            XpsLoadingContext.ActivePackageUri = previous;
        }
    }

    /// <summary>Checks containment by decoded package identity, including URI resolution edge cases.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task ExplicitChecksMatchPackageIdentityAndLegacyContexts()
    {
        var parent = Part(FirstPackage, "/Documents/1/Pages/1.fpage");
        var samePackage = Part(FirstPackage, ResourcePart);
        var otherPackage = Part(SecondPackage, ResourcePart);
        var external = new Uri(ExternalResource);
        var relative = new Uri("../Resources/image.png", UriKind.Relative);

        var application = Part("application:///", ResourcePart);
        var siteOfOrigin = Part("siteoforigin:///", ResourcePart);
        await Assert.That(XpsLoadingContext.IsXpsPackageContext(application)).IsFalse();
        await Assert.That(XpsLoadingContext.IsXpsPackageContext(siteOfOrigin)).IsFalse();
        await Assert.That(XpsLoadingContext.IsAllowedPackageRelativeUri(parent, application)).IsFalse();
        await Assert.That(XpsLoadingContext.IsAllowedPackageRelativeUri(parent, siteOfOrigin)).IsFalse();
        await Assert.That(XpsLoadingContext.IsAllowedPackageRelativeUri(application, external)).IsTrue();
        await Assert.That(XpsLoadingContext.IsXpsPackageContext(parent)).IsTrue();
        await Assert.That(XpsLoadingContext.IsXpsPackageContext(external)).IsFalse();
        await Assert.That(XpsLoadingContext.IsXpsPackageContext(relative)).IsFalse();
        await Assert.That(XpsLoadingContext.IsXpsPackageContext(null)).IsFalse();
        await Assert.That(XpsLoadingContext.IsAllowedPackageRelativeUri(parent, samePackage)).IsTrue();
        await Assert.That(XpsLoadingContext.IsAllowedPackageRelativeUri(parent, otherPackage)).IsFalse();
        await Assert.That(XpsLoadingContext.IsAllowedPackageRelativeUri(parent, external)).IsFalse();
        await Assert.That(XpsLoadingContext.IsAllowedPackageRelativeUri(parent, new("file:///tmp/image.png"))).IsFalse();
        await Assert.That(XpsLoadingContext.IsAllowedPackageRelativeUri(parent, relative)).IsTrue();
        await Assert.That(XpsLoadingContext.IsAllowedPackageRelativeUri(parent, null)).IsFalse();
        await Assert.That(XpsLoadingContext.IsAllowedPackageRelativeUri(external, otherPackage)).IsTrue();
        await Assert.That(XpsLoadingContext.IsAllowedPackageRelativeUri(relative, external)).IsTrue();
        await Assert.That(XpsLoadingContext.IsAllowedPackageRelativeUri(null, external)).IsTrue();
        await Assert.That(XpsLoadingContext.IsAllowedPackageRelativeUri(null, null)).IsFalse();
        await Assert.That(() => XpsLoadingContext.EnforcePackageRelativeUri(parent, otherPackage)).Throws<FileFormatException>();
        XpsLoadingContext.EnforcePackageRelativeUri(parent, samePackage);
    }

    /// <summary>Checks that deferred origins enforce containment while absent origins preserve ordinary loading.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task TaggedOriginsAllowUnresolvedUrisAndRejectExternalResources()
    {
        var origin = new Uri(FirstPackage);
        var part = Part(origin.AbsoluteUri, ResourcePart);
        await Assert.That(XpsLoadingContext.IsUriAllowedAgainstPackage(origin, part)).IsTrue();
        await Assert.That(XpsLoadingContext.IsUriAllowedAgainstPackage(origin, new("image.png", UriKind.Relative))).IsTrue();
        await Assert.That(XpsLoadingContext.IsUriAllowedAgainstPackage(origin, null)).IsTrue();
        await Assert.That(XpsLoadingContext.IsUriAllowedAgainstPackage(origin, new(FirstPackage))).IsFalse();
        await Assert.That(XpsLoadingContext.IsUriAllowedAgainstPackage(null, new(ExternalResource))).IsTrue();
    }

    /// <summary>Checks that child asynchronous work inherits the origin without changing the parent's loading context.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task AmbientOriginsFlowAndRemainIsolatedAcrossAsyncChildren()
    {
        var original = XpsLoadingContext.ActivePackageUri;
        var parent = Part(FirstPackage, PagePart);
        var other = Part(SecondPackage, PagePart);
        try
        {
            XpsLoadingContext.ActivePackageUri = parent;
            await Assert.That(XpsLoadingContext.IsActive).IsTrue();
            await Task.Run(async () =>
            {
                await Assert.That(XpsLoadingContext.ActivePackageUri).IsEqualTo(parent);
                await Assert.That(XpsLoadingContext.IsAllowedPackageRelativeUri(null, other)).IsFalse();
                await Assert.That(XpsLoadingContext.IsUriAllowedInCurrentContext(other)).IsFalse();
                XpsLoadingContext.ActivePackageUri = other;
                await Task.Yield();
                await Assert.That(XpsLoadingContext.IsUriAllowedInCurrentContext(other)).IsTrue();
                await Assert.That(XpsLoadingContext.IsUriAllowedInCurrentContext(parent)).IsFalse();
            });
            await Assert.That(XpsLoadingContext.ActivePackageUri).IsEqualTo(parent);
            XpsLoadingContext.ActivePackageUri = null;
            await Assert.That(XpsLoadingContext.IsActive).IsFalse();
            await Assert.That(XpsLoadingContext.IsUriAllowedInCurrentContext(other)).IsTrue();
        }
        finally
        {
            XpsLoadingContext.ActivePackageUri = original;
        }
    }

    /// <summary>Checks that local files and network shares retain their complete package boundary.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task FileAndNetworkPackagesRejectNeighboringDocumentsAndDirectFiles()
    {
        var localOrigin = new Uri("file:///documents/report.xps");
        var localPart = PackUriHelper.Create(localOrigin, new(ResourcePart, UriKind.Relative));
        var localNeighbor = Part("file:///documents/other.xps", ResourcePart);
        await Assert.That(XpsLoadingContext.IsUriAllowedAgainstPackage(localOrigin, localPart)).IsTrue();
        await Assert.That(XpsLoadingContext.IsUriAllowedAgainstPackage(localOrigin, localNeighbor)).IsFalse();
        await Assert.That(XpsLoadingContext.IsUriAllowedAgainstPackage(localOrigin, localOrigin)).IsFalse();
        await Assert.That(XpsLoadingContext.IsAllowedPackageRelativeUri(localPart, localNeighbor)).IsFalse();

        var networkOrigin = new Uri("file://server/share/report.xps");
        var networkPart = PackUriHelper.Create(networkOrigin, new(ResourcePart, UriKind.Relative));
        var otherServer = Part("file://other-server/share/report.xps", ResourcePart);
        var otherShare = Part("file://server/other-share/report.xps", ResourcePart);
        await Assert.That(XpsLoadingContext.IsUriAllowedAgainstPackage(networkOrigin, networkPart)).IsTrue();
        await Assert.That(XpsLoadingContext.IsUriAllowedAgainstPackage(networkOrigin, otherServer)).IsFalse();
        await Assert.That(XpsLoadingContext.IsUriAllowedAgainstPackage(networkOrigin, otherShare)).IsFalse();
        await Assert.That(XpsLoadingContext.IsUriAllowedAgainstPackage(networkOrigin, networkOrigin)).IsFalse();
        await Assert.That(XpsLoadingContext.IsAllowedPackageRelativeUri(networkPart, localPart)).IsFalse();
    }

    /// <summary>Checks URI equivalence without treating distinct package paths as equivalent.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task CanonicalPackageLocationsPreserveIdentityAcrossDifferentPartNames()
    {
        var origin = Part("https://EXAMPLE.TEST:443/folder/../a.xps", PagePart);
        var equivalent = Part(FirstPackage, ResourcePart);
        var distinctPath = Part("https://example.test/A.xps", ResourcePart);
        await Assert.That(XpsLoadingContext.IsAllowedPackageRelativeUri(origin, equivalent)).IsTrue();
        await Assert.That(XpsLoadingContext.IsAllowedPackageRelativeUri(origin, distinctPath)).IsFalse();
        XpsLoadingContext.EnforcePackageRelativeUri(origin, equivalent);
    }

    /// <summary>Rejects a syntactically valid outer pack URI whose authority cannot identify an absolute package.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task InvalidEncodedPackageAuthorityFailsClosed()
    {
        var parent = Part(FirstPackage, PagePart);
        var malformedPackage = new Uri("pack://not-an-absolute-package/Resources/image.png", UriKind.Absolute);
        await Assert.That(XpsLoadingContext.IsUriAllowedAgainstPackage(parent, malformedPackage)).IsFalse();
        await Assert.That(XpsLoadingContext.IsAllowedPackageRelativeUri(parent, malformedPackage)).IsFalse();
        await Assert.That(() => XpsLoadingContext.EnforcePackageRelativeUri(parent, malformedPackage)).Throws<FileFormatException>();
    }

    /// <summary>Creates a real pack URI through the same parser used by the containment implementation.</summary>
    /// <param name="package">The absolute package location.</param>
    /// <param name="part">The package-relative part name.</param>
    /// <returns>The absolute package part URI.</returns>
    private static Uri Part(string package, string part) => PackUriHelper.Create(new(package), new(part, UriKind.Relative));
}

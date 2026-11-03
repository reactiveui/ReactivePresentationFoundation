// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;
using System.Net;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that pack web requests read the parts of packages stored in the package store.</summary>
public sealed class PackWebRequestTests
{
    /// <summary>The text stored in the test part.</summary>
    private const string PartText = "hello";

    /// <summary>The content type stored with the test part.</summary>
    private const string PartContentType = "text/plain";

    /// <summary>The part name used by the tests.</summary>
    private const string PartName = "/doc.txt";

    /// <summary>The timeout that a new request starts with, in milliseconds.</summary>
    private const int DefaultTimeoutMilliseconds = 100_000;

    /// <summary>The factory creates a pack web request for a pack URI.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task FactoryCreatesARequestForThePackUri()
    {
        var uri = PackUri(UniqueUri(), PartName);

        var request = ((IWebRequestCreate)new PackWebRequestFactory()).Create(uri);

        await Assert.That(request is PackWebRequest).IsTrue();
        await Assert.That(request.RequestUri).IsEqualTo(uri);
    }

    /// <summary>A request for a URI that is not a pack URI is rejected.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task FactoryRejectsNonPackUris()
    {
        IWebRequestCreate factory = new PackWebRequestFactory();

        await Assert.That(() => factory.Create(new("https://example.com/doc.txt"))).Throws<ArgumentException>();
    }

    /// <summary>A new request reads with GET and uses default settings.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task NewRequestUsesGetAndDefaults()
    {
        var request = CreateRequest(PackUri(UniqueUri(), PartName));

        await Assert.That(request.Method).IsEqualTo("GET");
        await Assert.That(request.Headers.Count).IsEqualTo(0);
        await Assert.That(request.Timeout).IsEqualTo(DefaultTimeoutMilliseconds);
    }

    /// <summary>A response reads the stream of the part that the pack URI names.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ResponseReadsThePartStream()
    {
        var packageUri = UniqueUri();
        var requestUri = PackUri(packageUri, PartName);
        using var package = CreatePackageWithPart();
        PackageStore.AddPackage(PackUriHelper.GetPackageUri(requestUri), package);
        try
        {
            using var response = CreateRequest(requestUri).GetResponse();
            using var reader = new StreamReader(response.GetResponseStream());

            await Assert.That(await reader.ReadToEndAsync()).IsEqualTo(PartText);
            await Assert.That(response.ContentType).IsEqualTo(PartContentType);
            await Assert.That(response.ResponseUri).IsEqualTo(requestUri);
            await Assert.That(response.IsFromCache).IsFalse();
        }
        finally
        {
            PackageStore.RemovePackage(PackUriHelper.GetPackageUri(requestUri));
        }
    }

    /// <summary>A response reports the length of a seekable part.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ResponseReportsTheLengthOfThePart()
    {
        var requestUri = PackUri(UniqueUri(), PartName);
        using var package = CreatePackageWithPart();
        PackageStore.AddPackage(PackUriHelper.GetPackageUri(requestUri), package);
        try
        {
            using var response = CreateRequest(requestUri).GetResponse();

            await Assert.That(response.ContentLength).IsEqualTo((long)PartText.Length);
        }
        finally
        {
            PackageStore.RemovePackage(PackUriHelper.GetPackageUri(requestUri));
        }
    }

    /// <summary>A request for a package that is not stored fails.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task RequestForAMissingPackageFails()
    {
        var request = CreateRequest(PackUri(UniqueUri(), PartName));

        await Assert.That(() => request.GetResponse()).Throws<WebException>();
    }

    /// <summary>A request for a part the package does not hold fails.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task RequestForAMissingPartFails()
    {
        var requestUri = PackUri(UniqueUri(), "/missing.txt");
        using var package = CreatePackageWithPart();
        PackageStore.AddPackage(PackUriHelper.GetPackageUri(requestUri), package);
        try
        {
            var request = CreateRequest(requestUri);

            await Assert.That(() => request.GetResponse()).Throws<WebException>();
        }
        finally
        {
            PackageStore.RemovePackage(PackUriHelper.GetPackageUri(requestUri));
        }
    }

    /// <summary>Packages are read-only, so a request stream is refused.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task RequestStreamIsRefused()
    {
        var request = CreateRequest(PackUri(UniqueUri(), PartName));

        await Assert.That(() => request.GetRequestStream()).Throws<NotSupportedException>();
    }

    /// <summary>A request that uses a method other than GET is refused.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task NonGetMethodIsRefused()
    {
        var request = CreateRequest(PackUri(UniqueUri(), PartName));
        request.Method = "POST";

        await Assert.That(() => request.GetResponse()).Throws<NotSupportedException>();
    }

    /// <summary>A request has no inner request.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task RequestHasNoInnerRequest()
    {
        var request = CreateRequest(PackUri(UniqueUri(), PartName));

        await Assert.That(() => request.GetInnerRequest()).Throws<NotSupportedException>();
    }

    /// <summary>Closing a response closes the part stream.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ClosingTheResponseClosesThePartStream()
    {
        var requestUri = PackUri(UniqueUri(), PartName);
        using var package = CreatePackageWithPart();
        PackageStore.AddPackage(PackUriHelper.GetPackageUri(requestUri), package);
        try
        {
            var response = CreateRequest(requestUri).GetResponse();
            var stream = response.GetResponseStream();

            response.Close();

            await Assert.That(() => stream.ReadByte()).Throws<ObjectDisposedException>();
        }
        finally
        {
            PackageStore.RemovePackage(PackUriHelper.GetPackageUri(requestUri));
        }
    }

    /// <summary>Creates a pack web request for a URI.</summary>
    /// <param name="uri">The pack URI.</param>
    /// <returns>The request.</returns>
    private static PackWebRequest CreateRequest(Uri uri) => (PackWebRequest)((IWebRequestCreate)new PackWebRequestFactory()).Create(uri);

    /// <summary>Creates a pack URI for a part of a package.</summary>
    /// <param name="packageUri">The package URI.</param>
    /// <param name="partName">The part name.</param>
    /// <returns>The pack URI.</returns>
    private static Uri PackUri(Uri packageUri, string partName) =>
        PackUriHelper.Create(packageUri, PackUriHelper.CreatePartUri(new(partName, UriKind.Relative)));

    /// <summary>Creates an in-memory package that holds the test part.</summary>
    /// <returns>The package.</returns>
    private static Package CreatePackageWithPart()
    {
        var package = Package.Open(new MemoryStream(), FileMode.Create, FileAccess.ReadWrite);
        var part = package.CreatePart(PackUriHelper.CreatePartUri(new(PartName, UriKind.Relative)), PartContentType);
        using (var writer = new StreamWriter(part.GetStream(), leaveOpen: false))
        {
            writer.Write(PartText);
        }

        return package;
    }

    /// <summary>Creates a URI for a package that no other test uses.</summary>
    /// <returns>The package URI.</returns>
    private static Uri UniqueUri() => new($"file:///pack-web-{Guid.NewGuid():N}.pkg");
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;
using System.Net;
using System.Net.Cache;

namespace RPF.Presentation.Tests;

/// <summary>Compares PackWebRequestFactory, PackWebRequest and PackWebResponse with the dotnet/wpf v11.0.0 sources, for the application, the site of origin and file packages.</summary>
public sealed class PackWebRequestApplicationTests
{
    /// <summary>The text of the content files.</summary>
    private const string FileText = "content text";

    /// <summary>The text of the embedded resource.</summary>
    private const string ResourceText = "resource text";

    /// <summary>The name of the embedded resource of the test assembly.</summary>
    private const string ResourceName = "PackApplicationResource.txt";

    /// <summary>The content type that a part of the test package has.</summary>
    private const string PartContentType = "text/plain";

    /// <summary>The name of the part of the test package.</summary>
    private const string PartName = "/inner.txt";

    /// <summary>The length that a request without a body reports.</summary>
    private const long UnknownLength = -1;

    /// <summary>A timeout that is neither a duration nor infinite.</summary>
    private const int InvalidTimeout = -2;

    /// <summary>The factory serves a content file beside the application through the application authority (PackApplicationParts, ResourceContainer).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ApplicationAuthorityServesAContentFile()
    {
        var name = $"pack-content-{Guid.NewGuid():N}.txt";
        var path = Path.Combine(AppContext.BaseDirectory, name);
        await File.WriteAllTextAsync(path, FileText);
        try
        {
            using var response = Create($"pack://application:,,,/{name}").GetResponse();
            using var reader = new StreamReader(response.GetResponseStream());

            await Assert.That(await reader.ReadToEndAsync()).IsEqualTo(FileText);
            await Assert.That(response.ContentType).IsEqualTo(PartContentType);
            await Assert.That(response.ContentLength).IsEqualTo((long)FileText.Length);
            await Assert.That(response.IsFromCache).IsTrue();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>The application authority serves an embedded resource of the resource assembly, by name and with the component marker.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ApplicationAuthorityServesAnEmbeddedResource()
    {
        var assemblyName = typeof(PackWebRequestApplicationTests).Assembly.GetName().Name;
        using var plain = Create($"pack://application:,,,/{ResourceName}").GetResponse();
        using var component = Create($"pack://application:,,,/{assemblyName};component/{ResourceName}").GetResponse();
        using var plainReader = new StreamReader(plain.GetResponseStream());
        using var componentReader = new StreamReader(component.GetResponseStream());

        await Assert.That(await plainReader.ReadToEndAsync()).IsEqualTo(ResourceText);
        await Assert.That(await componentReader.ReadToEndAsync()).IsEqualTo(ResourceText);
    }

    /// <summary>The site-of-origin authority serves the files beside the application.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task SiteOfOriginAuthorityServesAFileBesideTheApplication()
    {
        var name = $"pack-origin-{Guid.NewGuid():N}.xml";
        var path = Path.Combine(AppContext.BaseDirectory, name);
        await File.WriteAllTextAsync(path, "<root/>");
        try
        {
            using var response = Create($"pack://siteoforigin:,,,/{name}").GetResponse();

            await Assert.That(response.ContentType).IsEqualTo("text/xml");
            await Assert.That(response.ResponseUri.AbsoluteUri).IsEqualTo(PackTestUris.Parse($"pack://siteoforigin:,,,/{name}").AbsoluteUri);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>The site-of-origin authority does not serve embedded resources.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task SiteOfOriginAuthorityDoesNotServeResources()
    {
        var request = Create($"pack://siteoforigin:,,,/{ResourceName}");

        await Assert.That(() => request.GetResponse()).Throws<WebException>();
    }

    /// <summary>A part that the application does not have fails with a web exception.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task MissingApplicationPartFails()
    {
        var request = Create($"pack://application:,,,/missing-{Guid.NewGuid():N}.txt");

        await Assert.That(() => request.GetResponse()).Throws<WebException>();
    }

    /// <summary>The factory refuses relative URIs and URIs of other schemes (PackWebRequestFactory.Create).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task FactoryRefusesRelativeAndForeignUris()
    {
        IWebRequestCreate factory = new PackWebRequestFactory();

        await Assert.That(() => factory.Create(new("relative.txt", UriKind.Relative))).Throws<ArgumentException>();
        await Assert.That(() => factory.Create(new("file:///x.txt"))).Throws<ArgumentException>();
        await Assert.That(() => factory.Create(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>A request for the application has no inner request and answers with the settings of the stand-in request.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ApplicationRequestHasNoInnerRequestAndStandInDefaults()
    {
        var request = Create("pack://application:,,,/x.txt");

        await Assert.That(request.GetInnerRequest()).IsNull();
        await Assert.That(request.Timeout).IsEqualTo(Timeout.Infinite);
        await Assert.That(request.Method).IsNull();
        await Assert.That(request.ContentLength).IsEqualTo(UnknownLength);
        await Assert.That(() => request.ContentLength = 1).Throws<NotSupportedException>();
        await Assert.That(() => request.Timeout = InvalidTimeout).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => request.Method = null!).Throws<ArgumentNullException>();
    }

    /// <summary>The cache policy accepts the three levels, replaces null by the default and rejects other levels (PackWebRequest.CachePolicy).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task CachePolicyAcceptsOnlyTheSupportedLevels()
    {
        var request = Create("pack://application:,,,/x.txt");
        var defaultLevel = request.CachePolicy!.Level;

        request.CachePolicy = new(RequestCacheLevel.CacheOnly);
        var cacheOnly = request.CachePolicy!.Level;
        request.CachePolicy = null;

        await Assert.That(defaultLevel).IsEqualTo(RequestCacheLevel.CacheIfAvailable);
        await Assert.That(cacheOnly).IsEqualTo(RequestCacheLevel.CacheOnly);
        await Assert.That(request.CachePolicy!.Level).IsEqualTo(RequestCacheLevel.CacheIfAvailable);
        await Assert.That(() => request.CachePolicy = new(RequestCacheLevel.Revalidate)).Throws<WebException>();
    }

    /// <summary>The application is a preloaded package, so the cache policy is not applied to it (PackWebRequest.GetResponse, respectCachePolicy is false).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task PreloadedApplicationIgnoresTheCachePolicy()
    {
        var request = Create($"pack://application:,,,/{ResourceName}");
        request.CachePolicy = new(RequestCacheLevel.BypassCache);

        using var response = request.GetResponse();

        await Assert.That(response.IsFromCache).IsTrue();
    }

    /// <summary>A stored package whose location has no request type cannot be read with the cache bypassed (PackWebRequest.GetResponse).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task BypassingTheCacheOfAnUnresolvableLocationFails()
    {
        var location = new Uri($"rpfmemory://{Guid.NewGuid():N}/");
        using var package = Package.Open(new MemoryStream(), FileMode.Create, FileAccess.ReadWrite);
        _ = package.CreatePart(PackUriHelper.CreatePartUri(new(PartName, UriKind.Relative)), PartContentType);
        var requestUri = PackUri(location);
        var key = PackUriHelper.GetPackageUri(requestUri);
        PackageStore.AddPackage(key, package);
        try
        {
            var request = Create(requestUri.AbsoluteUri);
            request.CachePolicy = new(RequestCacheLevel.BypassCache);

            await Assert.That(() => request.GetResponse()).Throws<InvalidOperationException>();
            await Assert.That(request.GetInnerRequest()).IsNull();
        }
        finally
        {
            PackageStore.RemovePackage(key);
        }
    }

    /// <summary>The cache-only policy fails when the package is not stored (PackWebRequest.GetResponse).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task CacheOnlyFailsWhenThePackageIsNotStored()
    {
        var request = Create(PackUri(new($"file:///pack-missing-{Guid.NewGuid():N}.pkg")).AbsoluteUri);
        request.CachePolicy = new(RequestCacheLevel.CacheOnly);

        await Assert.That(() => request.GetResponse()).Throws<WebException>();
    }

    /// <summary>A package at a file location that is not stored is read through the inner request (PackWebResponse over the inner response).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task PackageAtAFileLocationIsReadThroughTheInnerRequest()
    {
        var path = Path.Combine(Path.GetTempPath(), $"pack-file-{Guid.NewGuid():N}.pkg");
        using (var package = Package.Open(path, FileMode.Create, FileAccess.ReadWrite))
        {
            var part = package.CreatePart(PackUriHelper.CreatePartUri(new(PartName, UriKind.Relative)), PartContentType);
            await using var writer = new StreamWriter(part.GetStream());
            await writer.WriteAsync(FileText);
        }

        try
        {
            var uri = PackUriHelper.Create(new(path), PackUriHelper.CreatePartUri(new(PartName, UriKind.Relative)));
            var request = Create(uri.AbsoluteUri);
            var hasInner = request.GetInnerRequest() is not null;
            using var response = (PackWebResponse)request.GetResponse();
            using var reader = new StreamReader(response.GetResponseStream());

            await Assert.That(hasInner).IsTrue();
            await Assert.That(await reader.ReadToEndAsync()).IsEqualTo(FileText);
            await Assert.That(response.ContentType).IsEqualTo(PartContentType);
            await Assert.That(response.InnerResponse).IsNotNull();
            await Assert.That(response.IsFromCache).IsFalse();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>A request for a package at a file location that does not exist fails with a web exception.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task MissingPackageFileFails()
    {
        var uri = PackUriHelper.Create(new($"file:///pack-none-{Guid.NewGuid():N}.pkg"), PackUriHelper.CreatePartUri(new(PartName, UriKind.Relative)));
        var request = Create(uri.AbsoluteUri);

        await Assert.That(() => request.GetResponse()).Throws<WebException>();
    }

    /// <summary>A closed response refuses its members (PackWebResponse.CheckDisposed).</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ClosedResponseRefusesItsMembers()
    {
        var response = Create($"pack://application:,,,/{ResourceName}").GetResponse();
        response.Close();

        await Assert.That(() => response.GetResponseStream()).Throws<ObjectDisposedException>();
        await Assert.That(() => response.ContentType).Throws<ObjectDisposedException>();
    }

    /// <summary>Creates a pack web request for an absolute URI string.</summary>
    /// <param name="uri">The pack URI.</param>
    /// <returns>The request.</returns>
    private static PackWebRequest Create(string uri) => (PackWebRequest)((IWebRequestCreate)new PackWebRequestFactory()).Create(PackTestUris.Parse(uri));

    /// <summary>Creates a pack URI for the test part of a package.</summary>
    /// <param name="packageUri">The package URI.</param>
    /// <returns>The pack URI.</returns>
    private static Uri PackUri(Uri packageUri) => PackUriHelper.Create(packageUri, PackUriHelper.CreatePartUri(new(PartName, UriKind.Relative)));
}

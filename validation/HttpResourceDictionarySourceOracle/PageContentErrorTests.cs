// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Xml;

namespace HttpResourceDictionarySourceOracle;

/// <summary>Measures page-root errors from nested and direct HTTP resources in genuine WPF.</summary>
public sealed class PageContentErrorTests
{
    /// <summary>The root page route.</summary>
    private const string RootPath = "/roots/root.xaml";

    /// <summary>Checks both error chains when the process opts out before the first page load.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [Explicit]
    public async Task OptOutErrorChains()
    {
        const string switchName = "Switch.System.Windows.Markup.OptOutOfNavigationTypeRestrictiveXamlBlock";
        await Assert.That(AppContext.TryGetSwitch(switchName, out _)).IsFalse();
        AppContext.SetSwitch(switchName, true);
        await MissingNestedAndRoot();
        await MalformedNestedAndRoot();
    }

    /// <summary>Checks the exception identity and response of a nested and direct HTTP 404.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingNestedAndRoot()
    {
        RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
        await using var server = new DictionaryServer { RootMode = "page", RootSource = "../dict/missing.xaml" };
        Uri missing = new(server.BaseUri, "/dict/missing.xaml");
        var nested = new PageContent { Source = new(server.BaseUri, RootPath) };
        var outer = await Assert.That(() => nested.GetPageRoot(false)).Throws<XamlParseException>();
        var inner = await Assert.That(outer!.InnerException).IsTypeOf<WebException>();
        await VerifyMissing(inner!, missing);
        var direct = new PageContent { Source = missing };
        var directError = await Assert.That(() => direct.GetPageRoot(false)).Throws<WebException>();
        await VerifyMissing(directError!, missing);
        await Assert.That(string.Join(",", server.Requests)).IsEqualTo("/roots/root.xaml,/dict/missing.xaml,/dict/missing.xaml");
    }

    /// <summary>Checks malformed nested and direct XML retain their exception chains.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MalformedNestedAndRoot()
    {
        RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
        await using var server = new DictionaryServer { RootMode = "page", RootSource = "../dict/malformed.xaml" };
        await VerifyMalformed(new PageContent { Source = new(server.BaseUri, RootPath) });
        await VerifyMalformed(new PageContent { Source = new(server.BaseUri, "/dict/malformed.xaml") });
        await Assert.That(string.Join(",", server.Requests)).IsEqualTo("/roots/root.xaml,/dict/malformed.xaml,/dict/malformed.xaml");
    }

    /// <summary>Checks a 404 preserves its HTTP response.</summary>
    /// <param name="error">The HTTP error.</param>
    /// <param name="uri">The expected response URI.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyMissing(WebException error, Uri uri)
    {
        await Assert.That(error.InnerException).IsNull();
        await Assert.That(error.Status).IsEqualTo(WebExceptionStatus.ProtocolError);
        using WebResponse? response = error.Response;
        var http = await Assert.That(response).IsTypeOf<HttpWebResponse>();
        await Assert.That(http!.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
        await Assert.That(http.ResponseUri).IsEqualTo(uri);
    }

    /// <summary>Checks the malformed XML exception chain.</summary>
    /// <param name="content">The page to load.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyMalformed(PageContent content)
    {
        var error = await Assert.That(() => content.GetPageRoot(false)).Throws<XamlParseException>();
        var inner = await Assert.That(error!.InnerException).IsTypeOf<XmlException>();
        await Assert.That(inner!.InnerException).IsNull();
    }
}

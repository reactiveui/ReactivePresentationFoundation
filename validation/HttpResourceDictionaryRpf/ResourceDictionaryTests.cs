// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
extern alias Packaging;

using System.IO.Packaging;
using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using RPF.Presentation.Tests;
using TUnit.Core.Executors;

[assembly: TestExecutor<DispatcherTestExecutor>]

namespace HttpResourceDictionaryRpf;

/// <summary>Checks HTTP dictionary conversion, reader provenance and package boundaries.</summary>
public sealed class ResourceDictionaryTests
{
    /// <summary>The imported brush key.</summary>
    private const string LoadedKey = "loaded";

    /// <summary>The ordinary HTTP source route.</summary>
    private const string ValidRoute = "/dict/ok.bin";

    /// <summary>The receiver's old local key.</summary>
    private const string LocalKey = "local";

    /// <summary>The direct Source setter entry point.</summary>
    private const string DirectMode = "direct";

    /// <summary>The document reference entry point.</summary>
    private const string DocumentMode = "document";

    /// <summary>The initial HTTP request prefix used by document and page entry points.</summary>
    private const string RootRequestPrefix = "/roots/root.xaml,";

    /// <summary>Checks fresh-process converter registration after requests and protocol failures occur.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Explicit]
    public async Task ColdConverterProcessFetchesBeforeConverterSelection()
    {
        await using var server = new DictionaryServer();
        var dictionary = new ResourceDictionary();
        var missing = new Uri(server.BaseUri, "/dict/missing.xaml");
        var missingError = await Assert.That(() => dictionary.Source = missing).Throws<WebException>();
        using WebResponse? response = missingError!.Response;
        await Assert.That(missingError.Status).IsEqualTo(WebExceptionStatus.ProtocolError);
        var source = new Uri(server.BaseUri, ValidRoute);
        var conversionError = await Assert.That(() => dictionary.Source = source).Throws<InvalidOperationException>();
        await Assert.That(conversionError!.Message).IsEqualTo($"ResourceDictionary LoadFrom operation failed with URI '{source}'.");
        await Assert.That(dictionary.Source).IsSameReferenceAs(source);
        await Assert.That(string.Join(",", server.Requests)).IsEqualTo("/dict/missing.xaml,/dict/ok.bin");
        InitializeConverters();
        dictionary.Source = source;
        await Assert.That(dictionary[LoadedKey]).IsTypeOf<SolidColorBrush>();
        await Assert.That(string.Join(",", server.Requests)).IsEqualTo("/dict/missing.xaml,/dict/ok.bin,/dict/ok.bin");
    }

    /// <summary>Checks explicit undetermined MIME types differ from a missing Content-Type for .baml sources.</summary>
    /// <param name="path">The media type and extension combination.</param>
    /// <param name="navigationFailure">Whether WPF selects the unsupported external BAML converter.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("/dict/plain.baml", false)]
    [Arguments("/dict/octet.baml", false)]
    [Arguments("/dict/absent.baml", true)]
    [Arguments("/dict/baml.bin", true)]
    public async Task BamlMediaTypeFallbackPreservesFailureMessage(string path, bool navigationFailure)
    {
        InitializeConverters();
        await using var server = new DictionaryServer();
        var dictionary = new ResourceDictionary();
        var source = new Uri(server.BaseUri, path);
        var error = await Assert.That(() => dictionary.Source = source).Throws<InvalidOperationException>();
        string expected = navigationFailure
            ? "Navigation to BAML outside of the application is not supported."
            : $"ResourceDictionary LoadFrom operation failed with URI '{source}'.";
        await Assert.That(error!.Message).IsEqualTo(expected);
        await Assert.That(dictionary.Source).IsSameReferenceAs(source);
        await Assert.That(string.Join(",", server.Requests)).IsEqualTo(path);
    }

    /// <summary>Checks dictionary MIME selection and eager receiver mutation against WPF.</summary>
    /// <param name="path">The response variant.</param>
    /// <param name="expected">The expected outer exception type or success marker.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ValidRoute, "success")]
    [Arguments("/dict/ok.txt", "success")]
    [Arguments("/dict/upper.bin", "success")]
    [Arguments("/dict/charset.xaml", "success")]
    [Arguments("/dict/mixed.xaml", "success")]
    [Arguments("/dict/plain.xaml", "success")]
    [Arguments("/dict/plain.XAML", "success")]
    [Arguments("/dict/plain.bin", "System.InvalidOperationException")]
    [Arguments("/dict/plain.fpage", "System.InvalidOperationException")]
    [Arguments("/dict/plain-charset.xaml", "success")]
    [Arguments("/dict/octet.xaml", "success")]
    [Arguments("/dict/octet.bin", "System.InvalidOperationException")]
    [Arguments("/dict/json.xaml", "System.InvalidOperationException")]
    [Arguments("/dict/xps.bin", "success")]
    [Arguments("/dict/xps-charset.bin", "success")]
    [Arguments("/dict/baml.bin", "System.InvalidOperationException")]
    [Arguments("/dict/missing.xaml", "System.Net.WebException")]
    [Arguments("/dict/failure.xaml", "System.Net.WebException")]
    [Arguments("/dict/empty.xaml", "System.Windows.Markup.XamlParseException")]
    [Arguments("/dict/wrong-root.xaml", "System.InvalidOperationException")]
    [Arguments("/dict/malformed.xaml", "System.Windows.Markup.XamlParseException")]
    public async Task HttpMediaTypesAndFailuresPreserveWpfMutation(string path, string expected)
    {
        InitializeConverters();
        await using var server = new DictionaryServer();
        var dictionary = new ResourceDictionary { [LocalKey] = "old" };
        var retained = new ResourceDictionary { ["merged"] = "old" };
        dictionary.MergedDictionaries.Add(retained);
        var baseUri = new Uri(server.BaseUri, "/base/origin.xaml");
        ((IUriContext)dictionary).BaseUri = baseUri;
        var source = new Uri(server.BaseUri, path);
        Exception? error = Capture(() => dictionary.Source = source);
        using WebResponse? response = (error as WebException)?.Response;

        await Assert.That(error?.GetType().FullName ?? "success").IsEqualTo(expected);
        await Assert.That(dictionary.Source).IsSameReferenceAs(source);
        await Assert.That(((IUriContext)dictionary).BaseUri).IsEqualTo(baseUri);
        await Assert.That(dictionary.Contains(LocalKey)).IsFalse();
        await Assert.That(string.Join(",", server.Requests)).IsEqualTo(path);
        if (error is null)
        {
            await Assert.That(dictionary[LoadedKey]).IsTypeOf<SolidColorBrush>();
            await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(0);
        }
        else
        {
            await Assert.That(dictionary.Count).IsEqualTo(0);
            await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(1);
            await Assert.That(dictionary.MergedDictionaries[0]).IsSameReferenceAs(retained);
            if (path == "/dict/baml.bin")
            {
                await Assert.That(error.Message).IsEqualTo("Navigation to BAML outside of the application is not supported.");
            }
        }
    }

    /// <summary>Checks original request URI provenance through a redirect and nested dictionary.</summary>
    /// <param name="mode">The public load entry point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("direct")]
    [Arguments("normal")]
    [Arguments("restricted")]
    [Arguments("document")]
    [Arguments("page")]
    public async Task HttpRedirectKeepsOriginalDictionaryBase(string mode)
    {
        InitializeConverters();
        await using var server = new DictionaryServer();
        var resources = Load(mode, server, "../dict/redirect.xaml")!;
        var imported = mode == DirectMode ? resources : resources.MergedDictionaries[0];
        await Assert.That(imported.Source!.OriginalString).IsEqualTo("../dict/redirect.xaml");
        await Assert.That(((IUriContext)imported).BaseUri).IsEqualTo(new(server.BaseUri, "/roots/root.xaml"));
        await Assert.That(imported.MergedDictionaries.Count).IsEqualTo(1);
        var child = imported.MergedDictionaries[0];
        await Assert.That(child.Source!.OriginalString).IsEqualTo("child.xaml");
        await Assert.That(((IUriContext)child).BaseUri).IsEqualTo(new(server.BaseUri, "/dict/redirect.xaml"));
        await Assert.That(child[LoadedKey]).IsTypeOf<SolidColorBrush>();
        string prefix = mode is DocumentMode or "page" ? RootRequestPrefix : string.Empty;
        await Assert.That(string.Join(",", server.Requests)).IsEqualTo($"{prefix}/dict/redirect.xaml,/target/final.xaml,/dict/child.xaml");
    }

    /// <summary>Checks custom-member filtering matches the measured WPF entry-point outcomes.</summary>
    /// <param name="mode">The public load entry point.</param>
    /// <param name="expected">The measured success, exception type or null marker.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("direct", "success")]
    [Arguments("normal", "success")]
    [Arguments("restricted", "System.NullReferenceException")]
    [Arguments("document", "System.NullReferenceException")]
    [Arguments("page", "null")]
    public async Task CustomHttpDictionaryMembersMatchReaderPolicy(string mode, string expected)
    {
        InitializeConverters();
        await using var server = new DictionaryServer();
        ResourceDictionary? dictionary = null;
        Exception? error = Capture(() => dictionary = Load(mode, server, "../dict/policy.xaml"));
        await Assert.That(error?.GetType().FullName ?? (dictionary is null ? "null" : "success")).IsEqualTo(expected);
        string prefix = mode is DocumentMode or "page" ? RootRequestPrefix : string.Empty;
        await Assert.That(string.Join(",", server.Requests)).IsEqualTo($"{prefix}/dict/policy.xaml");
        if (dictionary is null)
        {
            return;
        }

        await Assert.That(dictionary["custom"]).IsTypeOf<PolicyProbe>();
        await Assert.That(dictionary[LoadedKey]).IsTypeOf<SolidColorBrush>();
    }

    /// <summary>Checks normal reader provenance is retained through two remote dictionary levels.</summary>
    /// <param name="mode">The normal public load entry point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("direct")]
    [Arguments("normal")]
    public async Task NestedNormalHttpDictionariesPermitCustomResource(string mode)
    {
        InitializeConverters();
        await using var server = new DictionaryServer();
        var dictionary = Load(mode, server, "../dict/policy-parent.xaml")!;
        await Assert.That(dictionary["custom"]).IsTypeOf<PolicyProbe>();
        await Assert.That(dictionary[LoadedKey]).IsTypeOf<SolidColorBrush>();
        await Assert.That(string.Join(",", server.Requests)).IsEqualTo("/dict/policy-parent.xaml,/dict/policy.xaml");
    }

    /// <summary>Checks HTTP fallback uses the redirect destination extension while nested paths use the original source.</summary>
    /// <param name="mode">The public load entry point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("direct")]
    [Arguments("normal")]
    [Arguments("restricted")]
    [Arguments("document")]
    [Arguments("page")]
    public async Task PlainTextRedirectUsesFinalExtensionAndOriginalNestedBase(string mode)
    {
        InitializeConverters();
        await using var server = new DictionaryServer();
        var resources = Load(mode, server, "../dict/plain-redirect.bin")!;
        var imported = mode == DirectMode ? resources : resources.MergedDictionaries[0];
        await Assert.That(imported.Source!.OriginalString).IsEqualTo("../dict/plain-redirect.bin");
        await Assert.That(imported.MergedDictionaries.Count).IsEqualTo(1);
        var child = imported.MergedDictionaries[0];
        await Assert.That(((IUriContext)child).BaseUri).IsEqualTo(new(server.BaseUri, "/dict/plain-redirect.bin"));
        await Assert.That(child[LoadedKey]).IsTypeOf<SolidColorBrush>();
        string prefix = mode is DocumentMode or "page" ? RootRequestPrefix : string.Empty;
        await Assert.That(string.Join(",", server.Requests)).IsEqualTo($"{prefix}/dict/plain-redirect.bin,/target/plain-final.xaml,/dict/child.xaml");
    }

    /// <summary>Checks the requested .xaml extension cannot enable a text response whose final URI is .bin.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PlainTextRedirectToBinaryExtensionRejectsConversion()
    {
        InitializeConverters();
        await using var server = new DictionaryServer();
        var dictionary = new ResourceDictionary();
        var source = new Uri(server.BaseUri, "/dict/plain-redirect-reject.xaml");
        await Assert.That(() => dictionary.Source = source).Throws<InvalidOperationException>();
        await Assert.That(dictionary.Source).IsSameReferenceAs(source);
        await Assert.That(dictionary.Count).IsEqualTo(0);
        await Assert.That(string.Join(",", server.Requests)).IsEqualTo("/dict/plain-redirect-reject.xaml,/target/plain-final.bin");
    }

    /// <summary>Checks HTTP protocol errors preserve a usable response and status code.</summary>
    /// <param name="path">The failing HTTP route.</param>
    /// <param name="status">The expected protocol status code.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("/dict/missing.xaml", HttpStatusCode.NotFound)]
    [Arguments("/dict/failure.xaml", HttpStatusCode.InternalServerError)]
    public async Task HttpProtocolFailurePreservesWebResponse(string path, HttpStatusCode status)
    {
        InitializeConverters();
        await using var server = new DictionaryServer();
        var source = new Uri(server.BaseUri, path);
        var dictionary = new ResourceDictionary();
        var error = await Assert.That(() => dictionary.Source = source).Throws<WebException>();
        using WebResponse? response = error!.Response;
        await Assert.That(error.Status).IsEqualTo(WebExceptionStatus.ProtocolError);
        await Assert.That(response).IsNotNull();
        await Assert.That(response!.ResponseUri).IsEqualTo(source);
        var httpResponse = await Assert.That(response).IsTypeOf<HttpWebResponse>();
        await Assert.That(httpResponse!.StatusCode).IsEqualTo(status);
        await Assert.That(httpResponse.ContentType).IsEqualTo("application/xaml+xml");
        await Assert.That(string.Join(",", server.Requests)).IsEqualTo(path);
    }

    /// <summary>Checks a package-origin dictionary rejects external HTTP before sending any request.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task XpsPackageBoundaryRejectsHttpBeforeNetworkAndAllowsLaterLoad()
    {
        InitializeConverters();
        await using var server = new DictionaryServer();
        await using var storage = new MemoryStream();
        using var package = Package.Open(storage, FileMode.Create, FileAccess.ReadWrite);
        var packageUri = new Uri($"file:///http-dictionary-boundary-{Guid.NewGuid():N}.xps");
        var partUri = PackUriHelper.CreatePartUri(new("/Pages/root.fpage", UriKind.Relative));
        var part = package.CreatePart(partUri, "application/vnd.ms-package.xps-fixedpage+xml", Packaging::System.IO.Packaging.CompressionOption.NotCompressed);
        await using (var writer = new StreamWriter(part.GetStream(FileMode.Create, FileAccess.Write)))
        {
            await writer.WriteAsync("<FixedPage xmlns='http://schemas.microsoft.com/xps/2005/06' Width='100' Height='200' xml:lang='en-US'>" +
                "<FixedPage.Resources><ResourceDictionary/></FixedPage.Resources></FixedPage>");
        }

        PackageStore.AddPackage(packageUri, package);
        try
        {
            var page = new PageContent { Source = PackUriHelper.Create(packageUri, partUri) }.GetPageRoot(false);
            var dictionary = page.Resources;
            dictionary[LocalKey] = "old";
            var retained = new ResourceDictionary { ["merged"] = "old" };
            dictionary.MergedDictionaries.Add(retained);
            var external = new Uri(server.BaseUri, ValidRoute);
            await Assert.That(() => dictionary.Source = external).Throws<FileFormatException>();
            await Assert.That(dictionary.Source).IsSameReferenceAs(external);
            await Assert.That(dictionary.Contains(LocalKey)).IsFalse();
            await Assert.That(dictionary.MergedDictionaries[0]).IsSameReferenceAs(retained);
            await Assert.That(server.Requests.Count).IsEqualTo(0);

            var independent = new ResourceDictionary { Source = external };
            await Assert.That(independent[LoadedKey]).IsTypeOf<SolidColorBrush>();
            await Assert.That(string.Join(",", server.Requests)).IsEqualTo(ValidRoute);
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>Checks a failed HTTP parse releases its source-chain scope for a subsequent load.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MalformedHttpThenValidHttpCleansUpFailedLoad()
    {
        InitializeConverters();
        await using var server = new DictionaryServer();
        var dictionary = new ResourceDictionary();
        var malformed = new Uri(server.BaseUri, "/dict/malformed.xaml");
        await Assert.That(() => dictionary.Source = malformed).Throws<XamlParseException>();
        await Assert.That(() => dictionary.Source = malformed).Throws<XamlParseException>();
        dictionary.Source = new(server.BaseUri, ValidRoute);
        await Assert.That(dictionary[LoadedKey]).IsTypeOf<SolidColorBrush>();
        await Assert.That(string.Join(",", server.Requests)).IsEqualTo("/dict/malformed.xaml,/dict/malformed.xaml,/dict/ok.bin");
    }

    /// <summary>Initializes the same dictionary converter registry used by WPF's application type.</summary>
    private static void InitializeConverters() => RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);

    /// <summary>Loads equivalent resource markup through each supported public reader path.</summary>
    /// <param name="mode">The public load entry point.</param>
    /// <param name="server">The loopback fixture.</param>
    /// <param name="source">The relative dictionary source.</param>
    /// <returns>The root resources.</returns>
    private static ResourceDictionary? Load(string mode, DictionaryServer server, string source)
    {
        Uri rootUri = new(server.BaseUri, "/roots/root.xaml");
        server.RootMode = mode;
        server.RootSource = source;
        if (mode == DocumentMode)
        {
            return new DocumentReference { Source = rootUri }.GetDocument(false)!.Resources;
        }

        if (mode == "page")
        {
            return new PageContent { Source = rootUri }.GetPageRoot(false)?.Resources;
        }

        if (mode == DirectMode)
        {
            var dictionary = new ResourceDictionary();
            ((IUriContext)dictionary).BaseUri = rootUri;
            dictionary.Source = new(source, UriKind.Relative);
            return dictionary;
        }

        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(server.RootMarkup));
        if (mode == "restricted")
        {
            var method = typeof(ResourceDictionary).GetMethod("LoadXamlSource", BindingFlags.Static | BindingFlags.NonPublic)!;
            try
            {
                return (ResourceDictionary)method.Invoke(null, [stream, rootUri, true])!;
            }
            catch (TargetInvocationException exception) when (exception.InnerException is not null)
            {
                ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
                throw;
            }
        }

        return (ResourceDictionary)XamlReader.Load(stream, new ParserContext { BaseUri = rootUri });
    }

    /// <summary>Captures the exact exception without changing the production loading path.</summary>
    /// <param name="action">The operation under test.</param>
    /// <returns>The exception, or null on success.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}

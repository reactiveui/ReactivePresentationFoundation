// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using RPF.Presentation.Tests;
using TUnit.Core.Executors;

[assembly: TestExecutor<DispatcherTestExecutor>]

namespace HttpResourceDictionarySourceOracle;

/// <summary>Checks HTTP dictionaries against genuine WPF with application converters initialized.</summary>
public sealed class DictionarySourceTests
{
    /// <summary>The key of the imported standard brush.</summary>
    private const string LoadedKey = "loaded";

    /// <summary>The document reference entry point.</summary>
    private const string DocumentMode = "document";

    /// <summary>The request prefix for document and page entry points.</summary>
    private const string RootRequestPrefix = "/roots/root.xaml,";

    /// <summary>The marker for successfully loaded dictionaries.</summary>
    private const string Success = "success";

    /// <summary>The HTTP path for document and page roots.</summary>
    private const string RootPath = "/roots/root.xaml";

    /// <summary>Checks MIME dispatch and eager receiver mutation independently of file extensions.</summary>
    /// <param name="path">The route identifying the MIME variant.</param>
    /// <param name="expected">The expected outer exception type or success marker.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("/dict/ok.bin", "success")]
    [Arguments("/dict/ok.txt", "success")]
    [Arguments("/dict/upper.bin", "success")]
    [Arguments("/dict/charset.xaml", "success")]
    [Arguments("/dict/mixed.xaml", "success")]
    [Arguments("/dict/plain.xaml", "success")]
    [Arguments("/dict/plain.XAML", "success")]
    [Arguments("/dict/plain.baml", "System.InvalidOperationException")]
    [Arguments("/dict/plain.bin", "System.InvalidOperationException")]
    [Arguments("/dict/plain.fpage", "System.InvalidOperationException")]
    [Arguments("/dict/plain-charset.xaml", "success")]
    [Arguments("/dict/octet.xaml", "success")]
    [Arguments("/dict/octet.bin", "System.InvalidOperationException")]
    [Arguments("/dict/octet.baml", "System.InvalidOperationException")]
    [Arguments("/dict/no-type.xaml", "success")]
    [Arguments("/dict/no-type.baml", "System.InvalidOperationException")]
    [Arguments("/dict/empty-type.xaml", "success")]
    [Arguments("/dict/empty-type.baml", "System.InvalidOperationException")]
    [Arguments("/dict/json.xaml", "System.InvalidOperationException")]
    [Arguments("/dict/xps.bin", "success")]
    [Arguments("/dict/xps-charset.bin", "success")]
    [Arguments("/dict/baml.bin", "System.InvalidOperationException")]
    [Arguments("/dict/missing.xaml", "System.Net.WebException")]
    [Arguments("/dict/failure.xaml", "System.Net.WebException")]
    [Arguments("/dict/empty.xaml", "System.Windows.Markup.XamlParseException")]
    [Arguments("/dict/wrong-root.xaml", "System.InvalidOperationException")]
    [Arguments("/dict/malformed.xaml", "System.Windows.Markup.XamlParseException")]
    public Task MimeAndFailureMutation(string path, string expected) => AssertSourceMutation(path, expected);

    /// <summary>Checks relative nested dictionary resolution through HTTP redirects.</summary>
    /// <param name="mode">The WPF entry point.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("direct")]
    [Arguments("normal")]
    [Arguments("restricted")]
    [Arguments("document")]
    [Arguments("page")]
    public async Task RedirectKeepsOriginalDictionaryBase(string mode)
    {
        RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
        await using var server = new DictionaryServer();
        var resources = Load(mode, server, "../dict/redirect.xaml")!;
        var imported = mode == "direct" ? resources : resources.MergedDictionaries[0];
        await Assert.That(imported.Source!.OriginalString).IsEqualTo("../dict/redirect.xaml");
        await Assert.That(((IUriContext)imported).BaseUri).IsEqualTo(new(server.BaseUri, RootPath));
        await Assert.That(imported.MergedDictionaries.Count).IsEqualTo(1);
        var child = imported.MergedDictionaries[0];
        await Assert.That(child.Source!.OriginalString).IsEqualTo("child.xaml");
        await Assert.That(((IUriContext)child).BaseUri).IsEqualTo(new(server.BaseUri, "/dict/redirect.xaml"));
        await Assert.That(child[LoadedKey]).IsTypeOf<SolidColorBrush>();
        string prefix = mode is DocumentMode or "page" ? RootRequestPrefix : string.Empty;
        await Assert.That(string.Join(",", server.Requests)).IsEqualTo($"{prefix}/dict/redirect.xaml,/target/final.xaml,/dict/child.xaml");
    }

    /// <summary>Checks whether the entry point propagates restrictive policy into remote dictionaries.</summary>
    /// <param name="mode">The WPF entry point.</param>
    /// <param name="expected">The observed object loading or error outcome.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("direct", "success")]
    [Arguments("normal", "success")]
    [Arguments("restricted", "System.NullReferenceException")]
    [Arguments("document", "System.NullReferenceException")]
    [Arguments("page", "null")]
    public async Task NestedReaderPolicy(string mode, string expected)
    {
        RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
        await using var server = new DictionaryServer();
        ResourceDictionary? dictionary = null;
        Exception? error = null;
        try
        {
            dictionary = Load(mode, server, "../dict/policy.xaml");
        }
        catch (Exception exception)
        {
            error = exception;
        }

        await Assert.That(error?.GetType().FullName ?? (dictionary is null ? "null" : Success)).IsEqualTo(expected);
        string prefix = mode is DocumentMode or "page" ? RootRequestPrefix : string.Empty;
        await Assert.That(string.Join(",", server.Requests)).IsEqualTo($"{prefix}/dict/policy.xaml");
        if (dictionary is null)
        {
            return;
        }

        await Assert.That(dictionary["custom"]).IsTypeOf<PolicyProbe>();
        await Assert.That(dictionary[LoadedKey]).IsTypeOf<SolidColorBrush>();
    }

    /// <summary>Checks reader policy propagates through two remote dictionary levels.</summary>
    /// <param name="mode">The WPF entry point.</param>
    /// <param name="expected">The observed outer exception, null or success outcome.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("direct", "success")]
    [Arguments("normal", "success")]
    [Arguments("restricted", "System.NullReferenceException")]
    [Arguments("document", "System.NullReferenceException")]
    [Arguments("page", "null")]
    public async Task TwoLevelNestedReaderPolicy(string mode, string expected)
    {
        RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
        await using var server = new DictionaryServer();
        ResourceDictionary? dictionary = null;
        Exception? error = null;
        try
        {
            dictionary = Load(mode, server, "../dict/policy-parent.xaml");
        }
        catch (Exception exception)
        {
            error = exception;
        }

        await Assert.That(error?.GetType().FullName ?? (dictionary is null ? "null" : Success)).IsEqualTo(expected);
        await Assert.That(error?.InnerException).IsNull();
        string prefix = mode is DocumentMode or "page" ? RootRequestPrefix : string.Empty;
        await Assert.That(string.Join(",", server.Requests)).IsEqualTo($"{prefix}/dict/policy-parent.xaml,/dict/policy.xaml");
        if (dictionary is null)
        {
            return;
        }

        await Assert.That(dictionary["custom"]).IsTypeOf<PolicyProbe>();
        await Assert.That(dictionary[LoadedKey]).IsTypeOf<SolidColorBrush>();
    }

    /// <summary>Checks the PageContent result itself rather than projecting its Resources property.</summary>
    /// <param name="source">The one-level or two-level policy source.</param>
    /// <param name="requests">The expected dictionary request sequence.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("../dict/policy.xaml", "/dict/policy.xaml")]
    [Arguments("../dict/policy-parent.xaml", "/dict/policy-parent.xaml,/dict/policy.xaml")]
    public async Task PagePolicyReturnsNullRoot(string source, string requests)
    {
        RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
        await using var server = new DictionaryServer { RootMode = "page", RootSource = source };
        Uri rootUri = new(server.BaseUri, RootPath);
        await Assert.That(server.RootMarkup.StartsWith("<FixedPage ", StringComparison.Ordinal)).IsTrue();
        var pageContent = new PageContent { Source = rootUri };
        var page = pageContent.GetPageRoot(false);
        await Assert.That(page).IsNull();
        await Assert.That(string.Join(",", server.Requests)).IsEqualTo($"{RootRequestPrefix}{requests}");
    }

    /// <summary>Loads one source and verifies eager mutation of its receiver.</summary>
    /// <param name="path">The test route.</param>
    /// <param name="expected">The outer error type or success marker.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertSourceMutation(string path, string expected)
    {
        RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
        await using var server = new DictionaryServer();
        var dictionary = new ResourceDictionary { ["local"] = "old" };
        var retained = new ResourceDictionary { ["merged"] = "old" };
        dictionary.MergedDictionaries.Add(retained);
        var baseUri = new Uri(server.BaseUri, "/base/origin.xaml");
        ((IUriContext)dictionary).BaseUri = baseUri;
        var source = new Uri(server.BaseUri, path);
        Exception? error = null;
        try
        {
            dictionary.Source = source;
        }
        catch (Exception exception)
        {
            error = exception;
        }

        await Assert.That(error?.GetType().FullName ?? Success).IsEqualTo(expected);
        await Assert.That(dictionary.Source).IsEqualTo(source);
        await Assert.That(((IUriContext)dictionary).BaseUri).IsEqualTo(baseUri);
        await Assert.That(dictionary.Contains("local")).IsFalse();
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
        }

        await AssertFailureDetails(path, source, error);
    }

    /// <summary>Checks converter and protocol failure details.</summary>
    /// <param name="path">The test route.</param>
    /// <param name="source">The resolved source URI.</param>
    /// <param name="error">The observed error.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertFailureDetails(string path, Uri source, Exception? error)
    {
        if (error?.GetType() == typeof(InvalidOperationException))
        {
            string expected = path is "/dict/baml.bin" or "/dict/no-type.baml" or "/dict/empty-type.baml"
                ? "Navigation to BAML outside of the application is not supported."
                : $"ResourceDictionary LoadFrom operation failed with URI '{source}'.";
            await Assert.That(error.Message).IsEqualTo(expected);
        }

        if (error is not System.Net.WebException web)
        {
            return;
        }

        await Assert.That(web.Status).IsEqualTo(System.Net.WebExceptionStatus.ProtocolError);
        await Assert.That(((System.Net.HttpWebResponse)web.Response!).StatusCode).IsEqualTo(
            path == "/dict/missing.xaml" ? System.Net.HttpStatusCode.NotFound : System.Net.HttpStatusCode.InternalServerError);
    }

    /// <summary>Loads equivalent resource source markup through the selected public entry point.</summary>
    /// <param name="mode">The WPF entry point.</param>
    /// <param name="server">The loopback server.</param>
    /// <param name="source">The relative source.</param>
    /// <returns>The root resources.</returns>
    private static ResourceDictionary? Load(string mode, DictionaryServer server, string source)
    {
        Uri rootUri = new(server.BaseUri, RootPath);
        server.RootMode = mode;
        server.RootSource = source;
        if (mode == DocumentMode)
        {
            return new DocumentReference { Source = rootUri }.GetDocument(false).Resources;
        }

        if (mode == "page")
        {
            return new PageContent { Source = rootUri }.GetPageRoot(false)?.Resources;
        }

        if (mode == "direct")
        {
            var dictionary = new ResourceDictionary();
            ((IUriContext)dictionary).BaseUri = rootUri;
            dictionary.Source = new(source, UriKind.Relative);
            return dictionary;
        }

        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(server.RootMarkup));
        return (ResourceDictionary)XamlReader.Load(stream, new ParserContext { BaseUri = rootUri }, mode == "restricted");
    }
}

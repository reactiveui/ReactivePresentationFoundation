// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Markup;

namespace HttpResourceDictionaryRpf;

/// <summary>Checks the cached PageContent null-reference guard in separately selected fresh processes.</summary>
public sealed class PageContentTests
{
    /// <summary>The WPF compatibility switch whose first read is cached for the process.</summary>
    private const string OptOutSwitch = "Switch.System.Windows.Markup.OptOutOfNavigationTypeRestrictiveXamlBlock";

    /// <summary>The root page route.</summary>
    private const string RootPath = "/roots/root.xaml";

    /// <summary>The route that returns an HTTP protocol error.</summary>
    private const string MissingPath = "/dict/missing.xaml";

    /// <summary>Checks the default guard catches direct null-reference failures and preserves other error identities.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Explicit]
    public Task DefaultPagePolicyProcess() => VerifyPolicyAsync(false);

    /// <summary>Checks the opt-out switch exposes direct null-reference failures while preserving wrapped and unrelated errors.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Explicit]
    public Task OptOutPagePolicyProcess()
    {
        AppContext.SetSwitch(OptOutSwitch, true);
        return VerifyPolicyAsync(true);
    }

    /// <summary>Checks direct, wrapped, parser and protocol errors without changing the cached switch after reading begins.</summary>
    /// <param name="optOut">Whether the fresh process has enabled the opt-out switch.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    private static async Task VerifyPolicyAsync(bool optOut)
    {
        RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
        await using var server = new DictionaryServer { RootMode = "page" };
        foreach (string source in new[] { "../dict/policy.xaml", "../dict/policy-parent.xaml" })
        {
            server.RootSource = source;
            var content = new PageContent { Source = new(server.BaseUri, RootPath) };
            if (optOut)
            {
                var error = await Assert.That(() => content.GetPageRoot(false)).Throws<NullReferenceException>();
                await Assert.That(error!.InnerException).IsNull();
            }
            else
            {
                await Assert.That(content.GetPageRoot(false)).IsNull();
            }
        }

        server.RootSource = "../dict/crash.xaml";
        var externalSetter = new PageContent { Source = new(server.BaseUri, RootPath) };
        var wrapped = await Assert.That(() => externalSetter.GetPageRoot(false)).Throws<TargetInvocationException>();
        var inner = await Assert.That(wrapped!.InnerException).IsTypeOf<NullReferenceException>();
        await Assert.That(inner!.InnerException).IsNull();

        server.RootSource = "../dict/malformed.xaml";
        var nestedMalformed = new PageContent { Source = new(server.BaseUri, RootPath) };
        await Assert.That(() => nestedMalformed.GetPageRoot(false)).Throws<XamlParseException>();
        var rootMalformed = new PageContent { Source = new(server.BaseUri, "/dict/malformed.xaml") };
        await Assert.That(() => rootMalformed.GetPageRoot(false)).Throws<XamlParseException>();

        server.RootSource = "../dict/missing.xaml";
        var nestedMissing = new PageContent { Source = new(server.BaseUri, RootPath) };
        var nestedError = await Assert.That(() => nestedMissing.GetPageRoot(false)).Throws<XamlParseException>();
        var nestedProtocolError = await Assert.That(nestedError!.InnerException).IsTypeOf<WebException>();
        await VerifyProtocolErrorAsync(nestedProtocolError!, new(server.BaseUri, MissingPath));
        var rootMissing = new PageContent { Source = new(server.BaseUri, MissingPath) };
        var rootError = await Assert.That(() => rootMissing.GetPageRoot(false)).Throws<WebException>();
        await VerifyProtocolErrorAsync(rootError!, new(server.BaseUri, MissingPath));

        await Assert.That(string.Join(",", server.Requests)).IsEqualTo(
            "/roots/root.xaml,/dict/policy.xaml,/roots/root.xaml,/dict/policy-parent.xaml,/dict/policy.xaml," +
            "/roots/root.xaml,/dict/crash.xaml,/roots/root.xaml,/dict/malformed.xaml,/dict/malformed.xaml," +
            "/roots/root.xaml,/dict/missing.xaml,/dict/missing.xaml");
    }

    /// <summary>Checks a protocol error remains observable and its response is disposed by the test.</summary>
    /// <param name="error">The original HTTP protocol error, directly thrown or retained inside the XAML wrapper.</param>
    /// <param name="responseUri">The HTTP request URI associated with the failure.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    private static async Task VerifyProtocolErrorAsync(WebException error, Uri responseUri)
    {
        using WebResponse? response = error.Response;
        await Assert.That(error.Status).IsEqualTo(WebExceptionStatus.ProtocolError);
        var http = await Assert.That(response).IsTypeOf<HttpWebResponse>();
        await Assert.That(http!.ResponseUri).IsEqualTo(responseUri);
        await Assert.That(http.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
    }
}

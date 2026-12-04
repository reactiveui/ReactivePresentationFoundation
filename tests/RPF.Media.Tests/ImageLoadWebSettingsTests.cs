// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using MS.Internal;
using RPF.Presentation;

namespace RPF.Media.Tests;

/// <summary>Checks that web requests take the user agent, cookies and security zones from the registered Internet settings provider.</summary>
[NotInParallel]
public sealed class ImageLoadWebSettingsTests
{
    /// <summary>The name of the cookie header.</summary>
    private const string CookieHeader = "Cookie";

    /// <summary>The URLZONE value of the intranet zone.</summary>
    private const int ZoneIntranet = 1;

    /// <summary>The URLZONE value of the Internet zone.</summary>
    private const int ZoneInternet = 3;

    /// <summary>The URLZONE value of the restricted sites zone.</summary>
    private const int ZoneRestricted = 4;

    /// <summary>The zone value of an address that could not be mapped.</summary>
    private const int ZoneUnavailable = -1;

    /// <summary>The address used for the request tests.</summary>
    private static readonly Uri Address = new("http://settings.invalid/page");

    /// <summary>The default user agent comes from the provider.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UserAgentComesFromTheProvider()
    {
        using var scope = new Scope(new FakeProvider { UserAgent = "Provider/1.0" });
        using var request = new HttpRequestMessage(HttpMethod.Get, Address);
        WebSettings.Prepare(request);

        await Assert.That(request.Headers.UserAgent.ToString()).IsEqualTo("Provider/1.0");
    }

    /// <summary>Without a provider the fallback user agent is sent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UserAgentFallsBack()
    {
        using var scope = new Scope(null);
        await Assert.That(WebSettings.DefaultUserAgent).IsEqualTo(WebSettings.FallbackUserAgent);
    }

    /// <summary>The cookies of the provider are sent, and a request that has its own cookie header keeps it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CookiesComeFromTheProvider()
    {
        using var scope = new Scope(new FakeProvider { Cookie = "a=1; b=2" });
        using var request = new HttpRequestMessage(HttpMethod.Get, Address);
        WebSettings.Prepare(request);
        using var own = new HttpRequestMessage(HttpMethod.Get, Address);
        _ = own.Headers.TryAddWithoutValidation(CookieHeader, "own=1");
        WebSettings.Prepare(own);

        await Assert.That(string.Join(";", request.Headers.GetValues(CookieHeader))).IsEqualTo("a=1; b=2");
        await Assert.That(string.Join(";", own.Headers.GetValues(CookieHeader))).IsEqualTo("own=1");
    }

    /// <summary>The cookies and the P3P header of a response go to the provider.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResponseCookiesAreStoredInTheProvider()
    {
        var provider = new FakeProvider();
        using var scope = new Scope(provider);
        using var response = new HttpResponseMessage();
        _ = response.Headers.TryAddWithoutValidation("Set-Cookie", "k=v; path=/");
        _ = response.Headers.TryAddWithoutValidation("P3P", "CP=\"NOI\"");
        WebSettings.StoreCookies(Address, response);

        await Assert.That(provider.Stored).IsEqualTo("k=v; path=/|CP=\"NOI\"");
    }

    /// <summary>Without a provider the managed cookie container keeps the cookies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ManagedCookiesWorkWithoutAProvider()
    {
        using var scope = new Scope(null);
        var uri = new Uri("http://managed.invalid/");
        _ = WebSettings.SetCookie(uri, "m=1; path=/", null);

        await Assert.That(WebSettings.GetCookie(uri)).IsEqualTo("m=1");
    }

    /// <summary>The default credentials are only sent on Windows to addresses of the local machine, intranet and trusted zones.</summary>
    /// <param name="zone">The zone the provider reports.</param>
    /// <param name="expected">Whether the credentials are sent.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(ZoneIntranet, true)]
    [Arguments(ZoneInternet, false)]
    [Arguments(ZoneRestricted, false)]
    [Arguments(ZoneUnavailable, false)]
    public async Task CredentialsFollowTheZone(int zone, bool expected)
    {
        using var scope = new Scope(new FakeProvider { Zone = zone });
        await Assert.That(DefaultCredentialsZonePolicy.ShouldSend(Address, true)).IsEqualTo(expected);
    }

    /// <summary>Other platforms never send the default credentials, and a literal loopback address is always local on Windows.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CredentialsNeedWindowsOrALocalAddress()
    {
        using var scope = new Scope(new FakeProvider { Zone = ZoneInternet });
        await Assert.That(DefaultCredentialsZonePolicy.ShouldSend(new("http://127.0.0.1/"), false)).IsFalse();
        await Assert.That(DefaultCredentialsZonePolicy.ShouldSend(new("http://127.0.0.1/"), true)).IsTrue();
        await Assert.That(DefaultCredentialsZonePolicy.ShouldSend(null, true)).IsFalse();
    }

    /// <summary>Installs a provider for the life of a test and restores the previous one.</summary>
    private sealed class Scope : IDisposable
    {
        /// <summary>The provider that was registered before.</summary>
        private readonly IInternetSettingsProvider? _previous = InternetSettings.Provider;

        /// <summary>Initializes a new instance of the <see cref="Scope"/> class.</summary>
        /// <param name="provider">The provider to register, or null for none.</param>
        internal Scope(IInternetSettingsProvider? provider) => InternetSettings.Provider = provider;

        /// <inheritdoc/>
        public void Dispose() => InternetSettings.Provider = _previous;
    }

    /// <summary>A provider with fixed answers.</summary>
    private sealed class FakeProvider : IInternetSettingsProvider
    {
        /// <inheritdoc/>
        public string? UserAgent { get; init; }

        /// <summary>Gets the cookie header the provider returns.</summary>
        internal string? Cookie { get; init; }

        /// <summary>Gets the zone the provider returns.</summary>
        internal int Zone { get; init; } = ZoneUnavailable;

        /// <summary>Gets the cookie and P3P header that were stored, joined with a bar.</summary>
        internal string? Stored { get; private set; }

        /// <inheritdoc/>
        public string? GetCookie(Uri uri) => Cookie;

        /// <inheritdoc/>
        public bool SetCookie(Uri uri, string cookieData, string? p3pHeader)
        {
            Stored = $"{cookieData}|{p3pHeader}";
            return true;
        }

        /// <inheritdoc/>
        public int MapUrlToZone(Uri uri) => Zone;
    }
}

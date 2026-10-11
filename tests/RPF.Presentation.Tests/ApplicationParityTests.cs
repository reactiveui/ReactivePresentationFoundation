// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Covers the cookie, resource stream and property bag members of <see cref="Application"/>.</summary>
public class ApplicationParityTests
{
    /// <summary>The cookie host used by the tests.</summary>
    private const string CookieHost = "https://example.test/";

    /// <summary>Round-trips a cookie through the static store.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CookiesRoundTrip()
    {
        Uri uri = new(CookieHost);
        await Assert.That(Application.GetCookie(uri)).IsNull();
        Application.SetCookie(uri, "token=abc");
        await Assert.That(Application.GetCookie(uri)).IsEqualTo("token=abc");
    }

    /// <summary>Returns null for missing content and rejects null locators.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingContentReturnsNull()
    {
        await Assert.That(Application.GetContentStream(new("missing-file.bin", UriKind.Relative))).IsNull();
        await Assert.That(static () => Application.GetContentStream(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => Application.GetResourceStream(null!)).Throws<ArgumentNullException>();
    }
}

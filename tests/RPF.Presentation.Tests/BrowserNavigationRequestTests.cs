// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks that absent and empty POST payloads preserve different request semantics.</summary>
public sealed class BrowserNavigationRequestTests
{
    /// <summary>Ordinary navigation has no POST payload.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AbsentPostDataRemainsAbsent()
    {
        var request = new BrowserNavigationRequest(new Uri("https://example.test/"), null, null, null);
        await Assert.That(request.PostData.HasValue).IsFalse();
    }

    /// <summary>An explicitly empty POST is still a POST payload.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyPostDataRemainsPresent()
    {
        var request = new BrowserNavigationRequest(new Uri("https://example.test/"), null, [], null);
        await Assert.That(request.PostData.HasValue).IsTrue();
        await Assert.That(request.PostData?.Length).IsEqualTo(0);
    }
}

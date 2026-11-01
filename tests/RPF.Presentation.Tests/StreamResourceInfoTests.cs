// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Resources;

namespace RPF.Presentation.Tests;

/// <summary>Verifies stream resource descriptions and their default state.</summary>
public sealed class StreamResourceInfoTests
{
    /// <summary>The content type used by the constructor check.</summary>
    private const string ContentType = "image/png";

    /// <summary>The default constructor leaves both the stream and content type unset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultConstructorLeavesStreamAndContentTypeUnset()
    {
        var info = new StreamResourceInfo();
        await Assert.That(info.Stream).IsNull();
        await Assert.That(info.ContentType).IsNull();
    }

    /// <summary>The constructor stores the stream and content type it receives.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorStoresStreamAndContentType()
    {
        await using var stream = new MemoryStream();
        var info = new StreamResourceInfo(stream, ContentType);
        await Assert.That(info.Stream).IsSameReferenceAs(stream);
        await Assert.That(info.ContentType).IsEqualTo(ContentType);
    }
}

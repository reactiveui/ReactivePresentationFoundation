// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies predefined system cursors and cursor loading from data.</summary>
public sealed class CursorTests
{
    /// <summary>The label that a stream-loaded cursor reports.</summary>
    private const string StreamLabel = "Stream";

    /// <summary>The smallest cursor directory: a reserved zero, the cursor type, one entry and a directory entry.</summary>
    private static readonly byte[] MinimalCursor =
    [
        0, 0, 2, 0, 1, 0,
        1, 1, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0,
    ];

    /// <summary>A minimal animated cursor container with the RIFF and ACON identifiers.</summary>
    private static readonly byte[] MinimalAnimatedCursor = "RIFF\0\0\0\0ACON"u8.ToArray();

    /// <summary>Predefined cursors are named after their system cursor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SystemCursorsAreNamedAndStable()
    {
        await Assert.That(Cursors.Arrow.ToString()).IsEqualTo("Arrow");
        await Assert.That(Cursors.Wait.ToString()).IsEqualTo("Wait");
        await Assert.That(Cursors.Arrow).IsSameReferenceAs(Cursors.Arrow);
        await Assert.That(Cursors.None).IsNotSameReferenceAs(Cursors.Arrow);
    }

    /// <summary>A stream that holds a cursor directory loads and reports its stream label.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CursorDirectoryStreamLoads()
    {
        await using var stream = new MemoryStream(MinimalCursor);
        using var cursor = new Cursor(stream, true);
        await Assert.That(cursor.ToString()).IsEqualTo(StreamLabel);
    }

    /// <summary>An animated cursor container is accepted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnimatedCursorStreamLoads()
    {
        await using var stream = new MemoryStream(MinimalAnimatedCursor);
        using var cursor = new Cursor(stream);
        await Assert.That(cursor.ToString()).IsEqualTo(StreamLabel);
    }

    /// <summary>Data that is not a cursor is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonCursorDataIsRejected()
    {
        await using var stream = new MemoryStream("not a cursor"u8.ToArray());
        await Assert.That(() => new Cursor(stream)).Throws<ArgumentException>();
    }

    /// <summary>A null stream is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullStreamIsRejected()
    {
        await Assert.That(static () => new Cursor((Stream)null!)).Throws<ArgumentNullException>();
    }
}

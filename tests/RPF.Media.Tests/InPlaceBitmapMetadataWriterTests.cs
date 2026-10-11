// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks the internal in-place writer commit adapter.</summary>
public sealed class InPlaceBitmapMetadataWriterTests
{
    /// <summary>The writer returns the host's commit result and cannot be cloned.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CommitIsDelegatedAndCloningIsRejected()
    {
        const int ExpectedCalls = 2;
        int calls = 0;
        var writer = new InPlaceBitmapMetadataWriter("gif", () =>
        {
            calls++;
            return calls == 1;
        });
        bool first = writer.TrySave();
        bool second = writer.TrySave();
        await Assert.That(first).IsTrue();
        await Assert.That(second).IsFalse();
        await Assert.That(calls).IsEqualTo(ExpectedCalls);
        await Assert.That(writer.Clone).ThrowsExactly<InvalidOperationException>();
    }
}

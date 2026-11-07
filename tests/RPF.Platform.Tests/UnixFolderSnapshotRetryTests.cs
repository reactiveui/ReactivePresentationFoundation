// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Checks interruption handling during directory identity reads.</summary>
public sealed class UnixFolderSnapshotRetryTests
{
    /// <summary>Interrupted reads are retried and a successful result clears the error.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InterruptedIdentityReadRetriesUntilSuccess()
    {
        const int interrupted = 4;
        const int expectedCalls = 3;
        var calls = 0;
        var result = UnixFolderSnapshotIdentity.RetryInterrupted(
            () =>
            {
                calls++;
                Marshal.SetLastPInvokeError(interrupted);
                return calls < expectedCalls ? -1 : 0;
            },
            null,
            out var error);

        await Assert.That(result).IsEqualTo(0);
        await Assert.That(error).IsEqualTo(0);
        await Assert.That(calls).IsEqualTo(expectedCalls);
    }

    /// <summary>A non-interruption failure is returned without a retry.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedIdentityReadRetainsItsNativeError()
    {
        const int accessDenied = 13;
        var calls = 0;
        var result = UnixFolderSnapshotIdentity.RetryInterrupted(
            () =>
            {
                calls++;
                Marshal.SetLastPInvokeError(accessDenied);
                return -1;
            },
            null,
            out var error);

        await Assert.That(result).IsEqualTo(-1);
        await Assert.That(error).IsEqualTo(accessDenied);
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>Cancellation between interrupted attempts prevents another native read.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancellationStopsInterruptedIdentityRead()
    {
        const int interrupted = 4;
        var calls = 0;
        await Assert.That(() => UnixFolderSnapshotIdentity.RetryInterrupted(
            () =>
            {
                calls++;
                Marshal.SetLastPInvokeError(interrupted);
                return -1;
            },
            static () => true,
            out _)).Throws<OperationCanceledException>();
        await Assert.That(calls).IsEqualTo(1);
    }
}

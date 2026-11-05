// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Checks nested user-close protection independently of native windows.</summary>
public sealed class FolderDialogCloseGuardTests
{
    /// <summary>Nested leases suppress user-close requests until the final release.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NestedLeasesAreIndependentAndIdempotent()
    {
        var guard = new FolderDialogCloseGuard();
        var other = new FolderDialogCloseGuard();
        await Assert.That(guard.AllowsUserClose).IsTrue();
        using var first = guard.Enter();
        using var second = guard.Enter();
        await Assert.That(guard.AllowsUserClose).IsFalse();
        await Assert.That(other.AllowsUserClose).IsTrue();
        first.Dispose();
        first.Dispose();
        await Assert.That(guard.AllowsUserClose).IsFalse();
        second.Dispose();
        await Assert.That(guard.AllowsUserClose).IsTrue();
        using var later = guard.Enter();
        await Assert.That(guard.AllowsUserClose).IsFalse();
    }
}

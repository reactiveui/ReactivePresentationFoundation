// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform;

namespace RPF.FolderLinkAot.Tests;

/// <summary>Checks cooperative cancellation of an active folder root lookup.</summary>
public sealed class FolderRootCancellationTests
{
    /// <summary>The deadline for worker coordination.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Disposal signals an in-flight resolver and suppresses its late result.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposalCancelsActiveRootResolution()
    {
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var completed = new ManualResetEventSlim();
        var observedCancellation = false;
        string? Resolve(string path, Func<bool> cancelled)
        {
            started.Set();
            _ = release.Wait(Timeout);
            observedCancellation = cancelled();
            completed.Set();
            return path;
        }

        using var probe = new FolderDialogRootProbe(Path.GetTempPath(), Resolve);
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            probe.Dispose();
            release.Set();
            await Assert.That(completed.Wait(Timeout)).IsTrue();
            await Assert.That(observedCancellation).IsTrue();
            await Assert.That(probe.TryTake(out _)).IsFalse();
        }
        finally
        {
            release.Set();
            _ = completed.Wait(Timeout);
        }
    }
}

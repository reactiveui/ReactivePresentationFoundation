// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform;

namespace FolderLinkAot;

/// <summary>Exercises the Cocoa modal shutdown policy under Native AOT.</summary>
public sealed class FolderDialogModalPumpAotTests
{
    /// <summary>Shutdown waits for a nested modal to finish and then aborts once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShutdownWaitsForTargetModal()
    {
        var current = true;
        var shutdown = false;
        var calls = 0;
        var aborts = 0;
        var pump = new FolderDialogModalPump(
            () => current,
            () =>
            {
                calls++;
                current = false;
                shutdown = true;
            },
            () => aborts++,
            CancellationToken.None,
            () => shutdown);

        pump.Tick();
        pump.Tick();
        var nestedAborts = aborts;
        current = true;
        pump.Tick();
        pump.Tick();
        pump.ThrowIfFailed();

        await Assert.That(nestedAborts).IsEqualTo(0);
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(aborts).IsEqualTo(1);
    }

    /// <summary>A callback failure is preserved until the modal loop has exited.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CallbackFailureIsRethrownAfterAbort()
    {
        var expected = new InvalidOperationException("modal callback failed");
        var aborts = 0;
        var pump = new FolderDialogModalPump(static () => true, () => throw expected, () => aborts++, CancellationToken.None);
        pump.Tick();
        Exception? observed = null;
        try
        {
            pump.ThrowIfFailed();
        }
        catch (InvalidOperationException exception)
        {
            observed = exception;
        }

        await Assert.That(aborts).IsEqualTo(1);
        await Assert.That(observed).IsSameReferenceAs(expected);
    }
}

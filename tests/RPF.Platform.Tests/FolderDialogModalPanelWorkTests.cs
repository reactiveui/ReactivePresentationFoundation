// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Tests;

/// <summary>Checks managed work performed inside a native modal folder panel.</summary>
public sealed class FolderDialogModalPanelWorkTests
{
    /// <summary>Shutdown in a dispatcher slice stops accessory updates before the modal abort.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShutdownDuringDispatcherAbortsWithoutUpdating()
    {
        var stopping = false;
        var updates = 0;
        var aborts = 0;
        var work = new FolderDialogModalPanelWork(
            static () => { },
            () => stopping = true,
            () => updates++,
            CancellationToken.None,
            () => stopping);
        var pump = new FolderDialogModalPump(static () => true, work.Run, () => aborts++, CancellationToken.None, () => stopping);

        pump.Tick();
        pump.Tick();
        pump.ThrowIfFailed();

        await Assert.That(updates).IsEqualTo(0);
        await Assert.That(aborts).IsEqualTo(1);
    }

    /// <summary>Checks accessory failures around the dispatcher slice before updating the accessory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WorkChecksFailureBeforeAndAfterDispatcher()
    {
        const string Check = "check";
        var events = new List<string>();
        var work = new FolderDialogModalPanelWork(
            () => events.Add(Check),
            () => events.Add("dispatcher"),
            () => events.Add("accessory"),
            CancellationToken.None);

        work.Run();

        await Assert.That(events.SequenceEqual([Check, "dispatcher", Check, "accessory"], StringComparer.Ordinal)).IsTrue();
    }

    /// <summary>Cancellation during dispatcher work aborts the modal loop without updating the accessory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancellationDuringDispatcherAbortsWithoutUpdating()
    {
        using var cancellation = new CancellationTokenSource();
        var updates = 0;
        var aborts = 0;
        var work = new FolderDialogModalPanelWork(
            static () => { },
            () => _ = cancellation.CancelAsync(),
            () => updates++,
            cancellation.Token);
        var pump = new FolderDialogModalPump(static () => true, work.Run, () => aborts++, cancellation.Token);

        pump.Tick();
        pump.Tick();
        pump.ThrowIfFailed();

        await Assert.That(updates).IsEqualTo(0);
        await Assert.That(aborts).IsEqualTo(1);
    }

    /// <summary>A callback failure during dispatcher work is deferred until the modal loop exits.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AccessoryFailureAfterDispatcherAbortsAndIsPreserved()
    {
        var expected = new InvalidOperationException("accessory failed");
        var failure = false;
        var updates = 0;
        var aborts = 0;
        void CheckFailure()
        {
            if (!failure)
            {
                return;
            }

            throw expected;
        }

        var work = new FolderDialogModalPanelWork(
            CheckFailure,
            () => failure = true,
            () => updates++,
            CancellationToken.None);
        var pump = new FolderDialogModalPump(static () => true, work.Run, () => aborts++, CancellationToken.None);

        pump.Tick();
        var observed = await Assert.That(pump.ThrowIfFailed).Throws<InvalidOperationException>();

        await Assert.That(observed).IsSameReferenceAs(expected);
        await Assert.That(updates).IsEqualTo(0);
        await Assert.That(aborts).IsEqualTo(1);
    }
}

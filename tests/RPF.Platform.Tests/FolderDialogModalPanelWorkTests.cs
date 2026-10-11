// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Tests;

/// <summary>Checks managed work performed inside a native modal folder panel.</summary>
public sealed class FolderDialogModalPanelWorkTests
{
    /// <summary>Native work runs between managed work and accessory delivery for an active sheet.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ActiveSheetRunsBothPumpsInOrder()
    {
        const string Check = "check";
        const string Accessory = "accessory";
        var events = new List<string>();
        var work = new FolderDialogModalPanelWork(
            () => events.Add(Check),
            () => events.Add("managed"),
            () => events.Add(Accessory),
            CancellationToken.None,
            pumpNative: () => events.Add("native"));

        work.Run();

        await Assert.That(events.SequenceEqual([Check, "managed", Check, "native", Check, Accessory], StringComparer.Ordinal)).IsTrue();
    }

    /// <summary>A completed sheet does not start a new managed or native slice.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompletedSheetSkipsPumps()
    {
        var checks = 0;
        var pumps = 0;
        var updates = 0;
        var work = new FolderDialogModalPanelWork(
            () => checks++,
            () => pumps++,
            () => updates++,
            CancellationToken.None,
            static () => true,
            () => pumps++);

        work.Run();

        await Assert.That(checks).IsEqualTo(1);
        await Assert.That(pumps).IsEqualTo(0);
        await Assert.That(updates).IsEqualTo(0);
    }

    /// <summary>A stopped sheet does not enter the next pump or update its accessory.</summary>
    /// <param name="stopDuringNative">Whether the stop occurs in native rather than managed work.</param>
    /// <param name="cancelOwner">Whether owner closure rather than sheet completion causes the stop.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task SheetStopPreventsLaterWork(bool stopDuringNative, bool cancelOwner)
    {
        using var cancellation = new CancellationTokenSource();
        var completed = false;
        var nativeCalls = 0;
        var updates = 0;
        void Stop()
        {
            if (cancelOwner)
            {
                cancellation.Cancel();
            }
            else
            {
                completed = true;
            }
        }

        Action managed = stopDuringNative ? static () => { } : Stop;
        Action native = stopDuringNative
            ? () =>
            {
                nativeCalls++;
                Stop();
            }
            : () => nativeCalls++;
        var work = new FolderDialogModalPanelWork(
            static () => { },
            managed,
            () => updates++,
            cancellation.Token,
            () => completed,
            native);

        work.Run();

        await Assert.That(nativeCalls).IsEqualTo(stopDuringNative ? 1 : 0);
        await Assert.That(updates).IsEqualTo(0);
    }

    /// <summary>Failures reported during native work are delivered before an accessory update.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativePumpFailureIsNotHiddenByCompletion()
    {
        var expected = new InvalidOperationException("native callback failure");
        var completed = false;
        var failed = false;
        var updates = 0;
        void CheckFailure()
        {
            if (!failed)
            {
                return;
            }

            throw expected;
        }

        var work = new FolderDialogModalPanelWork(
            CheckFailure,
            static () => { },
            () => updates++,
            CancellationToken.None,
            () => completed,
            () =>
            {
                failed = true;
                completed = true;
            });

        var observed = await Assert.That(work.Run).Throws<InvalidOperationException>();
        await Assert.That(observed).IsSameReferenceAs(expected);
        await Assert.That(updates).IsEqualTo(0);
    }

    /// <summary>Shutdown in a dispatcher slice stops accessory updates before the modal abort.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShutdownDuringDispatcherAbortsWithoutUpdating()
    {
        var stopping = false;
        var updates = 0;
        var aborts = 0;
        var nativeCalls = 0;
        var work = new FolderDialogModalPanelWork(
            static () => { },
            () => stopping = true,
            () => updates++,
            CancellationToken.None,
            () => stopping,
            () => nativeCalls++);
        var pump = new FolderDialogModalPump(static () => true, work.Run, () => aborts++, CancellationToken.None, () => stopping);

        pump.Tick();
        pump.Tick();
        pump.ThrowIfFailed();

        await Assert.That(updates).IsEqualTo(0);
        await Assert.That(nativeCalls).IsEqualTo(0);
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

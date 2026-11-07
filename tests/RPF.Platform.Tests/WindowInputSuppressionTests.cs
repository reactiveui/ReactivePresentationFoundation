// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Controls;

namespace RPF.Platform.Tests;

/// <summary>Checks propagation of a window's enabled state to its native input queue.</summary>
public sealed class WindowInputSuppressionTests
{
    /// <summary>The test surface extent.</summary>
    private const uint Extent = 40;

    /// <summary>The native pointer input category.</summary>
    private const uint PointerCategory = 2;

    /// <summary>The native pointer press kind.</summary>
    private const uint PointerPress = 4;

    /// <summary>The native pointer release kind.</summary>
    private const uint PointerRelease = 5;

    /// <summary>The maximum time allowed for a wrong-thread lease release.</summary>
    private const int WorkerTimeoutSeconds = 5;

    /// <summary>A disabled window starts suppressed, resumes input when enabled, and detaches on disposal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HostSynchronizesEnabledStateAndDetaches()
    {
        var window = new Window { IsEnabled = false };
        var backend = new SuppressionBackend();
        var host = new PlatformWpfWindow(window, backend);
        host.Show();
        window.IsEnabled = true;
        window.IsEnabled = false;
        host.Dispose();
        window.IsEnabled = true;
        await Assert.That(backend.States).IsEquivalentTo([true, false, true], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>The modal host capability forwards a live handle and releases its backend lease.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DialogModalLeaseUsesLiveBackendWindow()
    {
        var window = new Window();
        var backend = new SuppressionBackend();
        using var host = new PlatformWpfWindow(window, backend);
        var capability = (IDialogModalHost)host;
        var before = capability.EnterDialogModal();
        host.Show();
        var lease = capability.EnterDialogModal();
        var acquired = backend.ModalEntries;
        lease?.Dispose();
        await Assert.That(before).IsNull();
        await Assert.That(lease).IsNotNull();
        await Assert.That(acquired).IsEqualTo(1);
        await Assert.That(backend.ModalExits).IsEqualTo(1);
    }

    /// <summary>Input suppression does not depend on native close-request protection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DialogInputLeaseWorksWithoutNativeCloseLease()
    {
        var window = new Window();
        var backend = new InputOnlyBackend();
        using var host = new PlatformWpfWindow(window, backend);
        host.Show();
        var lease = ((IDialogInputModalHost)host).EnterDialogInputModal();
        var during = backend.Suppressed;
        lease?.Dispose();
        await Assert.That(lease).IsNotNull();
        await Assert.That(during).IsTrue();
        await Assert.That(backend.Suppressed).IsFalse();
        await Assert.That(window.IsEnabled).IsTrue();
    }

    /// <summary>Modal input suppression preserves the managed enabled state until the last lease is released.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DialogInputModalLeasesNestAndDisposeOnce()
    {
        var window = new Window();
        var backend = new SuppressionBackend();
        using var host = new PlatformWpfWindow(window, backend);
        host.Show();
        var capability = (IDialogInputModalHost)host;
        var first = capability.EnterDialogInputModal();
        var enabledWhileModal = window.IsEnabled;
        var suppressedAfterFirst = backend.States[^1];
        var second = capability.EnterDialogInputModal();
        first?.Dispose();
        first?.Dispose();
        var suppressedAfterFirstRelease = backend.States[^1];
        second?.Dispose();
        var suppressedAfterLastRelease = backend.States[^1];

        await Assert.That(first).IsNotNull();
        await Assert.That(second).IsNotNull();
        await Assert.That(enabledWhileModal).IsTrue();
        await Assert.That(window.IsEnabled).IsTrue();
        await Assert.That(suppressedAfterFirst).IsTrue();
        await Assert.That(suppressedAfterFirstRelease).IsTrue();
        await Assert.That(suppressedAfterLastRelease).IsFalse();
    }

    /// <summary>Changing the local enabled state cannot bypass an active modal input lease.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DialogInputModalCombinesWithLocalEnabledState()
    {
        var window = new Window();
        var backend = new SuppressionBackend();
        using var host = new PlatformWpfWindow(window, backend);
        host.Show();
        var lease = ((IDialogInputModalHost)host).EnterDialogInputModal();
        window.IsEnabled = false;
        window.IsEnabled = true;
        var suppressedAfterReenable = backend.States[^1];
        window.IsEnabled = false;
        lease?.Dispose();
        var suppressedAfterRelease = backend.States[^1];
        window.IsEnabled = true;

        await Assert.That(lease).IsNotNull();
        await Assert.That(suppressedAfterReenable).IsTrue();
        await Assert.That(suppressedAfterRelease).IsTrue();
        await Assert.That(backend.States[^1]).IsFalse();
    }

    /// <summary>Entering modal input suppression cancels an active pointer gesture.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DialogInputModalCancelsActivePointerGesture()
    {
        var button = new Button();
        var clicks = 0;
        button.Click += (_, _) => clicks++;
        var window = new Window { Content = button, Width = Extent, Height = Extent, Visibility = Visibility.Visible };
        var backend = new SuppressionBackend();
        using var host = new PlatformWpfWindow(window, backend);
        host.Show();
        backend.Events.Enqueue(new() { Version = 1, Category = PointerCategory, Kind = PointerPress, X = 1, Y = 1, Button = 1 });
        host.Pump();
        var pressed = button.IsPressed;
        var lease = ((IDialogInputModalHost)host).EnterDialogInputModal();
        var cancelled = !button.IsPressed;
        lease?.Dispose();
        backend.Events.Enqueue(new() { Version = 1, Category = PointerCategory, Kind = PointerRelease, X = 1, Y = 1, Button = 1 });
        host.Pump();

        await Assert.That(lease).IsNotNull();
        await Assert.That(pressed).IsTrue();
        await Assert.That(cancelled).IsTrue();
        await Assert.That(clicks).IsEqualTo(0);
    }

    /// <summary>Input already delivered by a backend during a dialog is discarded, and later input works.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DialogInputModalDiscardsPacketsAndAllowsLaterInput()
    {
        var button = new Button();
        var clicks = 0;
        button.Click += (_, _) => clicks++;
        var window = new Window { Content = button, Width = Extent, Height = Extent, Visibility = Visibility.Visible };
        var backend = new SuppressionBackend();
        using var host = new PlatformWpfWindow(window, backend);
        host.Show();
        using (var lease = ((IDialogInputModalHost)host).EnterDialogInputModal())
        {
            backend.Events.Enqueue(new() { Version = 1, Category = PointerCategory, Kind = PointerPress, X = 1, Y = 1, Button = 1 });
            backend.Events.Enqueue(new() { Version = 1, Category = PointerCategory, Kind = PointerRelease, X = 1, Y = 1, Button = 1 });
            host.Pump();
        }

        var modalClicks = clicks;
        backend.Events.Enqueue(new() { Version = 1, Category = PointerCategory, Kind = PointerPress, X = 1, Y = 1, Button = 1 });
        backend.Events.Enqueue(new() { Version = 1, Category = PointerCategory, Kind = PointerRelease, X = 1, Y = 1, Button = 1 });
        host.Pump();
        await Assert.That(modalClicks).IsEqualTo(0);
        await Assert.That(clicks).IsEqualTo(1);
    }

    /// <summary>Releasing a modal input lease after host disposal does not touch the destroyed backend window.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DialogInputModalLeaseCanBeReleasedAfterHostDisposal()
    {
        var backend = new SuppressionBackend();
        var host = new PlatformWpfWindow(new Window(), backend);
        host.Show();
        var lease = ((IDialogInputModalHost)host).EnterDialogInputModal();
        host.Dispose();
        var stateCountAfterDisposal = backend.States.Count;
        lease?.Dispose();
        lease?.Dispose();

        await Assert.That(lease).IsNotNull();
        await Assert.That(backend.States.Count).IsEqualTo(stateCountAfterDisposal);
    }

    /// <summary>A wrong-thread release fails without losing the owner thread's ability to release the lease.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DialogInputModalLeaseRejectsWrongThreadWithoutLeaking()
    {
        var backend = new SuppressionBackend();
        using var host = new PlatformWpfWindow(new Window(), backend);
        host.Show();
        var lease = ((IDialogInputModalHost)host).EnterDialogInputModal();
        var rejected = false;
        var worker = new Thread(() =>
        {
            try
            {
                lease?.Dispose();
            }
            catch (InvalidOperationException)
            {
                rejected = true;
            }
        });
        worker.Start();
        if (!worker.Join(TimeSpan.FromSeconds(WorkerTimeoutSeconds)))
        {
            throw new TimeoutException("The lease release worker did not finish.");
        }

        var stillSuppressed = host.IsDialogInputSuppressed;
        lease?.Dispose();
        await Assert.That(lease).IsNotNull();
        await Assert.That(rejected).IsTrue();
        await Assert.That(stillSuppressed).IsTrue();
        await Assert.That(host.IsDialogInputSuppressed).IsFalse();
    }

    /// <summary>A throwing pointer cancellation rolls back modal input suppression.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DialogInputModalAcquisitionRollsBackAfterCancellationFailure()
    {
        var button = new ThrowingCancelButton();
        var window = new Window { Content = button, Width = Extent, Height = Extent, Visibility = Visibility.Visible };
        var backend = new SuppressionBackend();
        using var host = new PlatformWpfWindow(window, backend);
        host.Show();
        backend.Events.Enqueue(new() { Version = 1, Category = PointerCategory, Kind = PointerPress, X = 1, Y = 1, Button = 1 });
        host.Pump();
        var pressed = button.IsPressed;
        var failed = false;
        try
        {
            _ = ((IDialogInputModalHost)host).EnterDialogInputModal();
        }
        catch (InvalidOperationException)
        {
            failed = true;
        }

        await Assert.That(pressed).IsTrue();
        await Assert.That(failed).IsTrue();
        await Assert.That(host.IsDialogInputSuppressed).IsFalse();
        await Assert.That(backend.States[^1]).IsFalse();
    }

    /// <summary>A cancellation callback can dispose the host while a modal lease is acquired.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DialogInputModalAcquisitionToleratesHostDisposal()
    {
        var button = new DisposingCancelButton();
        var window = new Window { Content = button, Width = Extent, Height = Extent, Visibility = Visibility.Visible };
        var backend = new SuppressionBackend();
        var host = new PlatformWpfWindow(window, backend);
        button.CancelAction = host.Dispose;
        host.Show();
        backend.Events.Enqueue(new() { Version = 1, Category = PointerCategory, Kind = PointerPress, X = 1, Y = 1, Button = 1 });
        host.Pump();
        var pressed = button.IsPressed;
        var lease = ((IDialogInputModalHost)host).EnterDialogInputModal();
        var closed = !host.IsOpen;
        var stateCount = backend.States.Count;
        lease?.Dispose();
        await Assert.That(pressed).IsTrue();
        await Assert.That(lease).IsNotNull();
        await Assert.That(closed).IsTrue();
        await Assert.That(backend.States.Count).IsEqualTo(stateCount);
    }

    /// <summary>Disabling a host cancels a pressed gesture before its native release can be discarded.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisablingHostCancelsActivePointerGesture()
    {
        var button = new Button();
        var clicks = 0;
        button.Click += (_, _) => clicks++;
        var window = new Window { Content = button, Width = Extent, Height = Extent, Visibility = Visibility.Visible };
        var backend = new SuppressionBackend();
        using var host = new PlatformWpfWindow(window, backend);
        host.Show();
        backend.Events.Enqueue(new() { Version = 1, Category = PointerCategory, Kind = PointerPress, X = 1, Y = 1, Button = 1 });
        host.Pump();
        var pressed = button.IsPressed;
        window.IsEnabled = false;
        var cancelled = !button.IsPressed;
        window.IsEnabled = true;
        backend.Events.Enqueue(new() { Version = 1, Category = PointerCategory, Kind = PointerRelease, X = 1, Y = 1, Button = 1 });
        host.Pump();
        await Assert.That(pressed).IsTrue();
        await Assert.That(cancelled).IsTrue();
        await Assert.That(clicks).IsEqualTo(0);
    }

    /// <summary>Reports an input-capable host without native close protection.</summary>
    private sealed class InputOnlyBackend : InertWindowBackend, INativeWindowBackend, IInputSuppressionBackend
    {
        /// <summary>Gets whether native input is suppressed.</summary>
        internal bool Suppressed { get; private set; }

        /// <inheritdoc />
        public new ulong Create(ReadOnlySpan<byte> title, uint width, uint height) => 1;

        /// <inheritdoc />
        public new int SetTopmost(ulong handle, uint topmost) => 0;

        /// <inheritdoc />
        public new int Poll(ulong handle, out NativeWindowState state)
        {
            state = new() { Open = 1, Width = Extent, Height = Extent };
            return 0;
        }

        /// <inheritdoc />
        public override int Present(ulong handle, nint pixels, ulong count, uint width, uint height) => 0;

        /// <inheritdoc />
        public void SetInputSuppressed(ulong handle, bool suppressed) => Suppressed = suppressed;
    }

    /// <summary>Reports a live host and records native input admission changes.</summary>
    private sealed class SuppressionBackend : InertWindowBackend, INativeWindowBackend, IInputSuppressionBackend, IDialogModalBackend
    {
        /// <summary>Gets the requested suppression states.</summary>
        public List<bool> States { get; } = [];

        /// <summary>Gets the pending fake native packets.</summary>
        public Queue<NativeWindowEvent> Events { get; } = new();

        /// <summary>Gets the number of modal leases acquired.</summary>
        public int ModalEntries { get; private set; }

        /// <summary>Gets the number of modal leases released.</summary>
        public int ModalExits { get; private set; }

        /// <inheritdoc />
        public new ulong Create(ReadOnlySpan<byte> title, uint width, uint height) => 1;

        /// <inheritdoc />
        public new int SetTopmost(ulong handle, uint topmost) => 0;

        /// <inheritdoc />
        public new int Poll(ulong handle, out NativeWindowState state)
        {
            state = new() { Open = 1, Width = Extent, Height = Extent };
            return 0;
        }

        /// <inheritdoc />
        public new int NextEvent(ulong handle, uint version, uint size, out NativeWindowEvent input) => Events.TryDequeue(out input) ? 1 : 0;

        /// <inheritdoc />
        public override int Present(ulong handle, nint pixels, ulong count, uint width, uint height) => 0;

        /// <inheritdoc />
        public void SetInputSuppressed(ulong handle, bool suppressed) => States.Add(suppressed);

        /// <inheritdoc />
        public IDisposable? EnterDialogModal(ulong handle)
        {
            ModalEntries++;
            return new ModalLease(() => ModalExits++);
        }
    }

    /// <summary>Simulates an application callback failure during pointer cancellation.</summary>
    private sealed class ThrowingCancelButton : Button
    {
        /// <inheritdoc />
        protected override void OnPointerCanceled() => throw new InvalidOperationException("Pointer cancellation failed.");
    }

    /// <summary>Invokes a callback during pointer cancellation.</summary>
    private sealed class DisposingCancelButton : Button
    {
        /// <summary>Gets or sets the cancellation callback.</summary>
        public Action? CancelAction { get; set; }

        /// <inheritdoc />
        protected override void OnPointerCanceled() => CancelAction?.Invoke();
    }

    /// <summary>Releases a simulated backend modal scope once.</summary>
    /// <param name="release">The callback to invoke on release.</param>
    private sealed class ModalLease(Action release) : IDisposable
    {
        /// <summary>The pending release callback.</summary>
        private Action? _release = release;

        /// <inheritdoc />
        public void Dispose() => Interlocked.Exchange(ref _release, null)?.Invoke();
    }
}

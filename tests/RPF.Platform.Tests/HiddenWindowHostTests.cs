// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Verifies the prepared host lifecycle without a native desktop.</summary>
public sealed class HiddenWindowHostTests
{
    /// <summary>Registered popups use the existing popup creation path instead of ordinary hidden windows.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PopupDeclinesOrdinaryHiddenPreparation()
    {
        var window = new Window();
        var popup = new System.Windows.Controls.Primitives.Popup();
        var register = typeof(PopupPresentationRuntime).GetMethod("Register", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        var unregister = typeof(PopupPresentationRuntime).GetMethod("Unregister", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        var factory = new PlatformWpfBootstrap.RustPresentationHostFactory(new HiddenBackend());
        object? host;
        _ = register.Invoke(null, [window, popup]);
        try
        {
            host = factory.CreateHidden(window);
        }
        finally
        {
            _ = unregister.Invoke(null, [window]);
        }

        await Assert.That(host).IsNull();
    }

    /// <summary>Prepared hosts expose their handle but do not poll, render, or configure the window before Show.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PrepareAndPumpDoNotShowOrPollAndShowUsesPreparedIdentity()
    {
        var backend = new HiddenBackend();
        using var host = new PlatformWpfWindow(new Window(), backend);
        host.PrepareHidden();
        var handle = ((IWin32WindowHost)host).WindowHandle;
        var open = host.IsOpen;
        host.Pump();
        var pollsBeforeShow = backend.Polls;
        var showCallsBeforeShow = backend.Shows;
        var framesBeforeShow = host.PresentedFrames;
        host.Show();
        host.Dispose();

        await Assert.That(handle).IsEqualTo((nint)HiddenBackend.Identity);
        await Assert.That(open).IsTrue();
        await Assert.That(pollsBeforeShow).IsEqualTo(0);
        await Assert.That(showCallsBeforeShow).IsEqualTo(0);
        await Assert.That(framesBeforeShow).IsEqualTo(0L);
        await Assert.That(backend.Shows).IsEqualTo(1);
        await Assert.That(backend.ShownIdentity).IsEqualTo(HiddenBackend.Identity);
        await Assert.That(backend.Polls).IsEqualTo(1);
        await Assert.That(backend.Closes).IsEqualTo(1);
    }

    /// <summary>Disposal retires a prepared handle even if it was never shown.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposePreparedHostClosesTheNativeWindow()
    {
        var backend = new HiddenBackend();
        var host = new PlatformWpfWindow(new Window(), backend);
        host.PrepareHidden();
        host.Dispose();
        var handle = ((IWin32WindowHost)host).WindowHandle;

        await Assert.That(backend.Closes).IsEqualTo(1);
        await Assert.That(backend.Shows).IsEqualTo(0);
        await Assert.That(handle).IsEqualTo(IntPtr.Zero);
    }

    /// <summary>A failed native show leaves the prepared identity owned until disposal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedShowKeepsOwnershipForCleanup()
    {
        var backend = new HiddenBackend { ShowStatus = -1 };
        var host = new PlatformWpfWindow(new Window(), backend);
        host.PrepareHidden();
        Exception? failure = null;
        try
        {
            host.Show();
        }
        catch (InvalidOperationException exception)
        {
            failure = exception;
        }

        host.Dispose();
        await Assert.That(failure).IsNotNull();
        await Assert.That(backend.Polls).IsEqualTo(0);
        await Assert.That(backend.Closes).IsEqualTo(1);
    }

    /// <summary>Records native lifecycle calls for a single prepared window.</summary>
    private sealed class HiddenBackend : InertWindowBackend, INativeWindowBackend, IHiddenNativeWindowBackend, IWin32WindowHandleProvider
    {
        /// <summary>The fake backend identity.</summary>
        internal const ulong Identity = 42;

        /// <summary>Gets or sets the show result.</summary>
        internal int ShowStatus { get; set; }

        /// <summary>Gets the number of show calls.</summary>
        internal int Shows { get; private set; }

        /// <summary>Gets the identity passed to show.</summary>
        internal ulong ShownIdentity { get; private set; }

        /// <summary>Gets the number of poll calls.</summary>
        internal int Polls { get; private set; }

        /// <summary>Gets the number of close calls.</summary>
        internal int Closes { get; private set; }

        /// <inheritdoc />
        public ulong CreateHidden(ReadOnlySpan<byte> title, uint width, uint height) => Identity;

        /// <inheritdoc />
        public int ShowPrepared(ulong handle)
        {
            Shows++;
            ShownIdentity = handle;
            return ShowStatus;
        }

        /// <inheritdoc />
        public IntPtr GetWindowHandle(ulong handle) => (nint)handle;

        /// <inheritdoc />
        public new int SetIconPath(ulong handle, ReadOnlySpan<byte> path) => 0;

        /// <inheritdoc />
        public new int Poll(ulong handle, out NativeWindowState state)
        {
            Polls++;
            state = default;
            return 0;
        }

        /// <inheritdoc />
        public new int SetTopmost(ulong handle, uint topmost) => 0;

        /// <inheritdoc />
        public new int Close(ulong handle)
        {
            Closes++;
            return 0;
        }
    }
}

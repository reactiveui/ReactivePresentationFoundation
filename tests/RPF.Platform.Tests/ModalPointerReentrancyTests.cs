// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace RPF.Platform.Tests;

/// <summary>Checks pointer operations interrupted by dialog input suppression.</summary>
[NotInParallel]
public sealed class ModalPointerReentrancyTests
{
    /// <summary>The test surface extent.</summary>
    private const uint Extent = 40;

    /// <summary>The pointer event category.</summary>
    private const uint PointerCategory = 2;

    /// <summary>The pointer press kind.</summary>
    private const uint Press = 4;

    /// <summary>The pointer release kind.</summary>
    private const uint Release = 5;

    /// <summary>A popup closing callback can enter a dialog without replaying the interrupted press.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DialogOpenedDuringPopupDismissalCancelsTheOriginalPress()
    {
        var previousFactory = PresentationRuntime.HostFactory;
        PresentationRuntime.HostFactory = new PopupHostFactory();
        var ownerButton = new Button();
        var owner = new Window { Content = ownerButton, Width = Extent, Height = Extent };
        var sourceButton = new Button();
        var clicks = 0;
        sourceButton.Click += (_, _) => clicks++;
        var source = new Window { Content = sourceButton, Width = Extent, Height = Extent, Visibility = Visibility.Visible };
        var backend = new PointerBackend();
        var host = new PlatformWpfWindow(source, backend);
        var closed = false;
        var entered = false;
        var pressed = false;
        try
        {
            owner.Show();
            host.Show();
            var popup = new Popup { PlacementTarget = ownerButton, Child = new Button { Width = Extent, Height = Extent }, StaysOpen = false, IsOpen = true };
            popup.Closed += (_, _) =>
            {
                closed = true;
                using var lease = ((IDialogInputModalHost)host).EnterDialogInputModal();
                entered = lease is not null;
            };

            backend.Events.Enqueue(new() { Version = 1, Category = PointerCategory, Kind = Press, X = 1, Y = 1, Button = 1 });
            host.Pump();
            pressed = sourceButton.IsPressed;
            backend.Events.Enqueue(new() { Version = 1, Category = PointerCategory, Kind = Release, X = 1, Y = 1, Button = 1 });
            host.Pump();
        }
        finally
        {
            host.Dispose();
            owner.Close();
            PresentationRuntime.HostFactory = previousFactory;
        }

        await Assert.That(closed).IsTrue();
        await Assert.That(entered).IsTrue();
        await Assert.That(pressed).IsFalse();
        await Assert.That(clicks).IsEqualTo(0);
    }

    /// <summary>Supplies a native packet source and the modal input capability.</summary>
    private sealed class PointerBackend : InertWindowBackend, INativeWindowBackend, IInputSuppressionBackend, IDialogModalBackend
    {
        /// <summary>The backend capability for owner-relative popup coordinates.</summary>
        private const int OwnerRelativePopups = 2;

        /// <summary>Gets pending test packets.</summary>
        public Queue<NativeWindowEvent> Events { get; } = new();

        /// <inheritdoc />
        public new ulong Create(ReadOnlySpan<byte> title, uint width, uint height) => 1;

        /// <inheritdoc />
        public new int SetTopmost(ulong handle, uint topmost) => 0;

        /// <inheritdoc />
        public new int SupportsPopup(ulong owner) => OwnerRelativePopups;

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
        public void SetInputSuppressed(ulong handle, bool suppressed) { }

        /// <inheritdoc />
        public IDisposable? EnterDialogModal(ulong handle) => null;
    }

    /// <summary>Creates simple popup-capable hosts for the unrelated window.</summary>
    private sealed class PopupHostFactory : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => new PopupHost();
    }

    /// <summary>Supplies deterministic geometry without a native window.</summary>
    private sealed class PopupHost : IPopupWindowHost
    {
        /// <inheritdoc />
        public bool IsOpen { get; private set; }

        /// <inheritdoc />
        public bool Topmost { get; set; }

        /// <inheritdoc />
        public Point ClientOrigin => default;

        /// <inheritdoc />
        public Rect WorkArea => new(0, 0, Extent, Extent);

        /// <inheritdoc />
        public void ConfigurePopup(Rect bounds, bool activate) { }

        /// <inheritdoc />
        public void Show() => IsOpen = true;

        /// <inheritdoc />
        public void Pump() { }

        /// <inheritdoc />
        public void Invalidate() { }

        /// <inheritdoc />
        public void Dispose() => IsOpen = false;
    }
}

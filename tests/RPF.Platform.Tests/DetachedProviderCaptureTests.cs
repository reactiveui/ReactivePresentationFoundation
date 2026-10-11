// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;

namespace RPF.Platform.Tests;

/// <summary>Reproduces explicit capture after an intervening move has retired the implicit gesture ancestry.</summary>
[NotInParallel]
public sealed class DetachedProviderCaptureTests
{
    /// <summary>Native loss uses the explicit provider after an invalid gesture has already been canceled by motion.</summary>
    /// <param name="deactivate">Whether the native source deactivates instead of reporting capture loss.</param>
    /// <param name="nativeCapability">Whether the host supplies native or managed compatibility capture.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task DetachMoveThenNativeCancellationClearsExplicitCapture(bool deactivate, bool nativeCapability)
    {
        using var fixture = new Fixture(nativeCapability);
        fixture.Input.PointerPressed(new(1, 1));
        _ = fixture.Target.CaptureMouse();
        fixture.Window.Content = null;
        fixture.Input.PointerMoved(new(1, 1));
        await Assert.That(Mouse.Captured).IsSameReferenceAs(fixture.Target);
        if (deactivate)
        {
            fixture.Input.Deactivate();
        }
        else
        {
            fixture.Input.PointerCanceled();
        }

        await Assert.That(Mouse.Captured).IsNull();
        await Assert.That(fixture.Target.IsMouseCaptured).IsFalse();
        await Assert.That(fixture.Window.IsMouseCaptureWithin).IsFalse();
        await Assert.That(fixture.Target.IsPressed).IsFalse();
    }

    /// <summary>Restoring the tree before queued reevaluation retains explicit ownership after implicit gesture cancellation.</summary>
    /// <param name="nativeCapability">Whether the host supplies native or managed compatibility capture.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DetachMoveThenReattachRetainsExplicitCapture(bool nativeCapability)
    {
        using var fixture = new Fixture(nativeCapability);
        fixture.Input.PointerPressed(new(1, 1));
        _ = fixture.Target.CaptureMouse();
        fixture.Window.Content = null;
        fixture.Input.PointerMoved(new(1, 1));
        fixture.Window.Content = fixture.Target;
        Dispatcher.CurrentDispatcher.Pump();
        await Assert.That(Mouse.Captured).IsSameReferenceAs(fixture.Target);
        await Assert.That(fixture.Target.IsPressed).IsFalse();
        await Assert.That(fixture.Window.IsMouseCaptureWithin).IsTrue();
    }

    /// <summary>Explicit provenance can retire capture independently of any native button gesture.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NativeLossWithoutImplicitGestureClearsExplicitCapture()
    {
        using var fixture = new Fixture();
        _ = fixture.Target.CaptureMouse();
        fixture.Window.Content = null;
        fixture.Input.PointerCanceled(0, releaseMouseCapture: true);
        await Assert.That(Mouse.Captured).IsNull();
        await Assert.That(fixture.Window.IsMouseCaptureWithin).IsFalse();
    }

    /// <summary>Creates a genuine WindowPresentationSource over a host with no desktop surface.</summary>
    private sealed class Fixture : IDisposable
    {
        /// <summary>The finite test window extent.</summary>
        private const double Extent = 40;

        /// <summary>The host factory restored after the fixture.</summary>
        private readonly IPresentationHostFactory? _previousFactory = PresentationRuntime.HostFactory;

        /// <summary>Initializes a new instance of the <see cref="Fixture"/> class.</summary>
        /// <param name="nativeCapability">Whether the host supplies native explicit capture.</param>
        internal Fixture(bool nativeCapability = true)
        {
            PresentationRuntime.HostFactory = new Factory(nativeCapability);
            Window = new() { Width = Extent, Height = Extent, Content = Target };
            Window.Show();
            Input = new(Window);
        }

        /// <summary>Gets the explicit and implicit target.</summary>
        internal Button Target { get; } = new();

        /// <summary>Gets the presented managed window.</summary>
        internal Window Window { get; }

        /// <summary>Gets its native input routing boundary.</summary>
        internal WindowInputDispatcher Input { get; }

        /// <inheritdoc/>
        public void Dispose()
        {
            try
            {
                _ = Mouse.Capture(null);
                Input.Deactivate();
                Window.Close();
            }
            finally
            {
                PresentationRuntime.HostFactory = _previousFactory;
            }
        }
    }

    /// <summary>Creates hosts without contacting a desktop window system.</summary>
    /// <param name="nativeCapability">Whether the host supplies native explicit capture.</param>
    private sealed class Factory(bool nativeCapability) : IPresentationHostFactory
    {
        /// <inheritdoc/>
        public IWindowHost Create(Window window) => new Host(nativeCapability);
    }

    /// <summary>Supplies explicit native capture operations without creating an operating-system window.</summary>
    /// <param name="nativeCapability">Whether the optional native capability is enabled.</param>
    private sealed class Host(bool nativeCapability) : IWindowHost, IMouseCaptureWindowHost
    {
        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <inheritdoc/>
        public bool SupportsMouseCapture => nativeCapability;

        /// <inheritdoc/>
        public bool TryCaptureMouse() => IsOpen;

        /// <inheritdoc/>
        public void ReleaseMouseCapture()
        {
        }

        /// <inheritdoc/>
        public void Show() => IsOpen = true;

        /// <inheritdoc/>
        public void Pump()
        {
        }

        /// <inheritdoc/>
        public void Invalidate()
        {
        }

        /// <inheritdoc/>
        public void Dispose() => IsOpen = false;
    }
}

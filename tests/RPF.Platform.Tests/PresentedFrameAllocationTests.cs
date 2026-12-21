// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Controls;
using System.Windows.Media;

namespace RPF.Platform.Tests;

/// <summary>Verifies that a window that draws a new frame on every pump allocates nothing once warm.</summary>
[NotInParallel]
public sealed class PresentedFrameAllocationTests
{
    /// <summary>The frames drawn before measuring.</summary>
    private const int WarmUp = 64;

    /// <summary>The frames measured in each round.</summary>
    private const int Frames = 256;

    /// <summary>The measured rounds; the smallest is kept so that a one-off cache fill does not count.</summary>
    private const int Rounds = 5;

    /// <summary>Redrawing an unchanged window on the bitmap path allocates nothing per frame.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RedrawingAWindowOnTheBitmapPathAllocatesNothing()
    {
        var backend = new PresentingBackend();
        var window = new Window { Content = new Border { Background = Brushes.Red } };
        var smallest = long.MaxValue;
        int presentsBefore;
        var host = new PlatformWpfWindow(window, backend);
        try
        {
            host.PrepareHidden();
            host.Show();
            for (var i = 0; i < WarmUp; i++)
            {
                host.Invalidate();
                host.Pump();
            }

            presentsBefore = backend.Presents;
            for (var round = 0; round < Rounds; round++)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                for (var i = 0; i < Frames; i++)
                {
                    host.Invalidate();
                    host.Pump();
                }

                smallest = Math.Min(smallest, GC.GetAllocatedBytesForCurrentThread() - before);
            }
        }
        finally
        {
            host.Dispose();
        }

        await TestContext.Current!.OutputWriter.WriteLineAsync($"Bitmap path: {smallest} bytes in {Frames} frames");
        await Assert.That(backend.Presents - presentsBefore).IsEqualTo(Frames * Rounds);
        await Assert.That(smallest).IsEqualTo(0L);
    }

    /// <summary>A backend that reports an open window and accepts every frame.</summary>
    private sealed class PresentingBackend : InertWindowBackend, INativeWindowBackend, IHiddenNativeWindowBackend, IWin32WindowHandleProvider
    {
        /// <summary>The fake backend identity.</summary>
        private const ulong Identity = 7;

        /// <summary>The client width of the fake window, in pixels.</summary>
        private const uint ClientWidth = 64;

        /// <summary>The client height of the fake window, in pixels.</summary>
        private const uint ClientHeight = 48;

        /// <summary>Gets the number of frames handed to the window.</summary>
        internal int Presents { get; private set; }

        /// <inheritdoc />
        public ulong CreateHidden(ReadOnlySpan<byte> title, uint width, uint height) => Identity;

        /// <inheritdoc />
        public int ShowPrepared(ulong handle) => 0;

        /// <inheritdoc />
        public IntPtr GetWindowHandle(ulong handle) => (nint)handle;

        /// <inheritdoc />
        public new int SetIconPath(ulong handle, ReadOnlySpan<byte> path) => 0;

        /// <inheritdoc />
        public new int Poll(ulong handle, out NativeWindowState state)
        {
            state = new() { Width = ClientWidth, Height = ClientHeight, Open = 1 };
            return 0;
        }

        /// <inheritdoc />
        public new int Present(ulong handle, nint pixels, ulong count, uint width, uint height)
        {
            Presents++;
            return 0;
        }

        /// <inheritdoc />
        public new int SetTopmost(ulong handle, uint topmost) => 0;
    }
}

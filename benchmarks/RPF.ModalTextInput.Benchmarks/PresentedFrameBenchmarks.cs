// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Attributes;
using RPF.Platform.Tests;

namespace RPF.ModalTextInput.Benchmarks;

/// <summary>Measures a window that draws a new frame into its bitmap on every pump, without an operating-system surface.</summary>
public class PresentedFrameBenchmarks : IDisposable
{
    /// <summary>The margin around the content, in device independent pixels.</summary>
    private const double ContentMargin = 8;

    /// <summary>The window host under measurement.</summary>
    private PlatformWpfWindow _host = null!;

    /// <summary>The deterministic native services.</summary>
    private Backend _backend = null!;

    /// <summary>Opens a window with simple content and draws its first frame.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _backend = new();
        var window = new Window { Content = new Border { Background = Brushes.SteelBlue, Margin = new(ContentMargin) } };
        _host = new(window, _backend);
        _host.PrepareHidden();
        _host.Show();
        Present();
        if (_backend.Presents == 0)
        {
            throw new InvalidOperationException("The window did not present a frame.");
        }
    }

    /// <summary>Closes the window.</summary>
    [GlobalCleanup]
    public void Cleanup() => Dispose();

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Invalidates the window and pumps it, which draws and presents one frame on the bitmap path.</summary>
    [Benchmark]
    public void Present()
    {
        _host.Invalidate();
        _host.Pump();
    }

    /// <summary>Closes the window.</summary>
    /// <param name="disposing">Whether the call comes from <see cref="Dispose()"/>.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing || _host is null)
        {
            return;
        }

        _host.Dispose();
        _host = null!;
    }

    /// <summary>A backend that reports an open window and accepts every frame.</summary>
    private sealed class Backend : InertWindowBackend, INativeWindowBackend, IHiddenNativeWindowBackend, IWin32WindowHandleProvider
    {
        /// <summary>The fake backend identity.</summary>
        private const ulong Identity = 7;

        /// <summary>The client width of the fake window, in pixels.</summary>
        private const uint ClientWidth = 640;

        /// <summary>The client height of the fake window, in pixels.</summary>
        private const uint ClientHeight = 480;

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

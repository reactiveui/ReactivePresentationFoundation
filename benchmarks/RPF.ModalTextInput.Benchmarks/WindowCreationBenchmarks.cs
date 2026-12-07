// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;
using BenchmarkDotNet.Attributes;
using RPF.Platform.Tests;

namespace RPF.ModalTextInput.Benchmarks;

/// <summary>Measures managed Window.Show host creation, initial sizing, and teardown without an operating-system surface.</summary>
public class WindowCreationBenchmarks
{
    /// <summary>The explicit window width.</summary>
    private const int WindowWidth = 640;

    /// <summary>The explicit window height.</summary>
    private const int WindowHeight = 480;

    /// <summary>The content width.</summary>
    private const int ContentWidth = 160;

    /// <summary>The content height.</summary>
    private const int ContentHeight = 90;

    /// <summary>The previous process host factory.</summary>
    private IPresentationHostFactory? _previousFactory;

    /// <summary>The deterministic native services.</summary>
    private Backend _backend = null!;

    /// <summary>Gets or sets whether both requested dimensions are explicit.</summary>
    [Params(false, true)]
    public bool ExplicitDimensions { get; set; }

    /// <summary>Gets or sets the automatic sizing mode.</summary>
    [Params(SizeToContent.Manual, SizeToContent.Width, SizeToContent.Height, SizeToContent.WidthAndHeight)]
    public SizeToContent Sizing { get; set; }

    /// <summary>Installs deterministic services and proves the real staged host creation path executes.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _previousFactory = PresentationRuntime.HostFactory;
        _backend = new();
        PresentationRuntime.HostFactory = new HostFactory(_backend);
        try
        {
            ShowAndClose();
            if (_backend.Created != 1 || _backend.Shown != 1 || _backend.Closed != 1 || !_backend.CreatedHidden || _backend.Polls == 0 || _backend.GeometryReads == 0)
            {
                throw new InvalidOperationException("Window.Show did not create, show, and close a staged chrome host.");
            }
        }
        catch
        {
            Cleanup();
            throw;
        }
    }

    /// <summary>Creates the framework window, shows its real platform host, and closes it.</summary>
    [Benchmark]
    public void ShowAndClose()
    {
        var window = new Window
        {
            Title = "Window creation workload",
            Width = ExplicitDimensions ? WindowWidth : double.NaN,
            Height = ExplicitDimensions ? WindowHeight : double.NaN,
            SizeToContent = Sizing,
            Content = new Border { Width = ContentWidth, Height = ContentHeight },
        };
        try
        {
            window.Show();
            if (window.NativeHost is not PlatformWpfWindow { IsOpen: true })
            {
                throw new InvalidOperationException("Window.Show did not open a PlatformWpfWindow.");
            }
        }
        finally
        {
            window.Close();
            Dispatcher.CurrentDispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
        }
    }

    /// <summary>Restores the process host factory.</summary>
    [GlobalCleanup]
    public void Cleanup() => PresentationRuntime.HostFactory = _previousFactory;

    /// <summary>Builds the actual managed host with deterministic native services.</summary>
    /// <param name="backend">The native services.</param>
    private sealed class HostFactory(Backend backend) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => new PlatformWpfWindow(window, backend);
    }

    /// <summary>Models a single sequential native window, including chrome, hidden creation, placement and sizing.</summary>
    private sealed class Backend : InertWindowBackend, INativeWindowBackend, INativeWindowChromeBackend, IHiddenNativeWindowBackend,
        INativeWindowShowBackend, INativeWindowPlacementBackend, INativeWindowResizeBackend
    {
        /// <summary>The horizontal frame extent.</summary>
        private const int FrameWidth = 16;

        /// <summary>The vertical frame extent.</summary>
        private const int FrameHeight = 39;

        /// <summary>The client horizontal offset.</summary>
        private const int ClientLeft = 8;

        /// <summary>The client vertical offset.</summary>
        private const int ClientTop = 31;

        /// <summary>The monitor work area width.</summary>
        private const int WorkWidth = 1920;

        /// <summary>The monitor work area height.</summary>
        private const int WorkHeight = 1080;

        /// <summary>The current bounds.</summary>
        private NativeWindowBounds _bounds;

        /// <summary>Gets the number of created surfaces.</summary>
        public ulong Created { get; private set; }

        /// <summary>Gets the number of shown surfaces.</summary>
        public ulong Shown { get; private set; }

        /// <summary>Gets the number of closed surfaces.</summary>
        public ulong Closed { get; private set; }

        /// <summary>Gets whether the most recent creation was hidden.</summary>
        public bool CreatedHidden { get; private set; }

        /// <summary>Gets the number of native state polls.</summary>
        public ulong Polls { get; private set; }

        /// <summary>Gets the number of geometry reads.</summary>
        public ulong GeometryReads { get; private set; }

        /// <inheritdoc />
        public ulong CreateWindow(ReadOnlySpan<byte> title, uint width, uint height, in NativeWindowChrome chrome, bool hidden)
        {
            _bounds = new(0, 0, width + FrameWidth, height + FrameHeight, width, height);
            CreatedHidden = hidden;
            return ++Created;
        }

        /// <inheritdoc />
        public ulong CreateHidden(ReadOnlySpan<byte> title, uint width, uint height) => CreateWindow(title, width, height, default, true);

        /// <inheritdoc />
        public void SetChrome(ulong handle, in NativeWindowChrome chrome) { }

        /// <inheritdoc />
        public int ShowPrepared(ulong handle, bool activate)
        {
            Shown++;
            return 0;
        }

        /// <inheritdoc />
        public int ShowPrepared(ulong handle) => ShowPrepared(handle, true);

        /// <inheritdoc />
        public override int Close(ulong handle)
        {
            Closed++;
            return 0;
        }

        /// <inheritdoc />
        public new int SetTopmost(ulong handle, uint topmost) => 0;

        /// <inheritdoc />
        public override int Poll(ulong handle, out NativeWindowState state)
        {
            Polls++;
            state = new() { Open = 1, Width = (uint)_bounds.ClientWidth, Height = (uint)_bounds.ClientHeight };
            return 0;
        }

        /// <inheritdoc />
        public override int Present(ulong handle, nint pixels, ulong count, uint width, uint height) => 0;

        /// <inheritdoc />
        public bool TryGetBounds(ulong handle, out NativeWindowBounds bounds)
        {
            bounds = _bounds;
            return true;
        }

        /// <inheritdoc />
        public void SetPosition(ulong handle, double left, double top) => _bounds = _bounds with { Left = left, Top = top };

        /// <inheritdoc />
        public bool TryGetPointerWorkArea(ulong handle, out Rect workArea)
        {
            workArea = new(0, 0, WorkWidth, WorkHeight);
            return true;
        }

        /// <inheritdoc />
        public void SetRequestedSize(ulong handle, double width, double height)
        {
            var nextWidth = double.IsNaN(width) ? _bounds.Width : width;
            var nextHeight = double.IsNaN(height) ? _bounds.Height : height;
            _bounds = _bounds with { Width = nextWidth, Height = nextHeight, ClientWidth = Math.Max(0, nextWidth - FrameWidth), ClientHeight = Math.Max(0, nextHeight - FrameHeight) };
        }

        /// <inheritdoc />
        public override int GetGeometry(ulong handle, uint version, uint size, out NativeWindowGeometry geometry)
        {
            GeometryReads++;
            geometry = new()
            {
                Version = 1,
                ClientX = _bounds.Left + ClientLeft,
                ClientY = _bounds.Top + ClientTop,
                ClientWidth = _bounds.ClientWidth,
                ClientHeight = _bounds.ClientHeight,
                WorkWidth = WorkWidth,
                WorkHeight = WorkHeight,
                Scale = 1,
            };
            return 0;
        }
    }
}

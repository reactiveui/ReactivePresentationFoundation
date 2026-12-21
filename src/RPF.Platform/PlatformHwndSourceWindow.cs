// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>The native window of a <see cref="HwndSource"/>: it draws the root visual of the source with the Skia renderer and passes input and window messages on.</summary>
internal sealed partial class PlatformHwndSourceWindow : IHwndSourceWindow, INativeWindowMessageHook
{
    /// <summary>The version of the ordered input packets.</summary>
    private const uint InputVersion = 1;

    /// <summary>The size in bytes of an ordered input packet.</summary>
    private const uint InputPacketSize = 48;

    /// <summary>The size in bytes of a geometry packet.</summary>
    private const uint GeometryPacketSize = 80;

    /// <summary>The geometry version that reports the scale of the window.</summary>
    private const uint GeometryVersion = 2;

    /// <summary>The ordered keyboard packet category.</summary>
    private const uint KeyboardCategory = 1;

    /// <summary>The ordered pointer packet category.</summary>
    private const uint PointerCategory = 2;

    /// <summary>The ordered wheel packet category.</summary>
    private const uint WheelCategory = 3;

    /// <summary>The difference below which two scales are the same.</summary>
    private const double ScaleTolerance = 0.0001;

    /// <summary>The native pointer motion event kind.</summary>
    private const int PointerMoved = 3;

    /// <summary>The native pointer button press event kind.</summary>
    private const int PointerButtonPressed = 4;

    /// <summary>The native pointer button release event kind.</summary>
    private const int PointerButtonReleased = 5;

    /// <summary>The native pointer leave event kind.</summary>
    private const int PointerExited = 6;

    /// <summary>The native pointer capture cancellation event kind.</summary>
    private const int PointerCanceled = 7;

    /// <summary>Supplies the platform window services.</summary>
    private readonly INativeWindowBackend _backend;

    /// <summary>Supplies the creation and handle services of source windows.</summary>
    private readonly INativeHwndSourceBackend _sourceBackend;

    /// <summary>Receives the messages and changes of the window.</summary>
    private readonly IHwndSourceWindowClient _client;

    /// <summary>Draws the root visual.</summary>
    private readonly SkiaVisualRenderer _renderer = new();

    /// <summary>Supplies the graphics processor for the windows of this thread, or null when drawing stays on the processor.</summary>
    private readonly GpuRendering? _gpuRendering;

    /// <summary>The identity of the native window.</summary>
    private ulong _identity;

    /// <summary>The input dispatcher of the root visual that is presented.</summary>
    private WindowInputDispatcher? _input;

    /// <summary>The root visual that <see cref="_input"/> was made for.</summary>
    private UIElement? _inputRoot;

    /// <summary>The bitmap a frame is drawn into.</summary>
    private SKBitmap? _bitmap;

    /// <summary>The canvas that draws into <see cref="_bitmap"/>, kept with it so that a frame creates no canvas.</summary>
    private SKCanvas? _bitmapCanvas;

    /// <summary>The graphics processor surface a frame is drawn on, before it is read back into the bitmap.</summary>
    private SKSurface? _gpuSurface;

    /// <summary>The graphics processor context of this thread, or null.</summary>
    private GpuContext? _gpu;

    /// <summary>The color a frame is cleared to.</summary>
    private SKColor _background = SKColors.Transparent;

    /// <summary>The device pixels per logical unit.</summary>
    private double _scale = 1;

    /// <summary>The width of the client area in device pixels.</summary>
    private int _clientWidth;

    /// <summary>The height of the client area in device pixels.</summary>
    private int _clientHeight;

    /// <summary>Whether the next pump draws a frame.</summary>
    private bool _invalidated = true;

    /// <summary>Whether the draw on the graphics processor is not wanted.</summary>
    private bool _softwareOnly;

    /// <summary>Whether the client was told that the window is gone.</summary>
    private bool _destroyedReported;

    /// <summary>Whether the window was disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="PlatformHwndSourceWindow"/> class and creates its native window.</summary>
    /// <param name="backend">The platform window services.</param>
    /// <param name="sourceBackend">The platform window source services.</param>
    /// <param name="client">The source the window belongs to.</param>
    /// <param name="creation">The window to create.</param>
    /// <param name="gpuRendering">The graphics processor services, or null.</param>
    private PlatformHwndSourceWindow(
        INativeWindowBackend backend,
        INativeHwndSourceBackend sourceBackend,
        IHwndSourceWindowClient client,
        NativeHwndSourceCreation creation,
        GpuRendering? gpuRendering)
    {
        _backend = backend;
        _sourceBackend = sourceBackend;
        _client = client;
        _gpuRendering = gpuRendering;
        _identity = sourceBackend.CreateSourceWindow(creation, sourceBackend.SupportsWindowMessages ? this : null);
        if (_identity == 0)
        {
            return;
        }

        ReadClientState();
    }

    /// <inheritdoc />
    nint IHwndSourceWindow.Handle => _identity == 0 ? 0 : _sourceBackend.GetNativeHandle(_identity);

    /// <inheritdoc />
    public bool SupportsWindowMessages => _sourceBackend.SupportsWindowMessages;

    /// <inheritdoc />
    public double DpiScaleX => _scale;

    /// <inheritdoc />
    public double DpiScaleY => _scale;

    /// <inheritdoc />
    public int ClientWidth => _clientWidth;

    /// <inheritdoc />
    public int ClientHeight => _clientHeight;

    /// <inheritdoc />
    public void Invalidate() => _invalidated = true;

    /// <inheritdoc />
    public void SetSoftwareOnly(bool softwareOnly)
    {
        _softwareOnly = softwareOnly;
        if (softwareOnly)
        {
            ReleaseGpu();
        }

        _invalidated = true;
    }

    /// <inheritdoc />
    public void SetBackgroundColor(Color color)
    {
        _background = new(color.R, color.G, color.B, color.A);
        _invalidated = true;
    }

    /// <inheritdoc />
    public void Resize(int pixelWidth, int pixelHeight, bool isClientSize)
    {
        if (_identity == 0 || pixelWidth <= 0 || pixelHeight <= 0 || !_sourceBackend.ResizeWindow(_identity, pixelWidth, pixelHeight, isClientSize))
        {
            return;
        }

        ReadClientState();
        _invalidated = true;
    }

    /// <inheritdoc />
    public void Pump()
    {
        if (_disposed || _identity == 0)
        {
            return;
        }

        if (_backend.Poll(_identity, out var state) != 0 || state.Open == 0)
        {
            ReportDestroyed();
            return;
        }

        var width = (int)state.Width;
        var height = (int)state.Height;
        var scale = ReadScale();
        var oldScale = _scale;
        if (Math.Abs(scale - oldScale) > ScaleTolerance)
        {
            _scale = scale;
            _ = _client.OnDpiChanged(oldScale, oldScale, scale, scale, default);
            _invalidated = true;
        }

        if (width != _clientWidth || height != _clientHeight)
        {
            _clientWidth = width;
            _clientHeight = height;
            _client.OnClientSizeChanged(width, height);
            _invalidated = true;
        }

        DrainInput();
        DrainTextInput(_input);
        if (_disposed || !_invalidated)
        {
            return;
        }

        _invalidated = false;
        Present();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        ReleaseGpu();
        ReleaseBitmap();
        var identity = _identity;
        _identity = 0;
        if (identity != 0)
        {
            _ = _backend.Close(identity);
        }
    }

    /// <summary>Creates the window of a source.</summary>
    /// <param name="backend">The platform window services.</param>
    /// <param name="sourceBackend">The platform window source services.</param>
    /// <param name="parameters">The parameters of the source.</param>
    /// <param name="client">The source the window belongs to.</param>
    /// <param name="gpuRendering">The graphics processor services, or null.</param>
    /// <returns>The window, or null when the platform did not create one.</returns>
    internal static PlatformHwndSourceWindow? TryCreate(
        INativeWindowBackend backend,
        INativeHwndSourceBackend sourceBackend,
        HwndSourceParameters parameters,
        IHwndSourceWindowClient client,
        GpuRendering? gpuRendering)
    {
        var window = new PlatformHwndSourceWindow(backend, sourceBackend, client, ToCreation(parameters), gpuRendering);
        return window._identity == 0 ? null : window;
    }

    /// <summary>Converts the parameters of a source to a native window description.</summary>
    /// <param name="parameters">The parameters.</param>
    /// <returns>The description.</returns>
    internal static NativeHwndSourceCreation ToCreation(HwndSourceParameters parameters) => new(
        unchecked((uint)parameters.WindowClassStyle),
        unchecked((uint)parameters.WindowStyle),
        unchecked((uint)parameters.ExtendedWindowStyle),
        parameters.PositionX,
        parameters.PositionY,
        parameters.Width,
        parameters.Height,
        parameters.WindowName ?? string.Empty,
        parameters.ParentWindow.ToInt64(),
        parameters.AdjustSizingForNonClientArea,
        parameters.UsesPerPixelOpacity || parameters.UsesPerPixelTransparency);

    /// <summary>Tells the client once that the window is gone.</summary>
    private void ReportDestroyed()
    {
        if (_destroyedReported)
        {
            return;
        }

        _destroyedReported = true;
        _client.OnWindowDestroyed();
    }

    /// <summary>Reads the size and the scale of the window.</summary>
    private void ReadClientState()
    {
        if (_backend.Poll(_identity, out var state) == 0)
        {
            _clientWidth = (int)state.Width;
            _clientHeight = (int)state.Height;
        }

        _scale = ReadScale();
    }

    /// <summary>Reads the device pixels per logical unit of the window.</summary>
    /// <returns>The scale, or the last one when the platform does not report it.</returns>
    private double ReadScale() =>
        _backend.GetGeometry(_identity, GeometryVersion, GeometryPacketSize, out var geometry) >= 0 && geometry.Scale > 0 ? geometry.Scale : _scale;

    /// <summary>Releases the graphics processor surface.</summary>
    private void ReleaseGpu()
    {
        _gpuSurface?.Dispose();
        _gpuSurface = null;
    }

    /// <summary>Hands the waiting ordered input to the dispatcher of the root visual.</summary>
    private void DrainInput()
    {
        var dispatcher = InputDispatcher();
        while (!_disposed && _identity != 0 && _backend.NextEvent(_identity, InputVersion, InputPacketSize, out var input) == 1)
        {
            if (dispatcher is null)
            {
                continue;
            }

            DispatchInput(dispatcher, input);
        }
    }

    /// <summary>Gets the input dispatcher of the root visual that is presented, and makes a new one when the root changed.</summary>
    /// <returns>The dispatcher, or null when the source has no root element.</returns>
    private WindowInputDispatcher? InputDispatcher()
    {
        var root = _client.RootVisual as UIElement;
        if (ReferenceEquals(root, _inputRoot))
        {
            return _input;
        }

        _inputRoot = root;
        _input = null;
        if (root is not null)
        {
            var dispatcher = new WindowInputDispatcher(root);
            dispatcher.ResetNativeTextInput = ResetNativeTextInput;
            _input = dispatcher;
        }

        return _input;
    }

    /// <summary>Routes one ordered native event.</summary>
    /// <param name="dispatcher">The dispatcher of the root visual.</param>
    /// <param name="input">The event.</param>
    private void DispatchInput(WindowInputDispatcher dispatcher, NativeWindowEvent input)
    {
        if (input.Category == KeyboardCategory)
        {
            dispatcher.Dispatch(new NativeInputEvent
            {
                Version = input.Version,
                Kind = input.Kind,
                Key = input.Key,
                Scalar = input.Scalar,
                Modifiers = input.Modifiers,
                Repeat = input.Repeat,
            });
        }
        else if (input.Category == WheelCategory)
        {
            dispatcher.DispatchWheel(new NativeWheelEvent
            {
                Version = input.Version,
                X = (float)(input.X / _scale),
                Y = (float)(input.Y / _scale),
                Horizontal = input.Horizontal,
                Vertical = input.Vertical,
                Modifiers = input.Modifiers,
            });
        }
        else if (input.Category == PointerCategory)
        {
            DispatchPointer(dispatcher, input);
        }
    }

    /// <summary>Routes a mouse event.</summary>
    /// <param name="dispatcher">The dispatcher of the root visual.</param>
    /// <param name="input">The pointer event.</param>
    private void DispatchPointer(WindowInputDispatcher dispatcher, NativeWindowEvent input)
    {
        var position = new Point(input.X / _scale, input.Y / _scale);
        var button = PointerButtonMapping.TryMap(input.Button, out var mapped) ? mapped : MouseButton.Left;
        var kind = checked((int)input.Kind);
        if (kind == PointerMoved)
        {
            dispatcher.PointerMoved(position);
        }
        else if (kind == PointerButtonPressed)
        {
            dispatcher.PointerPressed(position, button);
        }
        else if (kind == PointerButtonReleased)
        {
            dispatcher.PointerReleased(position, button);
        }
        else if (kind == PointerExited)
        {
            dispatcher.PointerExited();
        }
        else if (kind == PointerCanceled)
        {
            dispatcher.PointerCanceled();
        }
    }

    /// <summary>Lays out and draws one frame, and hands it to the window.</summary>
    private void Present()
    {
        var width = _clientWidth;
        var height = _clientHeight;
        if (width <= 0 || height <= 0 || _client.RootVisual is not { } root)
        {
            return;
        }

        (root as UIElement)?.UpdateLayout();
        if (_bitmap is null || _bitmap.Width != width || _bitmap.Height != height)
        {
            ReleaseBitmap();
            _bitmap = new(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
            _bitmapCanvas = new(_bitmap);
        }

        if (!TryRenderOnGpu(root, _bitmap))
        {
            var canvas = _bitmapCanvas ??= new(_bitmap);
            RenderFrame(root, canvas);
            canvas.Flush();
        }

        _ = _backend.Present(_identity, _bitmap.GetPixels(), (ulong)width * (ulong)height, (uint)width, (uint)height);
    }

    /// <summary>Disposes the frame bitmap and its canvas.</summary>
    private void ReleaseBitmap()
    {
        _bitmapCanvas?.Dispose();
        _bitmapCanvas = null;
        _bitmap?.Dispose();
        _bitmap = null;
    }

    /// <summary>Draws the root visual on a canvas.</summary>
    /// <param name="root">The root visual.</param>
    /// <param name="canvas">The canvas of the frame.</param>
    private void RenderFrame(Visual root, SKCanvas canvas)
    {
        var saved = canvas.Save();
        try
        {
            canvas.Clear(_background);
            canvas.Scale((float)_scale);
            _renderer.Render(root, canvas);
        }
        finally
        {
            canvas.RestoreToCount(saved);
        }
    }

    /// <summary>Draws the frame on the graphics processor and reads it back into the bitmap.</summary>
    /// <param name="root">The root visual.</param>
    /// <param name="target">The bitmap that receives the pixels.</param>
    /// <returns>Whether the graphics processor drew the frame.</returns>
    private bool TryRenderOnGpu(Visual root, SKBitmap target)
    {
        if (_softwareOnly || _gpuRendering is not { IsEnabled: true } rendering)
        {
            return false;
        }

        _gpu ??= rendering.ForCurrentThread();
        if (_gpu is not { } gpu)
        {
            return false;
        }

        if (_gpuSurface is null || _gpuSurface.Canvas.DeviceClipBounds.Size != target.Info.Size)
        {
            ReleaseGpu();
            try
            {
                _gpuSurface = gpu.CreateSurface(target.Width, target.Height);
            }
            catch (ArgumentNullException)
            {
                // The device cannot allocate this size; the frame is drawn on the processor.
                _gpu = null;
                return false;
            }
        }

        var canvas = _gpuSurface.Canvas;
        RenderFrame(root, canvas);
        canvas.Flush();
        gpu.Context.Flush();
        return _gpuSurface.ReadPixels(target.Info, target.GetPixels(), target.RowBytes, 0, 0);
    }
}

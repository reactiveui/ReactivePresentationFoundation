// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Rust;

/// <summary>Provides rust wpf window behavior.</summary>
public sealed class RustWpfWindow : IWindowHost
{
    /// <summary>The native pointer button press event kind.</summary>
    private const int PointerButtonPressed = 4;

    /// <summary>The native pointer motion event kind.</summary>
    private const int PointerMoved = 3;

    /// <summary>The native pointer button release event kind.</summary>
    private const int PointerButtonReleased = 5;

    /// <summary>The window dimension used when a requested size is not finite.</summary>
    private const int DefaultWindowDimension = 640;

    /// <summary>The largest dimension supported by the native window host.</summary>
    private const int MaximumWindowDimension = 8192;

    /// <summary>The version-one keyboard packet size in bytes.</summary>
    private const uint InputPacketSize = 24;

    /// <summary>Stores the window.</summary>
    private readonly Window _window;

    /// <summary>Routes keyboard and focus input.</summary>
    private readonly WindowInputDispatcher _input;

    /// <summary>Stores the owner thread.</summary>
    private readonly int _ownerThread = Environment.CurrentManagedThreadId;

    /// <summary>Stores the renderer.</summary>
    private readonly SkiaVisualRenderer _renderer = new();

    /// <summary>Stores the handle.</summary>
    private ulong _handle;

    /// <summary>Stores the bitmap.</summary>
    private SKBitmap? _bitmap;

    /// <summary>Stores the pressed button.</summary>
    private ButtonBase? _pressedButton;

    /// <summary>Stores the disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="RustWpfWindow"/> class.</summary>
    /// <param name="window">The window value.</param>
    public RustWpfWindow(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        _window = window;
        _input = new(window);
    }

    /// <summary>Gets the is open.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>Gets the presented frames.</summary>
    public long PresentedFrames { get; private set; }

    /// <summary>Gets or sets the topmost.</summary>
    public bool Topmost
    {
        get => field;
        set
        {
            VerifyAccess();
            field = value;
            ApplyTopmost(value);
        }
    }

    /// <summary>Performs the show operation.</summary>
    public void Show()
    {
        VerifyAccess();
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        if (IsOpen)
        {
            return;
        }

        if (OperatingSystem.IsMacOS() && NativeMethods.IsMainThread() == 0)
        {
            throw new InvalidOperationException("macOS presentation requires the process main thread.");
        }

        var title = Encoding.UTF8.GetBytes(_window.Title ?? string.Empty);
        _handle = NativeMethods.Create(title, checked((uint)title.Length), Dimension(_window.Width), Dimension(_window.Height));
        if (_handle == 0)
        {
            throw new InvalidOperationException("The native window could not be created.");
        }

        IsOpen = true;
        ApplyApplicationIcon();
        Topmost = _window.Topmost;
        Pump();
    }

    /// <summary>Performs the pump operation.</summary>
    public void Pump()
    {
        VerifyAccess();
        if (!IsOpen)
        {
            return;
        }

        if (NativeMethods.Poll(_handle, out var state) != 0 || state.Open == 0)
        {
            IsOpen = false;
            return;
        }

        _window.SetClientSize(new(state.Width, state.Height));
        if (NativeMethods.IsActive(_handle) == 0)
        {
            _input.Deactivate();
        }

        DrainKeyboardInput();

        DrainPointerInput();
        DrainWheelInput();

        Present(state.Width, state.Height);
    }

    /// <summary>Performs the invalidate operation.</summary>
    public void Invalidate()
    {
        VerifyAccess();
    }

    /// <summary>Performs the dispose operation.</summary>
    public void Dispose()
    {
        VerifyAccess();
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        IsOpen = false;
        _input.Deactivate();
        if (_handle != 0)
        {
            var handle = _handle;
            _handle = 0;
            _ = NativeMethods.Close(handle);
        }

        _bitmap?.Dispose();
        _bitmap = null;
    }

    /// <summary>Performs the dimension operation.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The operation result.</returns>
    private static uint Dimension(double value) => checked((uint)Math.Clamp(double.IsFinite(value) ? value : DefaultWindowDimension, 1, MaximumWindowDimension));

    /// <summary>Performs the hit test button operation.</summary>
    /// <param name="visual">The visual value.</param>
    /// <param name="position">The position value.</param>
    /// <returns>The operation result.</returns>
    private static ButtonBase? HitTestButton(Visual visual, Point position)
    {
        var hit = VisualHitTester.HitTest(visual, position);
        ButtonBase? target = null;
        for (var current = hit; current is not null; current = current.VisualParent)
        {
            if (current is UIElement { IsEnabled: false })
            {
                return null;
            }

            if (current is ButtonBase button && target is null)
            {
                target = button;
            }
        }

        return target;
    }

    /// <summary>Uses the window application's apphost icon during DLL-based execution.</summary>
    private void ApplyApplicationIcon()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var executable = Path.ChangeExtension(_window.GetType().Assembly.Location, ".exe");
        if (!File.Exists(executable))
        {
            return;
        }

        var bytes = Encoding.UTF8.GetBytes(executable);
        if (NativeMethods.SetIconPath(_handle, bytes, checked((uint)bytes.Length)) == 0)
        {
            return;
        }

        throw new InvalidOperationException("The application icon could not be loaded from its executable.");
    }

    /// <summary>Drains keyboard packets and reports rejected ABI requests.</summary>
    private void DrainKeyboardInput()
    {
        int status;
        while ((status = NativeMethods.NextInput(_handle, 1, InputPacketSize, out var input)) == 1)
        {
            _input.Dispatch(input);
        }

        if (status >= 0)
        {
            return;
        }

        throw new InvalidOperationException("The native keyboard ABI rejected the poll request.");
    }

    /// <summary>Preserves ordered pointer button transitions and routes focus.</summary>
    private void DrainPointerInput()
    {
        while (NativeMethods.NextPointer(_handle, out var pointer) == 1)
        {
            if (pointer.Kind == PointerMoved)
            {
                _input.PointerMoved(new(pointer.X, pointer.Y));
                continue;
            }

            if (pointer.Button != 1)
            {
                continue;
            }

            var target = HitTestButton(_window, new(pointer.X, pointer.Y));
            if (pointer.Kind == PointerButtonPressed)
            {
                _input.PointerPressed(new(pointer.X, pointer.Y));
                _pressedButton = target;
            }
            else if (pointer.Kind == PointerButtonReleased)
            {
                _input.PointerReleased(new(pointer.X, pointer.Y));
                var pressed = _pressedButton;
                _pressedButton = null;
                if (pressed is not null && ReferenceEquals(pressed, target))
                {
                    pressed.RaiseEvent(new(ButtonBase.ClickEvent));
                }
            }
        }
    }

    /// <summary>Applies the topmost state to an existing native window.</summary>
    /// <param name="value">Whether the window should stay above other windows.</param>
    private void ApplyTopmost(bool value)
    {
        if (_handle == 0 || NativeMethods.SetTopmost(_handle, value ? 1U : 0U) == 0)
        {
            return;
        }

        throw new InvalidOperationException("The native window rejected its topmost state.");
    }

    /// <summary>Performs the present operation.</summary>
    /// <param name="width">The width value.</param>
    /// <param name="height">The height value.</param>
    private void Present(uint width, uint height)
    {
        if (_bitmap is null || _bitmap.Width != width || _bitmap.Height != height)
        {
            _bitmap?.Dispose();
            _bitmap = new(checked((int)width), checked((int)height), SKColorType.Bgra8888, SKAlphaType.Opaque);
        }

        _window.UpdateLayout();
        using var canvas = new SKCanvas(_bitmap);
        canvas.Clear(SKColors.Transparent);
        _renderer.Render(_window, canvas);
        canvas.Flush();
        if (NativeMethods.Present(_handle, _bitmap.GetPixels(), (ulong)width * height, width, height) != 0)
        {
            throw new InvalidOperationException("The native window rejected the rendered frame.");
        }

        PresentedFrames++;
    }

    /// <summary>Performs the verify access operation.</summary>
    private void VerifyAccess()
    {
        if (_ownerThread == Environment.CurrentManagedThreadId)
        {
            return;
        }

        throw new InvalidOperationException("The native window must be used on its creating thread.");
    }

    /// <summary>Routes wheel packets on the existing window UI sequencer.</summary>
    private void DrainWheelInput()
    {
        const uint WheelPacketSize = 24;
        int result;
        while ((result = NativeMethods.NextWheel(_handle, 1, WheelPacketSize, out var wheel)) == 1)
        {
            _input.DispatchWheel(wheel);
        }

        if (result == 0)
        {
            return;
        }

        throw new InvalidOperationException("The native wheel ABI rejected the poll request.");
    }
}

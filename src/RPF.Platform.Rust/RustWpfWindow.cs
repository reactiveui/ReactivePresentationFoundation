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

    /// <summary>The version-one ordered input packet size in bytes.</summary>
    private const uint EventPacketSize = 48;

    /// <summary>The ordered keyboard packet category.</summary>
    private const uint KeyboardCategory = 1;

    /// <summary>The ordered pointer packet category.</summary>
    private const uint PointerCategory = 2;

    /// <summary>The ordered wheel packet category.</summary>
    private const uint WheelCategory = 3;

    /// <summary>The native input overflow result.</summary>
    private const int InputQueueOverflow = -3;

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

        DrainOrderedInput();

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

    /// <summary>Routes captured keyboard, pointer and wheel packets in arrival order.</summary>
    private void DrainOrderedInput()
    {
        int status;
        while ((status = NativeMethods.NextEvent(_handle, 1, EventPacketSize, out var input)) == 1)
        {
            switch (input.Category)
            {
                case KeyboardCategory:
                    {
                        var packet = new NativeInputEvent
                        {
                            Version = input.Version,
                            Kind = input.Kind,
                            Key = input.Key,
                            Scalar = input.Scalar,
                            Modifiers = input.Modifiers,
                            Repeat = input.Repeat,
                        };
                        _input.Dispatch(packet);
                        break;
                    }

                case PointerCategory:
                    {
                        var packet = new NativePointerEvent
                        {
                            Kind = checked((int)input.Kind),
                            X = input.X,
                            Y = input.Y,
                            Button = input.Button,
                        };
                        DispatchPointer(packet);
                        break;
                    }

                case WheelCategory:
                    {
                        var packet = new NativeWheelEvent
                        {
                            Version = input.Version,
                            X = input.X,
                            Y = input.Y,
                            Horizontal = input.Horizontal,
                            Vertical = input.Vertical,
                            Modifiers = input.Modifiers,
                        };
                        _input.DispatchWheel(packet);
                        break;
                    }

                default:
                    throw new InvalidOperationException("The native input ABI returned an unknown event category.");
            }
        }

        if (status >= 0)
        {
            return;
        }

        throw new InvalidOperationException(status == InputQueueOverflow
            ? "The native input queue overflowed; pending input was discarded."
            : "The native ordered input ABI rejected the poll request.");
    }

    /// <summary>Preserves ordered pointer button transitions and routes focus.</summary>
    /// <param name="pointer">The captured pointer transition.</param>
    private void DispatchPointer(NativePointerEvent pointer)
    {
        if (pointer.Kind == PointerMoved)
        {
            _input.PointerMoved(new(pointer.X, pointer.Y));
            return;
        }

        if (pointer.Button != 1)
        {
            return;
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
}

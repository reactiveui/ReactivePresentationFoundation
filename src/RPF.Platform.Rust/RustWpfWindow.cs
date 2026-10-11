// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Rust;

/// <summary>Provides rust wpf window behavior.</summary>
public sealed class RustWpfWindow : IWindowHost
{
    /// <summary>The native pointer button press event kind.</summary>
    private const int PointerButtonPressed = 4;

    /// <summary>The native pointer button release event kind.</summary>
    private const int PointerButtonReleased = 5;

    /// <summary>The window dimension used when a requested size is not finite.</summary>
    private const int DefaultWindowDimension = 640;

    /// <summary>The largest dimension supported by the native window host.</summary>
    private const int MaximumWindowDimension = 8192;

    /// <summary>Stores the window.</summary>
    private readonly Window _window;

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
            _window.Close();
            return;
        }

        _window.SetClientSize(new(state.Width, state.Height));
        while (NativeMethods.NextPointer(_handle, out var pointer) == 1)
        {
            if (pointer.Button != 1)
            {
                continue;
            }

            var target = HitTestButton(_window, new(pointer.X, pointer.Y));
            if (pointer.Kind == PointerButtonPressed)
            {
                _pressedButton = target;
            }
            else if (pointer.Kind == PointerButtonReleased)
            {
                var pressed = _pressedButton;
                _pressedButton = null;
                if (pressed is not null && ReferenceEquals(pressed, target))
                {
                    pressed.RaiseEvent(new(ButtonBase.ClickEvent));
                }
            }
        }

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
        for (var current = hit; current is not null; current = current.VisualParent)
        {
            if (current is ButtonBase button)
            {
                return button;
            }
        }

        return null;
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

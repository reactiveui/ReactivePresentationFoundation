using RPF.Presentation;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace RPF.Platform.Rust;

public sealed class RustWpfWindow : IWindowHost
{
    private readonly Window _window;
    private readonly int _ownerThread = Environment.CurrentManagedThreadId;
    private readonly SkiaVisualRenderer _renderer = new();
    private ulong _handle;
    private SKBitmap? _bitmap;
    private ButtonBase? _pressedButton;
    private bool _topmost;
    private int _disposed;

    public RustWpfWindow(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        _window = window;
    }

    public bool IsOpen { get; private set; }

    public long PresentedFrames { get; private set; }

    public bool Topmost
    {
        get => _topmost;
        set
        {
            VerifyAccess();
            _topmost = value;
            if (_handle != 0 && NativeMethods.SetTopmost(_handle, value ? 1u : 0u) != 0)
            {
                throw new InvalidOperationException("The native window rejected its topmost state.");
            }
        }
    }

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

        _window.SetClientSize(new Size(state.Width, state.Height));
        while (NativeMethods.NextPointer(_handle, out var pointer) == 1)
        {
            if (pointer.Button != 1)
            {
                continue;
            }

            var target = HitTestButton(_window, new Point(pointer.X, pointer.Y));
            if (pointer.Kind == 4)
            {
                _pressedButton = target;
            }
            else if (pointer.Kind == 5)
            {
                var pressed = _pressedButton;
                _pressedButton = null;
                if (pressed is not null && ReferenceEquals(pressed, target))
                {
                    pressed.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                }
            }
        }

        Present(state.Width, state.Height);
    }

    public void Invalidate()
    {
        VerifyAccess();
    }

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

    private static uint Dimension(double value) => checked((uint)Math.Clamp(double.IsFinite(value) ? value : 640, 1, 8192));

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
    private void Present(uint width, uint height)
    {
        if (_bitmap is null || _bitmap.Width != width || _bitmap.Height != height)
        {
            _bitmap?.Dispose();
            _bitmap = new SKBitmap(checked((int)width), checked((int)height), SKColorType.Bgra8888, SKAlphaType.Opaque);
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

    private void VerifyAccess()
    {
        if (_ownerThread != Environment.CurrentManagedThreadId)
        {
            throw new InvalidOperationException("The native window must be used on its creating thread.");
        }
    }
}


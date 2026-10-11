namespace RPF.Platform.Rust;

internal sealed class RustWpfWindow : IDisposable
{
    private readonly Window _window;
    private readonly IPortableWindowActivationServiceRegistrar _registrar;
    private readonly IPortablePresentationSourceHost _source;
    private readonly SkiaVisualRenderer _renderer = new();
    private readonly Thread _thread = Thread.CurrentThread;
    private ulong _native;
    private bool _disposed;
    private float _mouseX = -1;
    private float _mouseY = -1;
    private uint _leftButton;

    internal RustWpfWindow(Window window, IPortableWindowActivationServiceRegistrar registrar)
    {
        _window = window;
        _registrar = registrar;
        _source = PortablePresentationSourceHost.Create();
    }

    internal nint Handle => _source.Handle;

    internal void Show()
    {
        VerifyAccess();
        if (_native != 0)
        {
            return;
        }

        var width = Dimension(_window.Width, 640);
        var height = Dimension(_window.Height, 480);
        var title = Encoding.UTF8.GetBytes(_window.Title);
        _native = NativeMethods.Create(title, (uint)title.Length, width, height);
        if (_native == 0)
        {
            throw new InvalidOperationException("Rust could not create the native window.");
        }

        _source.SetClientSize(width, height);
        SetTopmost(_window.Topmost);
        _source.RootVisual = _window;
        _window.UpdateLayout();
    }

    internal void Run()
    {
        VerifyAccess();
        while (!_disposed && _native != 0)
        {
            if (NativeMethods.Poll(_native, out var state) != 0)
            {
                throw new InvalidOperationException("Rust window polling failed.");
            }

            if (state.Open == 0)
            {
                _registrar.TryCloseWindow(_window, out _);
                break;
            }

            _source.SetClientSize(state.Width, state.Height);
            _registrar.TryFlushDispatcherOperations(_window, "Render", TimeSpan.FromMilliseconds(20));
            _window.UpdateLayout();
            var hadEvents = false;
            while (NativeMethods.NextPointer(_native, out var pointer) == 1)
            {
                hadEvents = true;
                _registrar.TryProcessPresentationSourceInputEvent(_source,
                    new PortableWindowInputEvent(pointer.Kind, x: pointer.X, y: pointer.Y, button: (int)pointer.Button));
                if (_disposed)
                {
                    break;
                }
            }

            if (!hadEvents && (state.MouseX != _mouseX || state.MouseY != _mouseY))
            {
                _registrar.TryProcessPresentationSourceInputEvent(_source, new PortableWindowInputEvent(3, x: state.MouseX, y: state.MouseY));
            }

            if (!hadEvents && state.LeftButton != _leftButton)
            {
                _registrar.TryProcessPresentationSourceInputEvent(_source,
                    new PortableWindowInputEvent(state.LeftButton != 0 ? 4 : 5, x: state.MouseX, y: state.MouseY, button: 1));
            }

            _mouseX = state.MouseX;
            _mouseY = state.MouseY;
            _leftButton = state.LeftButton;

            if (_disposed)
            {
                break;
            }

            Render(state.Width, state.Height);
            Thread.Sleep(16);
        }
    }

    internal void SetTopmost(bool value)
    {
        VerifyAccess();
        if (_native != 0 && NativeMethods.SetTopmost(_native, value ? 1u : 0u) != 0)
        {
            throw new InvalidOperationException("Rust window topmost update failed.");
        }
    }

    public void Dispose()
    {
        VerifyAccess();
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_native != 0)
        {
            var result = NativeMethods.Close(_native);
            _native = 0;
            if (result != 0)
            {
                throw new InvalidOperationException("Rust window disposal failed.");
            }
        }

        _source.Dispose();
    }

    private void Render(uint width, uint height)
    {
        if (width == 0 || height == 0 || (ulong)width * height > 16_777_216)
        {
            return;
        }

        using var bitmap = new SKBitmap(new SKImageInfo((int)width, (int)height, SKColorType.Bgra8888, SKAlphaType.Opaque));
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        _renderer.Render(_window, canvas);
        if (NativeMethods.Present(_native, bitmap.GetPixels(), (ulong)width * height, width, height) != 0)
        {
            throw new InvalidOperationException("Rust framebuffer presentation failed.");
        }
    }

    private void VerifyAccess()
    {
        if (!ReferenceEquals(_thread, Thread.CurrentThread))
        {
            throw new InvalidOperationException("Native WPF windows require their creating thread.");
        }
    }

    private static uint Dimension(double value, uint fallback) =>
        double.IsFinite(value) && value > 0 && value <= 8192 ? (uint)Math.Ceiling(value) : fallback;
}

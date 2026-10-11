// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Presentation;

/// <summary>Owns a browser view independently of transient visual-tree attachment.</summary>
internal sealed partial class BrowserFrontend : IDisposable
{
    /// <summary>The highest DOM mouse button supported by the pointer contract.</summary>
    private const uint MaximumPointerButton = 4;

    /// <summary>Stores the WPF event and drawing target.</summary>
    private readonly WebBrowser _owner;

    /// <summary>Stores the independently owned backend.</summary>
    private IBrowserBackend? _backend;

    /// <summary>Stores the most recent logical viewport.</summary>
    private Size _size;

    /// <summary>Stores the device scale.</summary>
    private double _scale = 1;

    /// <summary>Identifies the latest requested navigation.</summary>
    private long _navigationGeneration;

    /// <summary>Stores disposal state.</summary>
    private int _disposed;

    /// <summary>The buttons held by this view's current pointer gesture.</summary>
    private uint _pressedPointerButtons;

    /// <summary>Initializes a new instance of the <see cref="BrowserFrontend"/> class.</summary>
    /// <param name="owner">The WPF browser.</param>
    internal BrowserFrontend(WebBrowser owner)
    {
        _owner = owner;
        owner.Focusable = true;
    }

    /// <summary>Gets the browser that owns this view.</summary>
    internal WebBrowser Owner => _owner;

    /// <summary>Gets whether the view has been released.</summary>
    internal bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>Gets the window retained across temporary detachment.</summary>
    internal Window? OwnerWindow { get; private set; }

    /// <summary>Gets the optional initialized runtime without retaining backend view state.</summary>
    internal IBrowserRuntimeLifetime? RuntimeLifetime { get; private set; }

    /// <summary>Gets the committed source.</summary>
    internal Uri? Source
    {
        get
        {
            Verify();
            return _backend?.Source;
        }
    }

    /// <summary>Gets whether history permits going back.</summary>
    internal bool CanGoBack
    {
        get
        {
            Verify();
            return _backend?.CanGoBack ?? false;
        }
    }

    /// <summary>Gets whether history permits going forward.</summary>
    internal bool CanGoForward
    {
        get
        {
            Verify();
            return _backend?.CanGoForward ?? false;
        }
    }

    /// <summary>Gets the backend's document object.</summary>
    internal object? Document => GetBackend().Document;

    /// <summary>Gets or sets the backend's scripting host object.</summary>
    internal object? ObjectForScripting
    {
        get => GetBackend().ObjectForScripting;
        set => GetBackend().ObjectForScripting = value;
    }

    /// <summary>Gets the cached browser frame.</summary>
    internal ImageSource? Frame
    {
        get
        {
            Verify();
            return _backend?.Frame;
        }
    }

    /// <summary>Releases the view only at explicit owner lifetime completion.</summary>
    public void Dispose()
    {
        VerifyNotPresentingDialog();
        _owner.VerifyAccess();
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        List<Exception>? failures = null;
        try
        {
            _owner.Focusable = false;
        }
        catch (Exception exception)
        {
            failures = [exception];
        }

        BrowserRuntimeRegistry.For(_owner.Dispatcher).Unregister(this);
        if (_backend is { } backend)
        {
            _backend = null;
            try
            {
                backend.Navigating -= OnNavigating;
                backend.Navigated -= OnNavigated;
                backend.LoadCompleted -= OnLoadCompleted;
                backend.FrameChanged -= OnFrameChanged;
            }
            catch (Exception exception)
            {
                (failures ??= []).Add(exception);
            }

            try
            {
                backend.Dispose();
            }
            catch (Exception exception)
            {
                BrowserRuntimeRegistry.For(_owner.Dispatcher).ReportDisposalFailure(RuntimeLifetime);
                (failures ??= []).Add(exception);
            }
        }

        if (failures is null)
        {
            return;
        }

        BrowserRuntimeRegistry.For(_owner.Dispatcher).RecordCleanupFailures(failures);
    }

    /// <summary>Captures an actual attached window without clearing detached ownership.</summary>
    internal void CaptureOwnerWindow()
    {
        for (Visual? visual = _owner; visual is not null; visual = visual.ParentVisual)
        {
            if (visual is Window window)
            {
                OwnerWindow = window;
                return;
            }
        }
    }

    /// <summary>Attaches a backend before this frontend initializes an engine.</summary>
    /// <param name="backend">The independently owned backend.</param>
    internal void Attach(IBrowserBackend backend)
    {
        ArgumentNullException.ThrowIfNull(backend);
        Verify();
        if (_backend is not null)
        {
            throw new InvalidOperationException("This browser already owns a backend.");
        }

        if (_size.Width > 0 && _size.Height > 0)
        {
            backend.Resize(_size, _scale);
        }

        backend.SetFocus(_owner.IsKeyboardFocused);
        _backend = backend;
        RuntimeLifetime = (backend as IBrowserRuntimeLifetimeProvider)?.RuntimeLifetime;
        backend.Navigating += OnNavigating;
        backend.Navigated += OnNavigated;
        backend.LoadCompleted += OnLoadCompleted;
        backend.FrameChanged += OnFrameChanged;
        CaptureOwnerWindow();
        BrowserRuntimeRegistry.For(_owner.Dispatcher).Register(this);
    }

    /// <summary>Progresses this backend outside drawing and layout.</summary>
    internal void Pump()
    {
        Verify();
        _backend?.Pump();
    }

    /// <summary>Starts a navigation after allowing cancellation.</summary>
    /// <param name="source">The destination; null navigates to a blank page.</param>
    /// <param name="targetFrameName">The target frame.</param>
    /// <param name="postData">The POST bytes.</param>
    /// <param name="additionalHeaders">The additional headers.</param>
    internal void Navigate(Uri? source, string? targetFrameName = null, byte[]? postData = null, string? additionalHeaders = null)
    {
        Verify();
        var destination = source ?? new Uri("about:blank");
        var backend = GetBackend();
        if (!ApproveNavigation(destination, NavigationMode.New))
        {
            return;
        }

        backend.Navigate(new(destination, targetFrameName, postData, additionalHeaders));
    }

    /// <summary>Loads a stream after allowing cancellation.</summary>
    /// <param name="stream">The readable HTML stream.</param>
    internal void NavigateToStream(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var backend = GetBackend();
        if (!ApproveNavigation(null, NavigationMode.New))
        {
            return;
        }

        backend.NavigateToStream(stream);
    }

    /// <summary>Loads markup after allowing cancellation.</summary>
    /// <param name="text">The HTML markup.</param>
    internal void NavigateToString(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var backend = GetBackend();
        if (!ApproveNavigation(null, NavigationMode.New))
        {
            return;
        }

        backend.NavigateToString(text);
    }

    /// <summary>Goes back in history.</summary>
    internal void GoBack()
    {
        var backend = GetBackend();
        if (!backend.CanGoBack)
        {
            throw new InvalidOperationException("No previous history entry exists.");
        }

        if (!ApproveNavigation(null, NavigationMode.Back))
        {
            return;
        }

        backend.GoBack();
    }

    /// <summary>Goes forward in history.</summary>
    internal void GoForward()
    {
        var backend = GetBackend();
        if (!backend.CanGoForward)
        {
            throw new InvalidOperationException("No following history entry exists.");
        }

        if (!ApproveNavigation(null, NavigationMode.Forward))
        {
            return;
        }

        backend.GoForward();
    }

    /// <summary>Reloads the current document.</summary>
    /// <param name="noCache">Whether to bypass the cache.</param>
    internal void Refresh(bool noCache)
    {
        var backend = GetBackend();
        if (!ApproveNavigation(backend.Source, NavigationMode.Refresh))
        {
            return;
        }

        backend.Refresh(noCache);
    }

    /// <summary>Invokes an engine script function.</summary>
    /// <param name="name">The function name.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The script result.</returns>
    internal object? InvokeScript(string name, object[] arguments)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(arguments);
        return GetBackend().InvokeScript(name, arguments);
    }

    /// <summary>Draws the cached frame without progressing the native engine.</summary>
    /// <param name="context">The drawing target.</param>
    internal void Render(DrawingContext context)
    {
        Verify();
        if (_backend?.Frame is not { } frame)
        {
            return;
        }

        var bounds = new Rect(0, 0, _owner.ActualWidth, _owner.ActualHeight);
        context.PushClip(bounds);
        context.DrawImage(frame, bounds);
        context.Pop();
    }

    /// <summary>Updates the logical viewport.</summary>
    /// <param name="size">The arranged size.</param>
    internal void Resize(Size size)
    {
        VerifyNotPresentingDialog();
        _owner.VerifyAccess();
        if (IsDisposed)
        {
            return;
        }

        CaptureOwnerWindow();
        if (size.Width <= 0 || size.Height <= 0)
        {
            return;
        }

        _size = size;
        GetOptionalBackend(true)?.Resize(size, _scale);
    }

    /// <summary>Updates the device scale.</summary>
    /// <param name="scale">The pixels per logical pixel.</param>
    internal void SetDeviceScale(double scale)
    {
        if (!double.IsFinite(scale) || scale <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(scale));
        }

        Verify();
        _scale = scale;
        if (_size.Width <= 0 || _size.Height <= 0)
        {
            return;
        }

        GetOptionalBackend()?.Resize(_size, scale);
    }

    /// <summary>Updates engine focus.</summary>
    /// <param name="focused">Whether the view has focus.</param>
    internal void SetFocus(bool focused)
    {
        _owner.VerifyAccess();
        if (IsDisposed)
        {
            return;
        }

        _backend?.SetFocus(focused);
    }

    /// <summary>Forwards pointer input.</summary>
    /// <param name="action">The pointer transition.</param>
    /// <param name="position">The local logical position.</param>
    internal void SendPointer(BrowserPointerAction action, Point position) => SendPointer(new(action, position, Keyboard.Modifiers));

    /// <summary>Forwards a complete pointer packet without altering its button or modifiers.</summary>
    /// <param name="input">The view-relative packet.</param>
    internal void SendPointer(in BrowserPointerEvent input)
    {
        _owner.VerifyAccess();
        var backend = IsDisposed ? null : _backend;
        if (backend is null || (input.Action == BrowserPointerAction.Canceled && _pressedPointerButtons == 0))
        {
            return;
        }

        if (input.Action is BrowserPointerAction.Pressed or BrowserPointerAction.Released)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)input.Button, MaximumPointerButton, nameof(input));
            var button = 1U << input.Button;
            _pressedPointerButtons = input.Action == BrowserPointerAction.Pressed
                ? _pressedPointerButtons | button
                : _pressedPointerButtons & ~button;
        }
        else if (input.Action == BrowserPointerAction.Canceled)
        {
            _pressedPointerButtons = 0;
        }

        backend.SendPointer(input);
    }

    /// <summary>Forwards keyboard input.</summary>
    /// <param name="args">The key event.</param>
    /// <param name="pressed">Whether the key is pressed.</param>
    /// <returns>Whether the engine accepted the input.</returns>
    internal bool SendKey(KeyEventArgs args, bool pressed)
    {
        if (args.Key == Key.Tab && (args.Modifiers & ModifierKeys.Control) != 0)
        {
            return false;
        }

        return GetOptionalBackend()?.SendKey(new(args.Key, args.Modifiers, pressed, args.IsRepeat)) ?? false;
    }

    /// <summary>Forwards committed text.</summary>
    /// <param name="text">The committed text.</param>
    /// <returns>Whether the engine accepted the input.</returns>
    internal bool SendText(string text) => GetOptionalBackend()?.SendText(text) ?? false;

    /// <summary>Forwards wheel input.</summary>
    /// <param name="args">The wheel packet.</param>
    /// <returns>Whether the engine accepted the input.</returns>
    internal bool SendWheel(MouseWheelEventArgs args) => GetOptionalBackend()?.SendWheel(new(args.GetPosition(_owner), args.Delta, args.IsHorizontal, Keyboard.Modifiers)) ?? false;

    /// <summary>Lets the ordinary routed key path deliver portable keyboard input.</summary>
    /// <returns>Whether the native message was handled.</returns>
    internal bool TranslateAccelerator()
    {
        Verify();
        return false;
    }

    /// <summary>Checks thread affinity and owner lifetime.</summary>
    private void Verify()
    {
        VerifyNotPresentingDialog();
        _owner.VerifyAccess();
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, _owner);
    }

    /// <summary>Obtains a configured backend when one is available.</summary>
    /// <param name="create">Whether to create a configured backend when none is attached.</param>
    /// <returns>The attached view or null.</returns>
    private IBrowserBackend? GetOptionalBackend(bool create = false)
    {
        Verify();
        if (create && _backend is null && PresentationRuntime.BrowserBackendFactory is { } factory)
        {
            var backend = factory.CreateBackend();
            try
            {
                Attach(backend);
            }
            catch
            {
                backend.Dispose();
                throw;
            }
        }

        return _backend;
    }

    /// <summary>Obtains the engine required for a browser operation.</summary>
    /// <returns>The attached view.</returns>
    private IBrowserBackend GetBackend() => GetOptionalBackend(true) ?? throw new InvalidOperationException("Configure PresentationRuntime.BrowserBackendFactory before navigating a WebBrowser.");

    /// <summary>Allows only the latest live navigation to reach the backend.</summary>
    /// <param name="uri">The proposed destination.</param>
    /// <param name="mode">The history operation.</param>
    /// <returns>Whether this request remains approved.</returns>
    private bool ApproveNavigation(Uri? uri, NavigationMode mode)
    {
        var generation = ++_navigationGeneration;
        var canceled = _owner.RaiseNavigating(uri, mode);
        return !canceled && !IsDisposed && generation == _navigationGeneration;
    }

    /// <summary>Raises the frontend's cancelable engine-origin navigation.</summary>
    /// <param name="sender">The backend.</param>
    /// <param name="args">The proposed navigation.</param>
    private void OnNavigating(object? sender, BrowserNavigatingEventArgs args)
    {
        Verify();
        args.Cancel |= !ApproveNavigation(args.Uri, args.NavigationMode);
    }

    /// <summary>Raises committed frontend navigation.</summary>
    /// <param name="sender">The backend.</param>
    /// <param name="args">The committed navigation.</param>
    private void OnNavigated(object? sender, BrowserNavigationEventArgs args)
    {
        Verify();
        _owner.RaiseNavigated(args.Uri);
    }

    /// <summary>Raises frontend load completion.</summary>
    /// <param name="sender">The backend.</param>
    /// <param name="args">The loaded document.</param>
    private void OnLoadCompleted(object? sender, BrowserNavigationEventArgs args)
    {
        Verify();
        _owner.RaiseLoadCompleted(args.Uri);
    }

    /// <summary>Requests presentation of the cached frame.</summary>
    /// <param name="sender">The backend.</param>
    /// <param name="args">The change notification.</param>
    private void OnFrameChanged(object? sender, EventArgs args)
    {
        Verify();
        _owner.InvalidateRenderOnly();
    }
}

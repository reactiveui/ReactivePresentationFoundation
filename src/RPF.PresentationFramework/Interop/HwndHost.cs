// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Interop/HwndHost.cs.
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Threading;
using RPF.Presentation;

namespace System.Windows.Interop;

/// <summary>Hosts a native window inside of a WPF element tree.</summary>
public abstract partial class HwndHost : FrameworkElement, IDisposable, IWin32Window, IKeyboardInputSink
{
    /// <summary>Identifies the routed event raised after the display scale of the host changes.</summary>
    public static readonly RoutedEvent DpiChangedEvent = Window.DpiChangedEvent.AddOwner(typeof(HwndHost));

    /// <summary>The hooks that see the messages of the hosted window, or null when there are none.</summary>
    private List<HwndSourceHook>? _hooks;

    /// <summary>The nested keyboard input sites registered with this host.</summary>
    private List<IKeyboardInputSite>? _childSites;

    /// <summary>The keyboard input site of this host.</summary>
    private IKeyboardInputSite? _keyboardInputSite;

    /// <summary>Observes the end of the dispatcher without keeping the host alive.</summary>
    private WeakDispatcherShutdown? _dispatcherShutdown;

    /// <summary>The presentation host that carries the hosted window.</summary>
    private INativeChildWindowHost? _site;

    /// <summary>The handle of the hosted window, or zero.</summary>
    private nint _hwnd;

    /// <summary>The size the hosted window was created with, in device independent units.</summary>
    private Size _desiredSize;

    /// <summary>Records that the window is being built, so building does not re-enter.</summary>
    private bool _isBuildingWindow;

    /// <summary>Records that the host was disposed.</summary>
    private bool _isDisposed;

    /// <summary>Initializes static members of the <see cref="HwndHost"/> class.</summary>
    static HwndHost()
    {
        FocusableProperty.OverrideMetadata(typeof(HwndHost), new FrameworkPropertyMetadata(true));
        EventManager.RegisterClassHandler(typeof(HwndHost), GotFocusEvent, new RoutedEventHandler(OnHostGotFocus));
    }

    /// <summary>Initializes a new instance of the <see cref="HwndHost"/> class.</summary>
    protected HwndHost() => Connect();

    /// <summary>Finalizes an instance of the <see cref="HwndHost"/> class.</summary>
    ~HwndHost() => Dispose(false);

    /// <summary>Gets whether this host builds a native window. Hosts that render without a native window turn this off.</summary>
    internal virtual bool BuildsNativeWindow => true;

    /// <summary>Gets whether the host was disposed.</summary>
    internal bool HostIsDisposed => _isDisposed;

    /// <inheritdoc/>
    IKeyboardInputSite? IKeyboardInputSink.KeyboardInputSite
    {
        get => _keyboardInputSite;
        set => _keyboardInputSite = value;
    }

    /// <summary>Releases the hosted window and the resources of the host.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Adds a hook that sees the messages of the hosted window.</summary>
    /// <param name="hook">The hook.</param>
    internal void AddMessageHook(HwndSourceHook hook) => (_hooks ??= []).Add(hook);

    /// <summary>Removes a hook that saw the messages of the hosted window.</summary>
    /// <param name="hook">The hook.</param>
    internal void RemoveMessageHook(HwndSourceHook hook)
    {
        if (_hooks is null)
        {
            return;
        }

        _ = _hooks.Remove(hook);
        if (_hooks.Count == 0)
        {
            _hooks = null;
        }
    }

    /// <summary>Gets the handle of the hosted window, forgetting it when the window no longer exists.</summary>
    /// <returns>The handle, or zero.</returns>
    internal nint CurrentHandle()
    {
        if (_hwnd != 0 && _site is { } site && !site.IsChildWindow(_hwnd))
        {
            _hwnd = 0;
        }

        return _hwnd;
    }

    /// <summary>Releases the hosted window and the resources of the host.</summary>
    /// <param name="disposing"><see langword="true"/> when called by <see cref="Dispose()"/>; <see langword="false"/> when called by the finalizer.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (_isDisposed)
        {
            return;
        }

        if (disposing)
        {
            if (BuildsNativeWindow)
            {
                VerifyAccess();
            }

            _hooks = null;
            UnsubscribeElementHandlers();
            PresentationSource.RemoveSourceChangedHandler(this, OnSourceChanged);
            ReleaseChildSites();
        }

        _dispatcherShutdown?.Dispose();
        _dispatcherShutdown = null;
        DestroyWindow();
        _isDisposed = true;
    }

    /// <summary>Builds the window that is hosted.</summary>
    /// <param name="hwndParent">The parent window the child window must belong to.</param>
    /// <returns>The handle of the child window.</returns>
    protected abstract HandleRef BuildWindowCore(HandleRef hwndParent);

    /// <summary>Destroys the window that is hosted.</summary>
    /// <param name="hwnd">The handle of the window to destroy.</param>
    protected abstract void DestroyWindowCore(HandleRef hwnd);

    /// <summary>Raises <see cref="DpiChanged"/> and moves the hosted window for the new scale.</summary>
    /// <param name="oldDpi">The scale before the change.</param>
    /// <param name="newDpi">The scale after the change.</param>
    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        RaiseEvent(DpiEventFactory.Create(oldDpi, newDpi, DpiChangedEvent));
        UpdateWindowPos();
    }

    /// <summary>Offers a key release to the accelerator of the host.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnKeyUp(KeyEventArgs e)
    {
        OfferAccelerator(e);
        base.OnKeyUp(e);
    }

    /// <summary>Offers a key press to the accelerator of the host.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        OfferAccelerator(e);
        base.OnKeyDown(e);
    }

    /// <summary>Moves keyboard focus into the hosted window when the element takes focus.</summary>
    /// <param name="sender">The host.</param>
    /// <param name="e">The event data.</param>
    private static void OnHostGotFocus(object sender, RoutedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, sender))
        {
            return;
        }

        var host = (HwndHost)sender;
        if (host._hwnd != 0 && host._site is { } site && !site.ChildHasFocus(host._hwnd))
        {
            _ = site.FocusChild(host._hwnd);
        }
    }

    /// <summary>Lets the accelerator handling of the host see a key event.</summary>
    /// <param name="e">The key event.</param>
    private void OfferAccelerator(KeyEventArgs e)
    {
        var msg = ComponentDispatcher.CurrentKeyboardMessage;
        var handled = ((IKeyboardInputSink)this).TranslateAccelerator(ref msg, Keyboard.Modifiers);
        if (handled)
        {
            e.Handled = true;
        }
    }

    /// <summary>Starts to follow the presentation source of the host and the shutdown of its dispatcher.</summary>
    private void Connect()
    {
        PresentationSource.AddSourceChangedHandler(this, OnSourceChanged);
        _dispatcherShutdown = new(this, Dispatcher);
    }

    /// <summary>Ends the hosting when the dispatcher shuts down.</summary>
    private void OnDispatcherShutdown() => Dispose();

    /// <summary>Observes the shutdown of a dispatcher with a weak reference to the host.</summary>
    private sealed class WeakDispatcherShutdown : WeakReference
    {
        /// <summary>The observed dispatcher.</summary>
        private readonly Dispatcher _dispatcher;

        /// <summary>Initializes a new instance of the <see cref="WeakDispatcherShutdown"/> class.</summary>
        /// <param name="host">The host to end.</param>
        /// <param name="dispatcher">The dispatcher to observe.</param>
        internal WeakDispatcherShutdown(HwndHost host, Dispatcher dispatcher)
            : base(host)
        {
            _dispatcher = dispatcher;
            _dispatcher.ShutdownFinished += OnShutdownFinished;
        }

        /// <summary>Stops observing the dispatcher.</summary>
        internal void Dispose() => _dispatcher.ShutdownFinished -= OnShutdownFinished;

        /// <summary>Ends the host, or stops observing when it is gone.</summary>
        /// <param name="sender">The dispatcher.</param>
        /// <param name="e">The event data.</param>
        private void OnShutdownFinished(object? sender, EventArgs e)
        {
            if (Target is HwndHost host)
            {
                host.OnDispatcherShutdown();
                return;
            }

            Dispose();
        }
    }
}

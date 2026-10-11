// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Interop/ActiveXHost.cs.
using System.Runtime.InteropServices;
using System.Windows.Input;
using RPF.Presentation;

namespace System.Windows.Interop;

/// <summary>
/// Hosts an ActiveX control in the element tree. Only <c>WebBrowser</c> derives from this class in WPF, and its constructor is not public.
/// The members that the analyzers cannot accept under their WPF names are in schema/browser-api.cs.template and forward to this implementation.
/// </summary>
public partial class ActiveXHost : HwndHost
{
    /// <summary>The extent of the host in device independent units when the available extent is infinite.</summary>
    private const double DefaultExtent = 150;

    /// <summary>The message that ActiveX controls exist only on Windows.</summary>
    private const string WindowsOnlyMessage = "ActiveX controls exist only on Windows: no ActiveX control provider is registered on this platform.";

    /// <summary>The class identifier of the hosted control.</summary>
    private readonly Guid _clsid;

    /// <summary>The adapter that the site of the control calls.</summary>
    private OwnerAdapter? _owner;

    /// <summary>The hosted control, or null while the host is passive.</summary>
    private IActiveXControl? _control;

    /// <summary>The position of the control in the client area of the parent window, in device pixels.</summary>
    private ActiveXBounds _bounds;

    /// <summary>The bounding box last reported by layout.</summary>
    private Rect _boundRect;

    /// <summary>The handle of the parent window.</summary>
    private nint _parentHandle;

    /// <summary>The handle of the window of the control.</summary>
    private nint _controlHandle;

    /// <summary>The state of the activation.</summary>
    private ActiveXHostState _state;

    /// <summary>Records that the host was disposed.</summary>
    private bool _isDisposed;

    /// <summary>Records that a transition between states is running.</summary>
    private bool _inTransition;

    /// <summary>Records that the sink of the control is attached.</summary>
    private bool _sinkAttached;

    /// <summary>Records that a key is being offered to the control, so the control cannot offer it back.</summary>
    private bool _processingAccelerator;

    /// <summary>Initializes static members of the <see cref="ActiveXHost"/> class.</summary>
    static ActiveXHost()
    {
        EventManager.RegisterClassHandler(typeof(ActiveXHost), AccessKeyManager.AccessKeyPressedEvent, new AccessKeyPressedEventHandler(OnAccessKeyPressed));
        Controls.Control.IsTabStopProperty.OverrideMetadata(typeof(ActiveXHost), new FrameworkPropertyMetadata(true));
        FocusableProperty.OverrideMetadata(typeof(ActiveXHost), new FrameworkPropertyMetadata(true));
        EventManager.RegisterClassHandler(typeof(ActiveXHost), Keyboard.GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(OnGotFocus));
        EventManager.RegisterClassHandler(typeof(ActiveXHost), Keyboard.LostKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(OnLostFocus));
        KeyboardNavigation.TabNavigationProperty.OverrideMetadata(typeof(ActiveXHost), new FrameworkPropertyMetadata(KeyboardNavigationMode.Once));
    }

    /// <summary>Initializes a new instance of the <see cref="ActiveXHost"/> class for a host that renders without a native window, as <c>WebBrowser</c> does.</summary>
    internal ActiveXHost()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ActiveXHost"/> class that hosts the control of a class.</summary>
    /// <param name="clsid">The class identifier of the control.</param>
    internal ActiveXHost(Guid clsid)
    {
        if (OperatingSystem.IsWindows() && Thread.CurrentThread.GetApartmentState() is not ApartmentState.STA)
        {
            throw new ThreadStateException($"ActiveX control '{clsid}' cannot be instantiated because the current thread is not in a single-threaded apartment.");
        }

        _clsid = clsid;
    }

    /// <summary>Gets the state of the activation of the control.</summary>
    internal ActiveXHostState ActiveXState => _state;

    /// <summary>Gets the hosted control, or null while the host is passive.</summary>
    internal IActiveXControl? ActiveXControl => _control;

    /// <summary>Gets the position of the control in the client area of the parent window, in device pixels.</summary>
    internal ActiveXBounds ControlBounds => _bounds;

    /// <summary>Gets the bounding box last reported by layout.</summary>
    internal Rect BoundRect => _boundRect;

    /// <summary>Gets the handle of the parent window of the control.</summary>
    internal nint ParentHandle => _parentHandle;

    /// <summary>Gets the handle of the window of the control.</summary>
    internal nint ControlHandle => _controlHandle;

    /// <summary>Gets whether the host was disposed.</summary>
    protected bool IsDisposed => _isDisposed;

    /// <summary>Gets the adapter that the site of the control calls, which is created on first use.</summary>
    private OwnerAdapter Owner => _owner ??= new(this);

    /// <summary>Registers an access key that moves focus to the control.</summary>
    /// <param name="key">The access key.</param>
    internal void RegisterAccessKey(char key) => AccessKeyManager.Register(key.ToString(), this);

    /// <summary>Makes a window the window of the control and moves it under the parent window.</summary>
    /// <param name="hwnd">The window handle.</param>
    internal void AttachWindow(nint hwnd)
    {
        if (_controlHandle == hwnd)
        {
            return;
        }

        _controlHandle = hwnd;
        if (_parentHandle != 0 && _control is { } control)
        {
            control.SetWindowParent(hwnd, _parentHandle);
        }
    }

    /// <summary>Creates the control of a class and its site, which is what <see cref="Type.GetTypeFromCLSID(Guid)"/> and <see cref="Activator"/> do in WPF.</summary>
    /// <param name="clsid">The class identifier of the control.</param>
    /// <returns>The control.</returns>
    internal virtual IActiveXControl CreateActiveXObject(Guid clsid)
    {
        var provider = ActiveXControls.Provider ?? throw new PlatformNotSupportedException(WindowsOnlyMessage);
        return provider.CreateControl(clsid, Owner);
    }

    /// <summary>Called when the control was created. Derived classes cache the interfaces they need.</summary>
    /// <param name="nativeActiveXObject">The control.</param>
    internal virtual void AttachInterfaces(IActiveXControl nativeActiveXObject)
    {
    }

    /// <summary>Called before the control is released. Derived classes release the interfaces they cached.</summary>
    internal virtual void DetachInterfaces()
    {
    }

    /// <summary>Called when the host is ready to listen to the events of the control.</summary>
    internal virtual void CreateSink()
    {
    }

    /// <summary>Called when the host stops listening to the events of the control.</summary>
    internal virtual void DetachSink()
    {
    }

    /// <summary>Called whenever the state of the activation changes.</summary>
    /// <param name="oldState">The previous state.</param>
    /// <param name="newState">The new state.</param>
    internal virtual void OnActiveXStateChange(int oldState, int newState)
    {
    }

    /// <summary>Works out the size of the host: the available size, or 150 units where it is infinite. A host that renders without a native window keeps the size of <see cref="HwndHost"/>.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The desired size.</returns>
    internal Size MeasureControl(Size availableSize)
    {
        var size = MeasureChild(availableSize);
        if (!BuildsNativeWindow)
        {
            return size;
        }

        return new(double.IsPositiveInfinity(availableSize.Width) ? DefaultExtent : availableSize.Width, double.IsPositiveInfinity(availableSize.Height) ? DefaultExtent : availableSize.Height);
    }

    /// <summary>Moves the control to the bounding box that layout assigned: the window first, then the in-place object.</summary>
    /// <param name="boundingBox">The bounding box in device pixels, relative to the client area of the parent window.</param>
    internal void PlaceControl(Rect boundingBox)
    {
        PlaceChild(boundingBox);
        _boundRect = boundingBox;
        _bounds = new((int)boundingBox.X, (int)boundingBox.Y, (int)(boundingBox.Width + boundingBox.X), (int)(boundingBox.Height + boundingBox.Y));
        Owner.MoveControl(_bounds);
    }

    /// <summary>Builds the control, activates it in place and returns its window.</summary>
    /// <param name="hwndParent">The parent window the control window must belong to.</param>
    /// <returns>The window of the control.</returns>
    protected override HandleRef BuildWindowCore(HandleRef hwndParent)
    {
        _parentHandle = hwndParent.Handle;
        TransitionUpTo(ActiveXHostState.InPlaceActive);
        var control = _control ?? throw new InvalidOperationException("InPlace activation of ActiveX control failed.");
        if (_controlHandle == 0 && control.GetWindow(out var window) >= 0)
        {
            AttachWindow(window);
        }

        return new(this, _controlHandle);
    }

    /// <summary>Does nothing: the control destroys its window when it is deactivated.</summary>
    /// <param name="hwnd">The window of the control.</param>
    protected override void DestroyWindowCore(HandleRef hwnd)
    {
    }

    /// <summary>Moves keyboard focus to the host when its access key is pressed.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnAccessKey(AccessKeyEventArgs e) => _ = Focus();

    /// <summary>Offers a key to the active control before the sinks of the host see it.</summary>
    /// <param name="msg">The keyboard message.</param>
    /// <param name="modifiers">The active modifier keys.</param>
    /// <returns><see langword="true"/> if the key was handled.</returns>
    protected override bool TranslateAcceleratorCore(ref MSG msg, ModifierKeys modifiers)
    {
        if (_control is { } control && _state >= ActiveXHostState.InPlaceActive && !_processingAccelerator)
        {
            _processingAccelerator = true;
            try
            {
                if (control.TranslateAccelerator(ref msg))
                {
                    return true;
                }
            }
            finally
            {
                _processingAccelerator = false;
            }
        }

        return base.TranslateAcceleratorCore(ref msg, modifiers);
    }

    /// <summary>Releases the control and the window of the host.</summary>
    /// <param name="disposing"><see langword="true"/> when called by <see cref="HwndHost.Dispose()"/>; <see langword="false"/> when called by the finalizer.</param>
    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing && !_isDisposed)
            {
                TransitionDownTo(ActiveXHostState.None);
                _control?.Dispose();
                _isDisposed = true;
            }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }

    /// <summary>Makes the host the target of an access key that has no other target.</summary>
    /// <param name="sender">The host.</param>
    /// <param name="args">The event data.</param>
    private static void OnAccessKeyPressed(object sender, AccessKeyPressedEventArgs args)
    {
        if (!args.Handled && args.Scope is null && args.Target is null)
        {
            args.Target = (UIElement)sender;
        }
    }

    /// <summary>Activates the user interface of the control when the host gets keyboard focus.</summary>
    /// <param name="sender">The host.</param>
    /// <param name="e">The event data.</param>
    private static void OnGotFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is ActiveXHost { _control: not null, _state: >= ActiveXHostState.InPlaceActive and < ActiveXHostState.UIActive } host)
        {
            host.TransitionUpTo(ActiveXHostState.UIActive);
        }
    }

    /// <summary>Takes the user interface from the control when keyboard focus leaves the host.</summary>
    /// <param name="sender">The host.</param>
    /// <param name="e">The event data.</param>
    private static void OnLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is ActiveXHost { _control: not null, _state: >= ActiveXHostState.UIActive } host && !host.IsKeyboardFocusWithin)
        {
            host.TransitionDownTo(ActiveXHostState.InPlaceActive);
        }
    }

    /// <summary>Lets the site of the control report to the host.</summary>
    /// <param name="host">The host.</param>
    private sealed class OwnerAdapter(ActiveXHost host) : IActiveXControlOwner
    {
        /// <inheritdoc/>
        nint IActiveXControlOwner.ParentHandle => host._parentHandle;

        /// <inheritdoc/>
        nint IActiveXControlOwner.ControlHandle => host._controlHandle;

        /// <inheritdoc/>
        public ActiveXBounds Bounds
        {
            get => host._bounds;
            set => host._bounds = value;
        }

        /// <inheritdoc/>
        public ActiveXHostState State
        {
            get => host._state;
            set => host._state = value;
        }

        /// <inheritdoc/>
        public void AttachWindow(nint window) => host.AttachWindow(window);

        /// <summary>Tells the in-place object where the control is, as <c>ActiveXSite.OnActiveXRectChange</c> does in WPF.</summary>
        /// <param name="bounds">The new position.</param>
        internal void MoveControl(ActiveXBounds bounds)
        {
            if (host._control is { } control)
            {
                control.SetObjectRects(bounds);
                host._bounds = bounds;
            }
        }
    }
}

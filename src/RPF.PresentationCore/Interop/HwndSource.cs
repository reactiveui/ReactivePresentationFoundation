// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Media;
using RPF.Presentation;

namespace System.Windows.Interop;

/// <summary>Presents WPF content in a native window. The window is created through <see cref="HwndSourceRuntime.WindowFactory"/>; without a factory the source owns a synthetic window handle.
/// Window message hooks are called where the platform has window messages (Windows) and are kept without being called elsewhere.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1305", Justification = "WPF fixes this public API shape.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1472", Justification = "WPF fixes this public API shape.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2300", Justification = "WPF fixes this public API shape.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "WPF fixes this public API shape.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2328", Justification = "WPF fixes this public API shape.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "WPF fixes this public API shape.")]
public partial class HwndSource : PresentationSource, IDisposable, IWin32Window, IKeyboardInputSink
{
    /// <summary>Stores the distance between synthetic window handles.</summary>
    private const int HandleStep = 4;

    /// <summary>The extended window style WS_EX_LAYERED.</summary>
    private const int LayeredExtendedStyle = 0x80000;

    /// <summary>The message WM_CHAR.</summary>
    private const int WindowMessageChar = 0x102;

    /// <summary>The message WM_DEADCHAR.</summary>
    private const int WindowMessageDeadChar = 0x103;

    /// <summary>The message WM_SYSCHAR.</summary>
    private const int WindowMessageSysChar = 0x106;

    /// <summary>The message WM_SYSDEADCHAR.</summary>
    private const int WindowMessageSysDeadChar = 0x107;

    /// <summary>Stores the last synthetic window handle that was issued.</summary>
    private static long _lastHandle = 0x10000;

    /// <summary>Stores the nested keyboard input sites.</summary>
    private readonly List<IKeyboardInputSite> _childSites = [];

    /// <summary>Stores the synthetic handle of a source whose window is not created by the platform.</summary>
    private readonly nint _syntheticHandle = new(Interlocked.Add(ref _lastHandle, HandleStep));

    /// <summary>Stores the hooks that observe window messages, in the order they were added.</summary>
    private HwndSourceHook[] _hooks = [];

    /// <summary>Stores the composition target that renders this source.</summary>
    private HwndTarget? _hwndTarget;

    /// <summary>Stores the native window of this source, or null when the platform creates none.</summary>
    private IHwndSourceWindow? _nativeWindow;

    /// <summary>Stores how the window sizes itself to its content.</summary>
    private SizeToContent _sizeToContent;

    /// <summary>Stores whether the window is created from the parameters, so it is closed when the source is disposed.</summary>
    private bool _ownsWindow;

    /// <summary>Stores whether the window is sized in client units.</summary>
    private bool _adjustSizingForNonClientArea;

    /// <summary>Stores whether this source has been disposed.</summary>
    private bool _isDisposed;

    /// <summary>Initializes a new instance of the <see cref="HwndSource"/> class.</summary>
    /// <param name="classStyle">The window class style.</param>
    /// <param name="style">The window style.</param>
    /// <param name="exStyle">The extended window style.</param>
    /// <param name="x">The horizontal position.</param>
    /// <param name="y">The vertical position.</param>
    /// <param name="name">The window name.</param>
    /// <param name="parent">The parent window.</param>
    public HwndSource(int classStyle, int style, int exStyle, int x, int y, string name, IntPtr parent)
        : this(CreateParameters(new(name), classStyle, style, exStyle, x, y, parent))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="HwndSource"/> class.</summary>
    /// <param name="classStyle">The window class style.</param>
    /// <param name="style">The window style.</param>
    /// <param name="exStyle">The extended window style.</param>
    /// <param name="x">The horizontal position.</param>
    /// <param name="y">The vertical position.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="name">The window name.</param>
    /// <param name="parent">The parent window.</param>
    public HwndSource(int classStyle, int style, int exStyle, int x, int y, int width, int height, string name, IntPtr parent)
        : this(classStyle, style, exStyle, x, y, width, height, name, parent, false)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="HwndSource"/> class.</summary>
    /// <param name="classStyle">The window class style.</param>
    /// <param name="style">The window style.</param>
    /// <param name="exStyle">The extended window style.</param>
    /// <param name="x">The horizontal position.</param>
    /// <param name="y">The vertical position.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="name">The window name.</param>
    /// <param name="parent">The parent window.</param>
    /// <param name="adjustSizingForNonClientArea">Whether the size excludes the non-client area.</param>
    public HwndSource(int classStyle, int style, int exStyle, int x, int y, int width, int height, string name, IntPtr parent, bool adjustSizingForNonClientArea)
        : this(CreateParameters(new(name, width, height) { AdjustSizingForNonClientArea = adjustSizingForNonClientArea }, classStyle, style, exStyle, x, y, parent))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="HwndSource"/> class.</summary>
    /// <param name="parameters">The window parameters.</param>
    public HwndSource(HwndSourceParameters parameters)
    {
        RestoreFocusMode = parameters.RestoreFocusMode;
        AcquireHwndFocusInMenuMode = parameters.AcquireHwndFocusInMenuMode;
        var perPixelOpacity = parameters.GetEffectivePerPixelOpacity();
        UsesPerPixelOpacity = perPixelOpacity;
        _adjustSizingForNonClientArea = parameters.AdjustSizingForNonClientArea;
        if (parameters.HwndSourceHook is { } hook)
        {
            // Upstream adds the delegates of the invocation list so that they are called in invocation order, after the hooks of AddHook.
            var handlers = hook.GetInvocationList();
            var added = new HwndSourceHook[handlers.Length];
            for (var i = 0; i < handlers.Length; i++)
            {
                added[handlers.Length - 1 - i] = (HwndSourceHook)handlers[i];
            }

            _hooks = added;
        }

        parameters.ExtendedWindowStyle = perPixelOpacity ? parameters.ExtendedWindowStyle | LayeredExtendedStyle : parameters.ExtendedWindowStyle & ~LayeredExtendedStyle;
        if (HwndSourceRuntime.WindowFactory is { } factory)
        {
            _nativeWindow = CreateNativeWindow(factory, parameters);
            _ownsWindow = _nativeWindow is not null;
        }

        _hwndTarget = new(Handle) { UsesPerPixelOpacity = perPixelOpacity };
        if (_nativeWindow is not null)
        {
            _hwndTarget.AttachWindow(_nativeWindow);
        }

        if (!parameters.HasAssignedSize)
        {
            _sizeToContent = SizeToContent.WidthAndHeight;
        }

        AddSource();
    }

    /// <summary>Initializes a new instance of the <see cref="HwndSource"/> class over a window that the platform already created, such as the window of a <c>Window</c>.</summary>
    internal HwndSource()
    {
        RestoreFocusMode = RestoreFocusMode.Auto;
        AcquireHwndFocusInMenuMode = DefaultAcquireHwndFocusInMenuMode;
        _hwndTarget = new(_syntheticHandle);
        AddSource();
    }

    /// <summary>Occurs after the source is disposed.</summary>
    public event EventHandler? Disposed;

    /// <summary>Occurs when <see cref="SizeToContent"/> changes.</summary>
    public event EventHandler? SizeToContentChanged;

    /// <summary>Occurs when the content size changes the window size.</summary>
    public event AutoResizedEventHandler? AutoResized;

    /// <summary>Occurs when the resolution of the window changes.</summary>
    public event HwndDpiChangedEventHandler? DpiChanged;

    /// <summary>Gets or sets whether new sources take focus in menu mode.</summary>
    public static bool DefaultAcquireHwndFocusInMenuMode { get; set; } = true;

    /// <inheritdoc/>
    public override bool IsDisposed => _isDisposed;

    /// <inheritdoc/>
    public override Visual? RootVisual
    {
        get => base.RootVisual;
        set
        {
            CheckDisposed();

            // A hosted window is created while the tree connects and reads the scale then.
            ApplyRootDpi(value, _nativeWindow?.DpiScaleX ?? 1, _nativeWindow?.DpiScaleY ?? 1);
            base.RootVisual = value;
            _hwndTarget!.RootVisual = value;
            LayoutRoot();
        }
    }

    /// <summary>Gets the nested keyboard input sinks.</summary>
    public IEnumerable<IKeyboardInputSink> ChildKeyboardInputSinks
    {
        get
        {
            foreach (var site in _childSites)
            {
                yield return site.Sink;
            }
        }
    }

    /// <summary>Gets the composition target that renders this source.</summary>
    public new HwndTarget CompositionTarget => _hwndTarget!;

    /// <summary>Gets the window handle.</summary>
    public IntPtr Handle
    {
        get
        {
            if (_nativeWindow is { Handle: var native } && native != IntPtr.Zero)
            {
                return native;
            }

            var queried = QueryNativeHandle();
            return queried != IntPtr.Zero ? queried : _syntheticHandle;
        }
    }

    /// <summary>Gets or sets how the window sizes itself to its content.</summary>
    public SizeToContent SizeToContent
    {
        get
        {
            CheckDisposed();
            return _sizeToContent;
        }

        set
        {
            CheckDisposed();
            if (value is < SizeToContent.Manual or > SizeToContent.WidthAndHeight)
            {
                throw new ComponentModel.InvalidEnumArgumentException(nameof(value), (int)value, typeof(SizeToContent));
            }

            if (_sizeToContent == value)
            {
                return;
            }

            _sizeToContent = value;
            SizeToContentChanged?.Invoke(this, EventArgs.Empty);
            LayoutRoot();
        }
    }

    /// <summary>Gets whether the window uses per-pixel opacity.</summary>
    public bool UsesPerPixelOpacity { get; }

    /// <summary>Gets or sets how focus is restored when the window is activated.</summary>
    public RestoreFocusMode RestoreFocusMode { get; set; }

    /// <summary>Gets or sets whether the window takes focus in menu mode.</summary>
    public bool AcquireHwndFocusInMenuMode { get; set; }

    /// <inheritdoc/>
    IKeyboardInputSite? IKeyboardInputSink.KeyboardInputSite
    {
        get => KeyboardInputSiteCore;
        set => KeyboardInputSiteCore = value;
    }

    /// <summary>Gets or sets the site that connects this source to its parent sink.</summary>
    protected IKeyboardInputSite? KeyboardInputSiteCore { get; set; }

    /// <summary>Gets whether the element that has keyboard focus is presented by this source.</summary>
    private bool HasFocus => Keyboard.GetContainingVisual(Keyboard.FocusedElement) is { } focused && ReferenceEquals(FromVisual(focused), this);

    /// <summary>Finds the source of a window handle.</summary>
    /// <param name="hwnd">The window handle.</param>
    /// <returns>The source, or null when no live source owns the handle.</returns>
    public static HwndSource? FromHwnd(IntPtr hwnd)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(hwnd, IntPtr.Zero);
        var sources = RentLiveSources(out var count);
        try
        {
            for (var i = 0; i < count; i++)
            {
                if (sources[i] is HwndSource { IsDisposed: false } candidate && candidate.Handle == hwnd)
                {
                    return candidate;
                }
            }
        }
        finally
        {
            ReturnLiveSources(sources);
        }

        return null;
    }

    /// <summary>Releases the source and its composition target.</summary>
    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        ExceptionDispatchInfo? failure = null;
        RunCleanup(RemoveSource, ref failure);
        RunCleanup(OnSourceDisposing, ref failure);

        // The window is destroyed before the hooks go, as the hooks see WM_DESTROY and WM_NCDESTROY.
        var window = _nativeWindow;
        _nativeWindow = null;
        if (_ownsWindow)
        {
            RunCleanup(() => window?.Dispose(), ref failure);
        }

        _hooks = [];
        try
        {
            _hwndTarget?.Dispose();
        }
        catch (Exception exception)
        {
            Capture(exception, ref failure);
        }

        Disposed?.Invoke(this, EventArgs.Empty);
        ClearContentRenderedListeners();
        GC.SuppressFinalize(this);
        failure?.Throw();
    }

    /// <summary>Adds a hook that observes window messages, where the platform has them. The last added hook is called first, until one sets <c>handled</c>.</summary>
    /// <param name="hook">The hook to add.</param>
    public void AddHook(HwndSourceHook hook)
    {
        ArgumentNullException.ThrowIfNull(hook);
        CheckDisposed();
        var hooks = new HwndSourceHook[_hooks.Length + 1];
        _hooks.CopyTo(hooks, 0);
        hooks[^1] = hook;
        _hooks = hooks;
        OnHooksChanged();
    }

    /// <summary>Removes a hook that was added before. When it was added more than once, the last occurrence goes.</summary>
    /// <param name="hook">The hook to remove.</param>
    public void RemoveHook(HwndSourceHook hook)
    {
        ArgumentNullException.ThrowIfNull(hook);
        var index = Array.LastIndexOf(_hooks, hook);
        if (index < 0)
        {
            return;
        }

        var hooks = new HwndSourceHook[_hooks.Length - 1];
        Array.Copy(_hooks, 0, hooks, 0, index);
        Array.Copy(_hooks, index + 1, hooks, index, hooks.Length - index);
        _hooks = hooks;
        OnHooksChanged();
    }

    /// <summary>Creates a handle reference that keeps this source alive.</summary>
    /// <returns>The handle reference.</returns>
    public HandleRef CreateHandleRef() => new(this, Handle);

    /// <inheritdoc/>
    IKeyboardInputSite IKeyboardInputSink.RegisterKeyboardInputSink(IKeyboardInputSink sink) => RegisterKeyboardInputSinkCore(sink);

    /// <inheritdoc/>
    bool IKeyboardInputSink.TranslateAccelerator(ref MSG msg, ModifierKeys modifiers) => TranslateAcceleratorCore(ref msg, modifiers);

    /// <inheritdoc/>
    bool IKeyboardInputSink.TabInto(TraversalRequest request) => TabIntoCore(request);

    /// <inheritdoc/>
    bool IKeyboardInputSink.OnMnemonic(ref MSG msg, ModifierKeys modifiers) => OnMnemonicCore(ref msg, modifiers);

    /// <inheritdoc/>
    bool IKeyboardInputSink.TranslateChar(ref MSG msg, ModifierKeys modifiers) => TranslateCharCore(ref msg, modifiers);

    /// <inheritdoc/>
    bool IKeyboardInputSink.HasFocusWithin() => HasFocusWithinCore();

    /// <summary>Raises the <see cref="DpiChanged"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnDpiChanged(HwndDpiChangedEventArgs e) => DpiChanged?.Invoke(this, e);

    /// <inheritdoc/>
    protected override CompositionTarget GetCompositionTargetCore() => _hwndTarget!;

    /// <summary>Registers a nested keyboard input sink.</summary>
    /// <param name="sink">The sink to register.</param>
    /// <returns>The site that connects the sink to this source.</returns>
    protected IKeyboardInputSite RegisterKeyboardInputSinkCore(IKeyboardInputSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        if (sink.KeyboardInputSite is not null)
        {
            throw new ArgumentException("The sink is already registered.", nameof(sink));
        }

        var site = new ChildSite(this, sink);
        _childSites.Add(site);
        return site;
    }

    /// <summary>Offers an accelerator to the nested sink that has keyboard focus. The window has no native message source, so only the nested sinks can take it.</summary>
    /// <param name="msg">The keyboard message.</param>
    /// <param name="modifiers">The active modifier keys.</param>
    /// <returns>Whether the nested sink with focus handled the accelerator.</returns>
    protected virtual bool TranslateAcceleratorCore(ref MSG msg, ModifierKeys modifiers)
    {
        if (HasFocus)
        {
            return false;
        }

        foreach (var site in _childSites)
        {
            if (site.Sink.HasFocusWithin())
            {
                return site.Sink.TranslateAccelerator(ref msg, modifiers);
            }
        }

        return false;
    }

    /// <summary>Moves focus into the root element of the window, to its first or last stop for a first or last request.</summary>
    /// <param name="request">The traversal request.</param>
    /// <returns>Whether the root element took focus.</returns>
    protected virtual bool TabIntoCore(TraversalRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return base.RootVisual is UIElement root && root.MoveFocus(request);
    }

    /// <summary>Offers an access key to the window, and then to the nested sinks.</summary>
    /// <param name="msg">The keyboard message.</param>
    /// <param name="modifiers">The active modifier keys.</param>
    /// <returns>Whether an access key of the window or of a nested sink took the key.</returns>
    /// <exception cref="ArgumentException">The message is not a key message.</exception>
    protected virtual bool OnMnemonicCore(ref MSG msg, ModifierKeys modifiers)
    {
        if (msg.message is WindowMessageSysChar or WindowMessageSysDeadChar)
        {
            var text = new string((char)msg.wParam, 1);
            if (AccessKeyManager.IsKeyRegistered(this, text))
            {
                _ = AccessKeyManager.ProcessKey(this, text, isMultiple: false);
                return true;
            }
        }
        else if (msg.message is not (WindowMessageChar or WindowMessageDeadChar))
        {
            throw new ArgumentException("The message is not a key message.", nameof(msg));
        }

        foreach (var site in _childSites)
        {
            if (site.Sink.OnMnemonic(ref msg, modifiers))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Offers a character to the window.</summary>
    /// <param name="msg">The keyboard message.</param>
    /// <param name="modifiers">The active modifier keys.</param>
    /// <returns>Always false.</returns>
    protected virtual bool TranslateCharCore(ref MSG msg, ModifierKeys modifiers) => false;

    /// <summary>Reports whether keyboard focus is inside the window or inside one of its nested sinks.</summary>
    /// <returns>Whether keyboard focus is inside.</returns>
    protected virtual bool HasFocusWithinCore()
    {
        if (HasFocus)
        {
            return true;
        }

        foreach (var site in _childSites)
        {
            if (site.Sink.HasFocusWithin())
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Applies the window creation values to parameters.</summary>
    /// <param name="parameters">The parameters to fill.</param>
    /// <param name="classStyle">The window class style.</param>
    /// <param name="style">The window style.</param>
    /// <param name="exStyle">The extended window style.</param>
    /// <param name="x">The horizontal position.</param>
    /// <param name="y">The vertical position.</param>
    /// <param name="parent">The parent window.</param>
    /// <returns>The filled parameters.</returns>
    private static HwndSourceParameters CreateParameters(HwndSourceParameters parameters, int classStyle, int style, int exStyle, int x, int y, IntPtr parent)
    {
        parameters.WindowClassStyle = classStyle;
        parameters.WindowStyle = style;
        parameters.ExtendedWindowStyle = exStyle;
        parameters.SetPosition(x, y);
        parameters.ParentWindow = parent;
        return parameters;
    }

    /// <summary>Throws when the source has been disposed.</summary>
    private void CheckDisposed() => ObjectDisposedException.ThrowIf(_isDisposed, this);

    /// <summary>Connects a nested sink to its parent source.</summary>
    /// <param name="owner">The source that owns the site.</param>
    /// <param name="sink">The nested sink.</param>
    private sealed class ChildSite(HwndSource owner, IKeyboardInputSink sink) : IKeyboardInputSite
    {
        /// <inheritdoc/>
        public IKeyboardInputSink Sink => sink;

        /// <inheritdoc/>
        public void Unregister()
        {
            sink.KeyboardInputSite = null;
            _ = owner._childSites.Remove(this);
        }

        /// <inheritdoc/>
        public bool OnNoMoreTabStops(TraversalRequest request) => sink is UIElement element && element.MoveFocus(request);
    }
}

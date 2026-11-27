// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Interop;

/// <summary>Presents WPF content in a window. This platform has no native windows, so the source owns a synthetic window handle and never receives window messages.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1305", Justification = "WPF fixes this public API shape.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1472", Justification = "WPF fixes this public API shape.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2300", Justification = "WPF fixes this public API shape.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "WPF fixes this public API shape.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2328", Justification = "WPF fixes this public API shape.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "WPF fixes this public API shape.")]
public class HwndSource : PresentationSource, IDisposable, IWin32Window, IKeyboardInputSink
{
    /// <summary>Stores the distance between synthetic window handles.</summary>
    private const int HandleStep = 4;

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

    /// <summary>Stores the hooks that observe window messages.</summary>
    private readonly List<HwndSourceHook> _hooks = [];

    /// <summary>Stores the nested keyboard input sites.</summary>
    private readonly List<IKeyboardInputSite> _childSites = [];

    /// <summary>Stores the composition target that renders this source.</summary>
    private readonly HwndTarget _hwndTarget;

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
        Handle = new(Interlocked.Add(ref _lastHandle, HandleStep));
        _hwndTarget = new(Handle);
        RestoreFocusMode = parameters.RestoreFocusMode;
        AcquireHwndFocusInMenuMode = parameters.AcquireHwndFocusInMenuMode;
        UsesPerPixelOpacity = parameters.UsesPerPixelOpacity;
        if (parameters.HwndSourceHook is { } hook)
        {
            _hooks.Add(hook);
        }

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
            base.RootVisual = value;
            _hwndTarget.RootVisual = value;
            AutoResize();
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
    public new HwndTarget CompositionTarget => _hwndTarget;

    /// <summary>Gets the window handle.</summary>
    public IntPtr Handle { get; }

    /// <summary>Gets or sets how the window sizes itself to its content.</summary>
    public SizeToContent SizeToContent
    {
        get
        {
            CheckDisposed();
            return field;
        }

        set
        {
            CheckDisposed();
            if (value is < SizeToContent.Manual or > SizeToContent.WidthAndHeight)
            {
                throw new ComponentModel.InvalidEnumArgumentException(nameof(value), (int)value, typeof(SizeToContent));
            }

            if (field == value)
            {
                return;
            }

            field = value;
            SizeToContentChanged?.Invoke(this, EventArgs.Empty);
            AutoResize();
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
        foreach (var source in CurrentSources)
        {
            if (source is HwndSource { IsDisposed: false } candidate && candidate.Handle == hwnd)
            {
                return candidate;
            }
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
        RemoveSource();
        _hooks.Clear();
        _hwndTarget.Dispose();
        Disposed?.Invoke(this, EventArgs.Empty);
        ClearContentRenderedListeners();
        GC.SuppressFinalize(this);
    }

    /// <summary>Adds a hook that observes window messages.</summary>
    /// <param name="hook">The hook to add.</param>
    public void AddHook(HwndSourceHook hook)
    {
        ArgumentNullException.ThrowIfNull(hook);
        CheckDisposed();
        _hooks.Add(hook);
    }

    /// <summary>Removes a hook.</summary>
    /// <param name="hook">The hook to remove.</param>
    public void RemoveHook(HwndSourceHook hook)
    {
        ArgumentNullException.ThrowIfNull(hook);
        _ = _hooks.Remove(hook);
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
    protected override CompositionTarget GetCompositionTargetCore() => _hwndTarget;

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

    /// <summary>Measures the root visual and reports its size when the window sizes itself to its content.</summary>
    private void AutoResize()
    {
        if (SizeToContent == SizeToContent.Manual || base.RootVisual is not UIElement root)
        {
            return;
        }

        root.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        AutoResized?.Invoke(this, new(root.DesiredSize));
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

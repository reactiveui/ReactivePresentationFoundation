// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/ElementProxy.cs.

using System.Windows.Automation.Provider;
using RPF.Platform.Windows.Interop;
using RPF.UiaCore;

namespace RPF.Platform.Windows;

/// <summary>Connects the automation providers of RPF to Windows UI Automation.</summary>
/// <remarks>It answers the window's request for its provider, hands out native objects for providers and raises events into the UI Automation core.</remarks>
internal sealed partial class UiaBridge : IAutomationInteropCore
{
    /// <summary>The bridge that owns the shared state; the bridge itself unless this is the view of another thread.</summary>
    private readonly UiaBridge _root;

    /// <summary>The views of this bridge for the threads of other windows; used by the root only.</summary>
    private readonly ConditionalWeakTable<IUiaThread, UiaBridge> _views = [];

    /// <summary>Creates the view for a thread.</summary>
    private readonly ConditionalWeakTable<IUiaThread, UiaBridge>.CreateValueCallback _createView;

    /// <summary>Serializes changes of the window table.</summary>
    private readonly Lock _gate;

    /// <summary>The native objects of the providers; an entry lives as long as its provider.</summary>
    private readonly ConditionalWeakTable<IRawElementProviderSimple, UiaComObject> _elements;

    /// <summary>The handles of the windows whose providers were handed to UI Automation, by provider.</summary>
    private readonly ConditionalWeakTable<IRawElementProviderSimple, WindowBox> _roots;

    /// <summary>The root providers of the windows, by window handle; the entries do not keep a provider alive.</summary>
    private readonly Dictionary<nint, WeakReference<IRawElementProviderSimple>> _windows;

    /// <summary>Creates the native object of a provider.</summary>
    private readonly ConditionalWeakTable<IRawElementProviderSimple, UiaComObject>.CreateValueCallback _create;

    /// <summary>How a window handle is turned into the root provider of the window.</summary>
    private Func<nint, IRawElementProviderSimple?> _resolveRoot = AutomationInteropProvider.HostProviderFromHandle;

    /// <summary>How the thread of the calling window is found.</summary>
    private Func<IUiaThread>? _threadSource;

    /// <summary>Initializes a new instance of the <see cref="UiaBridge"/> class.</summary>
    /// <param name="services">The operating system services.</param>
    /// <param name="thread">The thread that owns the providers.</param>
    internal UiaBridge(IUiaServices services, IUiaThread thread)
    {
        Services = services;
        Thread = thread;
        _root = this;
        _gate = new();
        _elements = [];
        _roots = [];
        _windows = [];
        Events = new();
        _create = CreateElement;
        _createView = CreateView;
    }

    /// <summary>Initializes a new instance of the <see cref="UiaBridge"/> class as the view of a root bridge for the thread of another window.</summary>
    /// <param name="root">The root bridge, whose tables and events the view shares.</param>
    /// <param name="thread">The thread that owns the providers of the view.</param>
    private UiaBridge(UiaBridge root, IUiaThread thread)
    {
        Services = root.Services;
        Thread = thread;
        _root = root;
        _gate = root._gate;
        _elements = root._elements;
        _roots = root._roots;
        _windows = root._windows;
        Events = root.Events;
        _create = CreateElement;
        _createView = CreateView;
    }

    /// <inheritdoc/>
    public bool ClientsAreListening => Services.ClientsAreListening;

    /// <summary>Gets the operating system services.</summary>
    internal IUiaServices Services { get; }

    /// <summary>Gets the thread that owns the providers.</summary>
    internal IUiaThread Thread { get; }

    /// <summary>Gets the events that clients asked for.</summary>
    internal UiaAdvisedEvents Events { get; }

    /// <summary>Gets or sets how a window handle is turned into the root provider of the window; by default the providers that top-level windows of the process registered.</summary>
    internal Func<nint, IRawElementProviderSimple?> ResolveRoot
    {
        get => _root._resolveRoot;
        set => _root._resolveRoot = value;
    }

    /// <summary>Gets or sets how the thread of the calling window is found, or null when every provider belongs to <see cref="Thread"/>.</summary>
    /// <remarks>WPF allows windows on several UI threads. The source runs on the thread that handles a window request or raises an event, which is the thread of the window.</remarks>
    internal Func<IUiaThread>? ThreadSource
    {
        get => _root._threadSource;
        set => _root._threadSource = value;
    }

    /// <inheritdoc/>
    public IntPtr ReturnRawElementProvider(IntPtr hwnd, IntPtr wordParameter, IntPtr longParameter, IRawElementProviderSimple el)
    {
        var view = ForCurrentThread();
        return ReferenceEquals(view, this) ? Answer(hwnd, wordParameter, longParameter, el) : view.Answer(hwnd, wordParameter, longParameter, el);
    }

    /// <inheritdoc/>
    public IRawElementProviderSimple? HostProviderFromHandle(IntPtr hwnd) =>
        Services.HostProviderFromWindow(hwnd, out var pointer) < 0 || pointer == 0 ? null : UiaNativeProvider.Wrap(Services, pointer);

    /// <inheritdoc/>
    public bool IsEventAdvised(int eventId) => Events.IsAdvised(eventId);

    /// <summary>Gets the view of this bridge for the thread of the caller, which is the thread of the window that the caller works for.</summary>
    /// <returns>The view; the bridge itself when no thread source is set or the thread is the thread of the bridge.</returns>
    internal UiaBridge ForCurrentThread() => _root._threadSource is { } source ? ViewOf(source()) : this;

    /// <summary>Gets the view of this bridge for a thread.</summary>
    /// <param name="thread">The thread of the providers.</param>
    /// <returns>The view, which wraps new providers with that thread; the root bridge for its own thread.</returns>
    internal UiaBridge ViewOf(IUiaThread thread) => ReferenceEquals(thread, _root.Thread) ? _root : _root._views.GetValue(thread, _root._createView);

    /// <summary>Answers a <c>WM_GETOBJECT</c> request of a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="wordParameter">The first message parameter.</param>
    /// <param name="longParameter">The second message parameter.</param>
    /// <param name="result">Receives the value to return from the window procedure.</param>
    /// <returns><see langword="true"/> when the request was for the provider of the window and the window has one; otherwise the window procedure handles the message as before.</returns>
    internal bool TryAnswer(nint window, nuint wordParameter, nint longParameter, out nint result)
    {
        result = 0;
        if ((int)longParameter != UiaConstants.RootObjectId || ResolveRoot(window) is not { } root || root is UiaNativeProvider)
        {
            return false;
        }

        result = ReturnRawElementProvider(window, (nint)wordParameter, longParameter, root);
        return true;
    }

    /// <summary>Removes the provider of a window that is destroyed.</summary>
    /// <param name="window">The window.</param>
    internal void Disconnect(nint window)
    {
        IRawElementProviderSimple? root = null;
        lock (_gate)
        {
            if (_windows.Remove(window, out var weak))
            {
                _ = weak.TryGetTarget(out root);
            }
        }

        if (root is null)
        {
            return;
        }

        _ = Services.ReturnRawElementProvider(window, 0, 0, 0);
        var pointer = Wrap(root).Acquire(UiaElementVtables.SimpleIid);
        try
        {
            _ = Services.DisconnectProvider(pointer);
        }
        finally
        {
            _ = ComClient.Release(pointer);
        }
    }

    /// <summary>Gets the native object of a provider.</summary>
    /// <param name="provider">The managed provider.</param>
    /// <returns>The native object, which is the same for every call while the provider lives.</returns>
    internal UiaComObject Wrap(IRawElementProviderSimple provider) => _elements.GetValue(provider, _create);

    /// <summary>Gets an interface pointer of the native object of a provider and adds a reference for the caller.</summary>
    /// <param name="provider">The managed provider, or null.</param>
    /// <param name="iid">The interface id.</param>
    /// <returns>The interface pointer, which the caller releases, or zero.</returns>
    internal nint Pointer(IRawElementProviderSimple? provider, in Guid iid)
    {
        if (provider is null)
        {
            return 0;
        }

        if (provider is UiaNativeProvider native)
        {
            return ComClient.QueryInterface(native.Pointer, iid, out var found) < 0 ? 0 : found;
        }

        return Wrap(provider).Acquire(iid);
    }

    /// <summary>Creates a <c>SAFEARRAY</c> of the native objects of providers.</summary>
    /// <param name="elements">The providers, or null.</param>
    /// <returns>The array, which the receiver frees, or zero for null.</returns>
    internal nint ElementArray(IRawElementProviderSimple[]? elements)
    {
        if (elements is null)
        {
            return 0;
        }

        var array = Services.CreateVector(UiaConstants.VtUnknown, elements.Length);
        for (var index = 0; index < elements.Length && array != 0; index++)
        {
            var pointer = Pointer(elements[index], UiaElementVtables.SimpleIid);
            if (pointer == 0)
            {
                continue;
            }

            _ = Services.PutUnknown(array, index, pointer);
            _ = ComClient.Release(pointer);
        }

        return array;
    }

    /// <summary>Hands the provider of a window to the core.</summary>
    /// <param name="hwnd">The window.</param>
    /// <param name="wordParameter">The first message parameter.</param>
    /// <param name="longParameter">The second message parameter.</param>
    /// <param name="el">The provider of the window.</param>
    /// <returns>The value to return from the window procedure.</returns>
    private IntPtr Answer(IntPtr hwnd, IntPtr wordParameter, IntPtr longParameter, IRawElementProviderSimple el)
    {
        var element = Wrap(el);
        AttachRoot(el, element, hwnd);
        var pointer = element.Acquire(UiaElementVtables.SimpleIid);
        try
        {
            return Services.ReturnRawElementProvider(hwnd, (nuint)wordParameter, longParameter, pointer);
        }
        finally
        {
            _ = ComClient.Release(pointer);
        }
    }

    /// <summary>Creates the native object of a provider.</summary>
    /// <param name="provider">The managed provider.</param>
    /// <returns>The native object.</returns>
    private UiaComObject CreateElement(IRawElementProviderSimple provider) => UiaElementVtables.Create(this, provider);

    /// <summary>Records that the provider of a window was handed to UI Automation.</summary>
    /// <param name="provider">The managed provider of the window.</param>
    /// <param name="element">The native object of the provider.</param>
    /// <param name="window">The window.</param>
    private void AttachRoot(IRawElementProviderSimple provider, UiaComObject element, nint window)
    {
        lock (_gate)
        {
            _roots.AddOrUpdate(provider, new(window));
            _windows[window] = new(provider);
        }

        if (element.Target is UiaElement target)
        {
            target.Host = window;
        }
    }

    /// <summary>The handle of a window, kept as an object so that a table can hold it.</summary>
    /// <param name="handle">The handle.</param>
    private sealed class WindowBox(nint handle)
    {
        /// <summary>Gets the handle.</summary>
        internal nint Handle { get; } = handle;
    }
}

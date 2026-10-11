// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Interop/HwndHost.cs.
using System.Windows.Input;

namespace System.Windows.Interop;

/// <summary>Implements <see cref="IKeyboardInputSink"/> for <see cref="HwndHost"/>.</summary>
public abstract partial class HwndHost
{
    /// <summary>Registers a keyboard input sink inside the hosted window and returns the site that connects it.</summary>
    /// <param name="sink">The sink to register.</param>
    /// <returns>The site of the sink. Its <see cref="IKeyboardInputSite.OnNoMoreTabStops"/> passes the request on to the site of this host.</returns>
    protected virtual IKeyboardInputSite RegisterKeyboardInputSinkCore(IKeyboardInputSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        if (sink.KeyboardInputSite is not null)
        {
            throw new ArgumentException("The sink is already registered.", nameof(sink));
        }

        var site = new ChildSite(this, sink);
        (_childSites ??= []).Add(site);
        return site;
    }

    /// <summary>Gives the sink inside the hosted window that has focus a chance to process a key.</summary>
    /// <param name="msg">The keyboard message.</param>
    /// <param name="modifiers">The active modifier keys.</param>
    /// <returns><see langword="true"/> if the key was handled.</returns>
    protected virtual bool TranslateAcceleratorCore(ref MSG msg, ModifierKeys modifiers)
    {
        var sink = FocusedChildSink();
        return sink is not null && sink.TranslateAccelerator(ref msg, modifiers);
    }

    /// <summary>Moves focus to the host, which passes it on to the hosted window.</summary>
    /// <param name="request">The traversal request.</param>
    /// <returns><see langword="true"/> if focus moved.</returns>
    protected virtual bool TabIntoCore(TraversalRequest request) => Focus();

    /// <summary>Calls the sink inside the hosted window that has focus when one of its mnemonics is invoked.</summary>
    /// <param name="msg">The keyboard message.</param>
    /// <param name="modifiers">The active modifier keys.</param>
    /// <returns><see langword="true"/> if the mnemonic was handled.</returns>
    protected virtual bool OnMnemonicCore(ref MSG msg, ModifierKeys modifiers)
    {
        var sink = FocusedChildSink();
        return sink is not null && sink.OnMnemonic(ref msg, modifiers);
    }

    /// <summary>Gives the sink inside the hosted window that has focus a chance to process a character message.</summary>
    /// <param name="msg">The character message.</param>
    /// <param name="modifiers">The active modifier keys.</param>
    /// <returns><see langword="true"/> if the character was handled.</returns>
    protected virtual bool TranslateCharCore(ref MSG msg, ModifierKeys modifiers)
    {
        var sink = FocusedChildSink();
        return sink is not null && sink.TranslateChar(ref msg, modifiers);
    }

    /// <summary>Gets whether the host, the hosted window or a sink inside it has keyboard focus.</summary>
    /// <returns><see langword="true"/> if focus is inside the host.</returns>
    protected virtual bool HasFocusWithinCore() =>
        IsKeyboardFocused || (_hwnd != 0 && _site?.ChildHasFocus(_hwnd) == true) || FocusedChildSink() is not null;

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

    /// <summary>Finds the registered sink that has focus.</summary>
    /// <returns>The sink, or null when none has focus.</returns>
    private IKeyboardInputSink? FocusedChildSink()
    {
        if (_childSites is not { } sites)
        {
            return null;
        }

        for (var i = 0; i < sites.Count; i++)
        {
            if (sites[i].Sink.HasFocusWithin())
            {
                return sites[i].Sink;
            }
        }

        return null;
    }

    /// <summary>Takes this host out of the keyboard site of the previous source and into the one of the current source.</summary>
    private void UpdateKeyboardSite()
    {
        var sink = (IKeyboardInputSink)this;
        if (sink.KeyboardInputSite is { } previous)
        {
            sink.KeyboardInputSite = null;
            previous.Unregister();
        }

        if (PresentationSource.FromVisual(this) is IKeyboardInputSink source)
        {
            sink.KeyboardInputSite = source.RegisterKeyboardInputSink(this);
        }
    }

    /// <summary>Unregisters the sinks that were registered with this host.</summary>
    private void ReleaseChildSites()
    {
        if (_childSites is not { } sites)
        {
            return;
        }

        _childSites = null;
        for (var i = sites.Count - 1; i >= 0; i--)
        {
            sites[i].Sink.KeyboardInputSite = null;
        }

        if (_keyboardInputSite is { } own)
        {
            _keyboardInputSite = null;
            own.Unregister();
        }
    }

    /// <summary>Connects a sink inside the hosted window to this host.</summary>
    /// <param name="owner">The host.</param>
    /// <param name="sink">The nested sink.</param>
    private sealed class ChildSite(HwndHost owner, IKeyboardInputSink sink) : IKeyboardInputSite
    {
        /// <inheritdoc/>
        public IKeyboardInputSink Sink => sink;

        /// <inheritdoc/>
        public void Unregister()
        {
            sink.KeyboardInputSite = null;
            _ = owner._childSites?.Remove(this);
        }

        /// <inheritdoc/>
        public bool OnNoMoreTabStops(TraversalRequest request) =>
            ((IKeyboardInputSink)owner).KeyboardInputSite is { } outer && outer.OnNoMoreTabStops(request);
    }
}

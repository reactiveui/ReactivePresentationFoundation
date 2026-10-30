// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d (WindowsBase ComponentDispatcher.cs and ComponentDispatcherThread.cs).
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Interop;

/// <summary>
/// Shares control of the message pump between components on the current thread.
/// The message pump passes keyboard messages to <see cref="RaiseThreadMessage"/>, which dispatches them to
/// <see cref="ThreadFilterMessage"/> and then, when unhandled, to <see cref="ThreadPreprocessMessage"/>.
/// All state is per thread, so each thread has its own modal count, current message and subscribers.
/// </summary>
public static class ComponentDispatcher
{
    /// <summary>The number of nested modal entries on the calling thread.</summary>
    [ThreadStatic]
    private static int _modalCount;

    /// <summary>The most recent keyboard message recorded on the calling thread.</summary>
    [ThreadStatic]
    private static MSG _currentKeyboardMessage;

    /// <summary>The idle subscribers of the calling thread.</summary>
    [ThreadStatic]
    private static EventHandler? _threadIdle;

    /// <summary>The first-chance keyboard message subscribers of the calling thread.</summary>
    [ThreadStatic]
    private static ThreadMessageEventHandler? _threadFilterMessage;

    /// <summary>The second-chance keyboard message subscribers of the calling thread.</summary>
    [ThreadStatic]
    private static ThreadMessageEventHandler? _threadPreprocessMessage;

    /// <summary>The subscribers of the calling thread notified when the first modal entry starts.</summary>
    [ThreadStatic]
    private static EventHandler? _enterThreadModal;

    /// <summary>The subscribers of the calling thread notified when the last modal entry ends.</summary>
    [ThreadStatic]
    private static EventHandler? _leaveThreadModal;

#nullable disable annotations
    /// <summary>Occurs when this thread is idle.</summary>
    [SuppressMessage("StyleSharp", "SST2304", Justification = "The WPF contract requires the ThreadMessageEventHandler-typed ComponentDispatcher events.")]
    public static event EventHandler ThreadIdle
    {
        add => _threadIdle += value;
        remove => _threadIdle -= value;
    }

    /// <summary>Occurs for each keyboard message before preprocessing, so subscribers may handle it first.</summary>
    [SuppressMessage("StyleSharp", "SST2304", Justification = "The WPF contract requires the ThreadMessageEventHandler-typed ComponentDispatcher events.")]
    public static event ThreadMessageEventHandler ThreadFilterMessage
    {
        add => _threadFilterMessage += value;
        remove => _threadFilterMessage -= value;
    }

    /// <summary>Occurs for each keyboard message the filter did not handle.</summary>
    [SuppressMessage("StyleSharp", "SST2304", Justification = "The WPF contract requires the ThreadMessageEventHandler-typed ComponentDispatcher events.")]
    public static event ThreadMessageEventHandler ThreadPreprocessMessage
    {
        add => _threadPreprocessMessage += value;
        remove => _threadPreprocessMessage -= value;
    }

    /// <summary>Occurs when a component on this thread goes modal while none was previously modal.</summary>
    public static event EventHandler EnterThreadModal
    {
        add => _enterThreadModal += value;
        remove => _enterThreadModal -= value;
    }

    /// <summary>Occurs when every component on this thread has stopped being modal.</summary>
    public static event EventHandler LeaveThreadModal
    {
        add => _leaveThreadModal += value;
        remove => _leaveThreadModal -= value;
    }

    /// <summary>Gets a value indicating whether one or more components on this thread has gone modal.</summary>
    public static bool IsThreadModal => _modalCount > 0;

    /// <summary>Gets the most recent keyboard message recorded on this thread.</summary>
    public static MSG CurrentKeyboardMessage => _currentKeyboardMessage;

    /// <summary>Gets or sets the most recent keyboard message for this thread without a permission check.</summary>
    internal static MSG UnsecureCurrentKeyboardMessage
    {
        get => _currentKeyboardMessage;
        set => _currentKeyboardMessage = value;
    }

    /// <summary>Puts a component on this thread into a modal state.</summary>
    public static void PushModal() => CriticalPushModal();

    /// <summary>Ends a modal state for a component on this thread.</summary>
    public static void PopModal() => CriticalPopModal();

    /// <summary>Raises the ThreadIdle event for this thread. The message loop calls this when it is time to do idle processing.</summary>
    public static void RaiseIdle() => _threadIdle?.Invoke(null, EventArgs.Empty);

    /// <summary>Dispatches a keyboard message through the ThreadFilterMessage and ThreadPreprocessMessage events on this thread.</summary>
    /// <param name="msg">The message that subscribers receive and may change.</param>
    /// <returns>Whether a subscriber handled the message.</returns>
    public static bool RaiseThreadMessage(ref MSG msg)
    {
        var handled = false;
        _threadFilterMessage?.Invoke(ref msg, ref handled);
        if (handled)
        {
            return true;
        }

        _threadPreprocessMessage?.Invoke(ref msg, ref handled);
        return handled;
    }
#nullable restore annotations

    /// <summary>Puts a component on this thread into a modal state without a permission check.</summary>
    internal static void CriticalPushModal()
    {
        _modalCount++;
        if (_modalCount != 1)
        {
            return;
        }

        _enterThreadModal?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>Ends a modal state for a component on this thread without a permission check.</summary>
    internal static void CriticalPopModal()
    {
        _modalCount--;
        if (_modalCount != 0)
        {
            // WPF clamps an unmatched pop to zero and raises no LeaveThreadModal for it.
            _modalCount = Math.Max(_modalCount, 0);
            return;
        }

        _leaveThreadModal?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>Adds a handler to the front of the ThreadPreprocessMessage invocation list.</summary>
    /// <param name="handler">The handler to add first.</param>
    internal static void CriticalAddThreadPreprocessMessageHandlerFirst(ThreadMessageEventHandler handler) =>
        _threadPreprocessMessage = (ThreadMessageEventHandler?)Delegate.Combine(handler, _threadPreprocessMessage);

    /// <summary>Removes the first occurrence of a handler from the ThreadPreprocessMessage invocation list.</summary>
    /// <param name="handler">The handler to remove.</param>
    internal static void CriticalRemoveThreadPreprocessMessageHandlerFirst(ThreadMessageEventHandler handler)
    {
        if (_threadPreprocessMessage is null)
        {
            return;
        }

        ThreadMessageEventHandler? remaining = null;
        var removed = false;
        foreach (var candidate in Delegate.EnumerateInvocationList(_threadPreprocessMessage))
        {
            if (!removed && candidate == handler)
            {
                removed = true;
                continue;
            }

            remaining += candidate;
        }

        _threadPreprocessMessage = remaining;
    }
}

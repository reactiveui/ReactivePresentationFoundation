// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/KeyTipService.cs.
namespace System.Windows.Controls;

#nullable disable annotations

/// <content>
/// Tells the ribbon when to take the focus for key tip mode and when to give it back. WPF declares these as two internal events whose
/// handlers return whether they took care of the focus; they are pairs of methods here, with the same weakly held listeners.
/// </content>
public partial class KeyTipService
{
    /// <summary>Adds a listener that is asked to take the focus when key tip mode was entered and the key that entered it is released.</summary>
    /// <param name="handler">The listener, which the service holds weakly.</param>
    internal void AddKeyTipEnterFocusHandler(KeyTipFocusEventHandler handler) => AddKeyTipFocusEventHandler(handler, ref _keyTipEnterFocusHandlers);

    /// <summary>Removes a listener that is asked to take the focus when key tip mode was entered.</summary>
    /// <param name="handler">The listener.</param>
    internal void RemoveKeyTipEnterFocusHandler(KeyTipFocusEventHandler handler) => RemoveKeyTipFocusEventHandler(handler, _keyTipEnterFocusHandlers);

    /// <summary>Adds a listener that is asked to restore the focus when key tip mode is left.</summary>
    /// <param name="handler">The listener, which the service holds weakly.</param>
    internal void AddKeyTipExitRestoreFocusHandler(KeyTipFocusEventHandler handler) =>
        AddKeyTipFocusEventHandler(handler, ref _keyTipExitRestoreFocusHandlers);

    /// <summary>Removes a listener that is asked to restore the focus when key tip mode is left.</summary>
    /// <param name="handler">The listener.</param>
    internal void RemoveKeyTipExitRestoreFocusHandler(KeyTipFocusEventHandler handler) =>
        RemoveKeyTipFocusEventHandler(handler, _keyTipExitRestoreFocusHandlers);

    /// <summary>Adds a listener to a list, which holds it weakly, and drops the listeners that were collected.</summary>
    /// <param name="handler">The listener.</param>
    /// <param name="handlerList">The list, which is created when it does not exist.</param>
    private void AddKeyTipFocusEventHandler(KeyTipFocusEventHandler handler, ref List<WeakReference<KeyTipFocusEventHandler>> handlerList)
    {
        lock (_focusHandlersGate)
        {
            handlerList ??= [];
            _ = handlerList.RemoveAll(static reference => !reference.TryGetTarget(out _));
            handlerList.Add(new(handler));
        }
    }

    /// <summary>Removes a listener from a list, together with the listeners that were collected.</summary>
    /// <param name="handler">The listener.</param>
    /// <param name="handlerList">The list; null when no listener was ever added.</param>
    private void RemoveKeyTipFocusEventHandler(KeyTipFocusEventHandler handler, List<WeakReference<KeyTipFocusEventHandler>> handlerList)
    {
        if (handlerList is null)
        {
            return;
        }

        lock (_focusHandlersGate)
        {
            _ = handlerList.RemoveAll(reference => !reference.TryGetTarget(out var current) || current == handler);
        }
    }

    /// <summary>Asks the listeners of a list one after the other until one of them took care of the focus.</summary>
    /// <param name="sender">The presentation source of the tree key tip mode belongs to.</param>
    /// <param name="e">The event data.</param>
    /// <param name="handlerList">The list; null when no listener was ever added.</param>
    private void RaiseKeyTipFocusEvent(object sender, EventArgs e, List<WeakReference<KeyTipFocusEventHandler>> handlerList)
    {
        if (handlerList is null)
        {
            return;
        }

        KeyTipFocusEventHandler[] handlers;
        lock (_focusHandlersGate)
        {
            _ = handlerList.RemoveAll(static reference => !reference.TryGetTarget(out _));
            handlers = new KeyTipFocusEventHandler[handlerList.Count];
            for (var index = 0; index < handlers.Length; index++)
            {
                _ = handlerList[index].TryGetTarget(out handlers[index]);
            }
        }

        foreach (var handler in handlers)
        {
            if (handler?.Invoke(sender, e) == true)
            {
                return;
            }
        }
    }
}

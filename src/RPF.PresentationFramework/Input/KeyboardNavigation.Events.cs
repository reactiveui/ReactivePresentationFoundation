// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Input/KeyboardNavigation.cs.
namespace System.Windows.Input;

/// <summary>Tells the controls that follow focus when it moved and when it entered the main focus scope.</summary>
public sealed partial class KeyboardNavigation
{
    /// <summary>The handlers of <see cref="FocusChanged"/>, held weakly.</summary>
    private readonly WeakHandlerList<EventHandler<KeyboardFocusChangedEventArgs>> _focusChangedHandlers = new();

    /// <summary>The handlers of <see cref="FocusEnterMainFocusScope"/>, held weakly.</summary>
    private readonly WeakHandlerList<EventHandler> _focusEnterMainFocusScopeHandlers = new();

    /// <summary>Occurs when keyboard focus moved to an element, or left every element; the event holds its handlers weakly.</summary>
    internal event EventHandler<KeyboardFocusChangedEventArgs> FocusChanged
    {
        add => _focusChangedHandlers.Add(value);
        remove => _focusChangedHandlers.Remove(value);
    }

    /// <summary>Occurs when keyboard focus enters the main focus scope, which is the scope of the root of the visual tree; selectors and tree views end their active selection then.</summary>
    internal event EventHandler FocusEnterMainFocusScope
    {
        add => _focusEnterMainFocusScopeHandlers.Add(value);
        remove => _focusEnterMainFocusScopeHandlers.Remove(value);
    }

    /// <summary>Announces keyboard focus that entered the main focus scope, when the focused element is in the scope of the root of its visual tree.</summary>
    /// <param name="focusTarget">The element that received focus.</param>
    internal static void UpdateFocusedElement(DependencyObject focusTarget)
    {
        var focusScope = FocusManager.GetFocusScope(focusTarget);
        if (ReferenceEquals(focusScope, focusTarget) || ContainingVisual(focusTarget) is not { } visual)
        {
            return;
        }

        var visualRoot = PresentationSource.FromVisual(visual)?.RootVisual ?? Root(visual);
        if (ReferenceEquals(focusScope, visualRoot))
        {
            Current.NotifyFocusEnterMainFocusScope(visualRoot, EventArgs.Empty);
        }
    }

    /// <summary>Tells the observers of the service that focus moved.</summary>
    /// <param name="sender">The element that received focus, or that lost it when none received it.</param>
    /// <param name="e">The data of the focus change.</param>
    internal void NotifyFocusChanged(object sender, KeyboardFocusChangedEventArgs e)
    {
        foreach (var handler in _focusChangedHandlers.GetHandlers())
        {
            handler(sender, e);
        }
    }

    /// <summary>Tells the observers of the service that focus entered the main focus scope.</summary>
    /// <param name="sender">The root of the visual tree.</param>
    /// <param name="e">The empty event data.</param>
    private void NotifyFocusEnterMainFocusScope(object sender, EventArgs e)
    {
        foreach (var handler in _focusEnterMainFocusScopeHandlers.GetHandlers())
        {
            handler(sender, e);
        }
    }
}

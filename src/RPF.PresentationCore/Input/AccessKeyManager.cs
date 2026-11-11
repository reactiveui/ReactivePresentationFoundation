// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Media;

namespace System.Windows.Input;

/// <summary>Registers access keys for input elements and raises the access-key event when a key is processed.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2451", Justification = "WPF declares AccessKeyManager as a sealed class with no accessible constructor, not as a static class.")]
public sealed class AccessKeyManager
{
    /// <summary>Identifies the routed event raised when an access key is pressed.</summary>
    public static readonly RoutedEvent AccessKeyPressedEvent = EventManager.RegisterRoutedEvent(
        "AccessKeyPressed",
        RoutingStrategy.Bubble,
        typeof(AccessKeyPressedEventHandler),
        typeof(AccessKeyManager));

    /// <summary>Stores the registered elements for each scope, keyed by access key, without keeping the scopes alive.</summary>
    private static readonly ConditionalWeakTable<object, Dictionary<string, List<IInputElement>>> Registrations = new();

    /// <summary>Synchronizes access to the registrations.</summary>
    private static readonly Lock SyncRoot = new();

    /// <summary>Initializes a new instance of the <see cref="AccessKeyManager"/> class.</summary>
    private AccessKeyManager()
    {
    }

    /// <summary>Adds a handler for the access-key event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddAccessKeyPressedHandler(DependencyObject element, AccessKeyPressedEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        RequireInputElement(element).AddHandler(AccessKeyPressedEvent, handler);
    }

    /// <summary>Removes a handler for the access-key event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveAccessKeyPressedHandler(DependencyObject element, AccessKeyPressedEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        RequireInputElement(element).RemoveHandler(AccessKeyPressedEvent, handler);
    }

    /// <summary>Reports whether an access key is registered in a scope.</summary>
    /// <param name="scope">The scope to search.</param>
    /// <param name="key">The access key.</param>
    /// <returns>Whether at least one element is registered for the key in the scope.</returns>
    public static bool IsKeyRegistered(object scope, string key)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(key);
        foreach (var element in FindRegisteredElements(key))
        {
            if (element is DependencyObject dependencyObject && !dependencyObject.CheckAccess())
            {
                continue;
            }

            if (element is UIElement uiElement && (!uiElement.IsEnabled || uiElement.Visibility != Visibility.Visible))
            {
                continue;
            }

            var args = new AccessKeyPressedEventArgs(key) { RoutedEvent = AccessKeyPressedEvent };
            RaiseOn(element, args);
            if (args.Target is not null && ReferenceEquals(args.Scope, scope))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Raises the access-key event on the elements registered for a key in a scope.</summary>
    /// <param name="scope">The scope to search.</param>
    /// <param name="key">The pressed access key.</param>
    /// <param name="isMultiple">Whether the event is raised on every registered element, rather than stopping once one handles it.</param>
    /// <returns>Whether an element handled the access key.</returns>
    public static bool ProcessKey(object scope, string key, bool isMultiple)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(key);
        var handled = false;
        foreach (var element in FindElements(scope, key))
        {
            var args = new AccessKeyPressedEventArgs(key)
            {
                RoutedEvent = AccessKeyPressedEvent,
                Scope = scope,
                Target = element as UIElement,
            };
            RaiseOn(element, args);
            handled |= args.Handled;
            if (handled && !isMultiple)
            {
                break;
            }
        }

        return handled;
    }

    /// <summary>Registers an element for an access key in the scope that contains it.</summary>
    /// <param name="key">The access key.</param>
    /// <param name="element">The element to register.</param>
    public static void Register(string key, IInputElement element)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(element);
        var scope = FindScope(element);
        lock (SyncRoot)
        {
            var keys = Registrations.GetOrCreateValue(scope);
            ref var elements = ref CollectionsMarshal.GetValueRefOrAddDefault(keys, key, out _);
            elements ??= [];
            if (!elements.Contains(element))
            {
                elements.Add(element);
            }
        }
    }

    /// <summary>Removes an element's registration for an access key.</summary>
    /// <param name="key">The access key.</param>
    /// <param name="element">The element to unregister.</param>
    public static void Unregister(string key, IInputElement element)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(element);
        var scope = FindScope(element);
        lock (SyncRoot)
        {
            if (Registrations.TryGetValue(scope, out var keys) && keys.TryGetValue(key, out var elements))
            {
                _ = elements.Remove(element);
                if (elements.Count == 0)
                {
                    _ = keys.Remove(key);
                }
            }
        }
    }

    /// <summary>Gets the scope that contains an element, which is the root of its visual tree.</summary>
    /// <param name="element">The element to locate.</param>
    /// <returns>The root of the element's visual tree, or the element when it is not visual.</returns>
    private static object FindScope(IInputElement element)
    {
        object scope = element;
        while (scope is Visual visual && visual.VisualParent is not null)
        {
            scope = visual.VisualParent;
        }

        return scope;
    }

    /// <summary>Gets a snapshot of the elements registered for a key in a scope.</summary>
    /// <param name="scope">The scope to search.</param>
    /// <param name="key">The access key.</param>
    /// <returns>The registered elements, which is empty when none are registered.</returns>
    private static IInputElement[] FindElements(object scope, string key)
    {
        lock (SyncRoot)
        {
            return Registrations.TryGetValue(scope, out var keys) && keys.TryGetValue(key, out var elements)
                ? elements.ToArray()
                : Array.Empty<IInputElement>();
        }
    }

    /// <summary>Snapshots registered sources before resolving their current routed scope and target.</summary>
    /// <param name="key">The registered mnemonic.</param>
    /// <returns>The unique registered input sources.</returns>
    private static IInputElement[] FindRegisteredElements(string key)
    {
        var result = new List<IInputElement>();
        lock (SyncRoot)
        {
            foreach (var bucket in Registrations)
            {
                if (!bucket.Value.TryGetValue(key, out var elements))
                {
                    continue;
                }

                foreach (var element in elements)
                {
                    if (!result.Contains(element))
                    {
                        result.Add(element);
                    }
                }
            }
        }

        return result.ToArray();
    }

    /// <summary>Raises a routed event on an element that can receive routed events.</summary>
    /// <param name="element">The element to raise the event on.</param>
    /// <param name="args">The event data.</param>
    private static void RaiseOn(IInputElement element, RoutedEventArgs args)
    {
        if (element is UIElement target)
        {
            target.RaiseEvent(args);
            return;
        }

        (element as ContentElement)?.RaiseEvent(args);
    }

    /// <summary>Requires the element to receive input events.</summary>
    /// <param name="element">The element to check.</param>
    /// <returns>The element as an input element.</returns>
    private static IInputElement RequireInputElement(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element as IInputElement ?? throw new ArgumentException("The element must be an input element.", nameof(element));
    }
}

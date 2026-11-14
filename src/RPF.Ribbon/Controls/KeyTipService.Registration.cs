// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/KeyTipService.cs.
using System.Windows.Controls.Ribbon;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls;

#nullable disable annotations

/// <content>Keeps track of the elements that have key tips and of the scope each of them belongs to.</content>
public partial class KeyTipService
{
    /// <summary>Registers an element that got a key tip, and releases one that lost it.</summary>
    /// <param name="d">The element.</param>
    /// <param name="e">The change of the key tip.</param>
    private static void OnKeyTipChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var isNewEmpty = string.IsNullOrEmpty((string)e.NewValue);
        if (isNewEmpty == string.IsNullOrEmpty((string)e.OldValue))
        {
            return;
        }

        if (!isNewEmpty)
        {
            RegisterKeyTipElement(d);
        }
        else if (CanUnregisterKeyTipElement(d))
        {
            UnregisterKeyTipElement(d);
        }
    }

    /// <summary>Notes that an element became a scope or stopped being one.</summary>
    /// <param name="d">The element.</param>
    /// <param name="e">The change of the flag.</param>
    private static void OnIsKeyTipScopeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ProcessKeyTipScopeChange(d, (bool)e.NewValue);

    /// <summary>Registers an element that supplies other elements with key tips, and releases one that no longer does.</summary>
    /// <param name="d">The element.</param>
    /// <param name="e">The change of the elements it supplies.</param>
    private static void OnKeyTipSourceElementsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is not null)
        {
            RegisterKeyTipElement(d);
        }
        else if (CanUnregisterKeyTipElement(d))
        {
            UnregisterKeyTipElement(d);
        }
    }

    /// <summary>Moves an element from the set of its old scope to the set of its new scope.</summary>
    /// <param name="d">The element.</param>
    /// <param name="e">The change of the scope.</param>
    private static void OnKeyTipScopeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var current = Current;
        if (e.OldValue is DependencyObject oldScope && current._scopeToElementMap.TryGetValue(oldScope, out var oldElementSet))
        {
            _ = oldElementSet?.Remove(d);
        }

        if (e.NewValue is not DependencyObject newScope)
        {
            return;
        }

        if (!current._scopeToElementMap.TryGetValue(newScope, out var newElementSet) || newElementSet is null)
        {
            newElementSet = [];
            current._scopeToElementMap.Set(newScope, newElementSet);
        }

        _ = newElementSet.Add(d);
    }

    /// <summary>Listens to an element entering and leaving the tree, which changes its scope.</summary>
    /// <param name="element">The element.</param>
    private static void HookKeyTipElementEventHandlers(DependencyObject element)
    {
        if (element is FrameworkElement fe)
        {
            fe.Loaded += OnKeyTipElementLoadedOrUnloaded;
            fe.Unloaded += OnKeyTipElementLoadedOrUnloaded;
        }
        else if (element is FrameworkContentElement fce)
        {
            fce.Loaded += OnKeyTipElementLoadedOrUnloaded;
            fce.Unloaded += OnKeyTipElementLoadedOrUnloaded;
        }
    }

    /// <summary>Stops listening to an element entering and leaving the tree.</summary>
    /// <param name="element">The element.</param>
    private static void UnhookKeyTipElementEventHandlers(DependencyObject element)
    {
        if (element is FrameworkElement fe)
        {
            fe.Loaded -= OnKeyTipElementLoadedOrUnloaded;
            fe.Unloaded -= OnKeyTipElementLoadedOrUnloaded;
        }
        else if (element is FrameworkContentElement fce)
        {
            fce.Loaded -= OnKeyTipElementLoadedOrUnloaded;
            fce.Unloaded -= OnKeyTipElementLoadedOrUnloaded;
        }
    }

    /// <summary>Starts keeping track of an element.</summary>
    /// <param name="element">The element.</param>
    private static void RegisterKeyTipElement(DependencyObject element)
    {
        AddElementForKeyTipScoping(element);
        HookKeyTipElementEventHandlers(element);
    }

    /// <summary>Stops keeping track of an element.</summary>
    /// <param name="element">The element.</param>
    private static void UnregisterKeyTipElement(DependencyObject element)
    {
        _ = Current._toBeScopedElements.Remove(element);
        element.ClearValue(KeyTipScopePropertyKey);
        UnhookKeyTipElementEventHandlers(element);
    }

    /// <summary>Checks whether an element has nothing left that needs it to be tracked.</summary>
    /// <param name="element">The element.</param>
    /// <returns>True when the element has no key tip and supplies no other elements with key tips.</returns>
    private static bool CanUnregisterKeyTipElement(DependencyObject element) =>
        string.IsNullOrEmpty(GetKeyTip(element)) && GetKeyTipAutoGenerationElements(element) is null && GetCustomSiblingKeyTipElements(element) is null;

    /// <summary>Queues an element that entered or left the tree to be assigned to its scope again.</summary>
    /// <param name="sender">The element.</param>
    /// <param name="e">The event data.</param>
    private static void OnKeyTipElementLoadedOrUnloaded(object sender, RoutedEventArgs e)
    {
        if (sender is not DependencyObject element)
        {
            return;
        }

        AddElementForKeyTipScoping(element);
    }

    /// <summary>Queues an element to be assigned to its scope.</summary>
    /// <param name="element">The element.</param>
    private static void AddElementForKeyTipScoping(DependencyObject element) => _ = Current._toBeScopedElements.Add(element);

    /// <summary>Queues the surroundings of an element whose scope flag changed to be assigned again. A flag that changed back is no change.</summary>
    /// <param name="scopeElement">The element.</param>
    /// <param name="newIsScope">The new value of the flag.</param>
    private static void ProcessKeyTipScopeChange(DependencyObject scopeElement, bool newIsScope)
    {
        var unprocessedScopes = Current._unprocessedScopes;
        if (!unprocessedScopes.TryGetValue(scopeElement, out var queuedIsScope))
        {
            unprocessedScopes.Set(scopeElement, newIsScope);
        }
        else if (queuedIsScope != newIsScope)
        {
            _ = unprocessedScopes.Remove(scopeElement);
        }
    }

    /// <summary>Makes an element belong to a scope.</summary>
    /// <param name="scopedParent">The scope; null for none.</param>
    /// <param name="element">The element.</param>
    private static void AddElementToScope(DependencyObject scopedParent, DependencyObject element) => element.SetValue(KeyTipScopePropertyKey, scopedParent);

    /// <summary>Finds the scope of an element in the visual tree.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The scope; null for an element that is not loaded.</returns>
    private static DependencyObject FindScope(DependencyObject element) => FindScope(element, true);

    /// <summary>Finds the scope of an element: the nearest ancestor that is a key tip scope, or else the root of its tree.</summary>
    /// <param name="element">The element.</param>
    /// <param name="searchVisualTreeOnly">False to follow the logical tree where the visual tree ends.</param>
    /// <returns>The scope; null for an element that is not loaded.</returns>
    private static DependencyObject FindScope(DependencyObject element, bool searchVisualTreeOnly)
    {
        var isLoaded = element switch
        {
            FrameworkElement fe => fe.IsLoaded,
            FrameworkContentElement fce => fce.IsLoaded,
            _ => false,
        };
        if (!isLoaded)
        {
            return null;
        }

        return searchVisualTreeOnly ? TreeHelper.FindVisualAncestor(element, IsScopeOrRoot) : TreeHelper.FindAncestor(element, IsScopeOrRoot);
    }

    /// <summary>Checks whether an element ends the search for a scope.</summary>
    /// <param name="d">The element.</param>
    /// <returns>True for a key tip scope and for an element without a parent.</returns>
    private static bool IsScopeOrRoot(DependencyObject d) => GetIsKeyTipScope(d) || TreeHelper.GetParent(d) is null;

    /// <summary>Assigns every element that waits for it to its scope.</summary>
    private void ProcessScoping()
    {
        HashSet<DependencyObject> processedElements = [];
        foreach (var scope in _unprocessedScopes.Keys)
        {
            // An element that became a scope takes elements from the scope it is in; one that stopped being a scope gives its elements away.
            var becameScope = _unprocessedScopes.TryGetValue(scope, out var isScope) && isScope;
            ReevaluateScopes(becameScope ? FindScope(scope) ?? scope : scope, processedElements);
        }

        _unprocessedScopes.Clear();
        foreach (var element in _toBeScopedElements)
        {
            if (processedElements.Add(element))
            {
                AddElementToScope(FindScope(element), element);
            }
        }

        _toBeScopedElements.Clear();
    }

    /// <summary>Assigns the elements of a scope again and moves the ones that now belong to another scope.</summary>
    /// <param name="scopedParent">The scope; null for none.</param>
    /// <param name="processedElements">The elements that were assigned already, which this adds to.</param>
    private void ReevaluateScopes(DependencyObject scopedParent, HashSet<DependencyObject> processedElements)
    {
        if (scopedParent is null || !_scopeToElementMap.TryGetValue(scopedParent, out var elementSet) || elementSet is null)
        {
            return;
        }

        List<(DependencyObject Element, DependencyObject Scope)> moved = [];
        foreach (var element in elementSet)
        {
            if (!processedElements.Add(element))
            {
                continue;
            }

            var newScope = FindScope(element);
            if (!ReferenceEquals(newScope, scopedParent))
            {
                moved.Add((element, newScope));
            }
        }

        foreach (var (element, scope) in moved)
        {
            AddElementToScope(scope, element);
        }
    }
}

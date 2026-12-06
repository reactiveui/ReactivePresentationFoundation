// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/TreeWalkHelper.cs (InvalidateOnResourcesChange, ResourcesChangeInfo).
namespace System.Windows;

/// <summary>Lets an element that uses none of the changed resource keys stay as it is when a theme dictionary changes, as the key filter of the tree walk of WPF does.</summary>
public partial class FrameworkElement
{
    /// <summary>Gets the number of times the element resolved its style and its resources again, which a test uses to see which elements a change reached.</summary>
    internal int ResourceRefreshCount { get; private set; }

    /// <summary>Takes a change of the resource dictionaries: an element that has nothing to look up in the changed keys keeps what it resolved, any other refreshes.</summary>
    /// <param name="arguments">The change.</param>
    private void OnResourceDictionariesChanged(EventArgs arguments)
    {
        if (arguments is ResourceMutationEventArgs { ChangedKeys: not null } change && (IsOutsideScope(change) || IsIndependentOfResources(change)))
        {
            // What the element resolved stays valid, so it is current for the new generation of the dictionaries too.
            _resourceVersion = ResourceDictionary.GetVersion();
            return;
        }

        RefreshResources();
    }

    /// <summary>Checks whether a change of the resources of one element cannot reach this element, as the tree walk of WPF starts at that element.</summary>
    /// <param name="change">The change.</param>
    /// <returns>True when the element resolved completely and its resource lookup never passes the element whose resources changed.</returns>
    private bool IsOutsideScope(ResourceMutationEventArgs change)
    {
        if (change.Scope is not { } scope || !_resourcesResolved || _refreshingResources)
        {
            return false;
        }

        for (DependencyObject? ancestor = this; ancestor is not null; ancestor = InheritanceBoundary.GetNextResourceScope(ancestor, out _))
        {
            if (ReferenceEquals(ancestor, scope))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Tells whether the last resolution of the element depends on none of the changed keys.</summary>
    /// <param name="change">The change.</param>
    /// <returns>Whether the element resolved completely, has no style, no dynamic resource and nobody that waits for its refresh, and its type has no implicit style among the changed keys.</returns>
    private bool IsIndependentOfResources(ResourceMutationEventArgs change)
    {
        if (!_resourcesResolved || _refreshingResources || !HasNoResourceDependencies())
        {
            return false;
        }

        for (var type = GetType(); type is not null && type != typeof(FrameworkElement); type = type.BaseType)
        {
            if (change.Contains(type))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Tells whether the element takes nothing from the resources: no style, no setter or trigger value, no resource expression and no observer of its refresh.</summary>
    /// <returns>Whether the element has no resource dependency except its implicit style key.</returns>
    private bool HasNoResourceDependencies() =>
        HasNoStyleDependencies()
        && _resourceReferences.Count == 0
        && _templateResourceReferences.Count == 0
        && !HasExplicitStyleValue()
        && _logicalOwnership?.MentorResourcesChanged is null;

    /// <summary>Tells whether the element observes no style and has no property or trigger value that a style or a trigger set.</summary>
    /// <returns>Whether nothing of the style reaches the element.</returns>
    private bool HasNoStyleDependencies() =>
        _observedStyle is null
        && _triggerEvaluator is null
        && _themeTriggerEvaluator is null
        && _styledProperties.Count == 0
        && _triggeredProperties.Count == 0
        && _styleSetterValues.Count == 0
        && _styleTriggerValues.Count == 0;
}

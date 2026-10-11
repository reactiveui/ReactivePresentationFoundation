// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Resolves named binding sources and observes their ancestor scopes.</summary>
internal sealed partial class BindingValueObserver
{
    /// <summary>Retains only the scopes observed by an ElementName binding.</summary>
    private List<FrameworkElement>? _nameScopes;

    /// <summary>
    /// Finds the visual that holds the names a name lookup continues with. Popup children continue at the popup; a content root continues
    /// at its logical owner when it is unmaterialized or hosted by that owner's template.
    /// </summary>
    /// <param name="visual">The visual the lookup has reached.</param>
    /// <returns>The next visual, or null at the top.</returns>
    private static Visual? NextNameScopeVisual(Visual visual) => visual switch
    {
        FrameworkElement { Parent: Controls.Primitives.Popup popup } => popup,
        FrameworkElement { Parent: ContentControl owner, ParentVisual: FrameworkElement presenter } element
            when ReferenceEquals(owner.Content, element) && ReferenceEquals(presenter.RawTemplatedParent, owner) => owner,
        { ParentVisual: { } parent } => parent,
        FrameworkElement { Parent: ContentControl owner } element when ReferenceEquals(owner.Content, element) => owner,
        _ => null,
    };

    /// <summary>Resolves the selected binding source.</summary>
    /// <returns>The source object, or null while a named source is unavailable.</returns>
    private object? ResolveSource()
    {
        if (_target is not FrameworkElement)
        {
            return ResolveNonvisualSource();
        }

        if (TryResolveFixedSource(out var fixedSource))
        {
            return fixedSource;
        }

        if (string.IsNullOrEmpty(_binding.ElementName))
        {
            ClearNameSubscriptions();
            return ResolveRelativeSource();
        }

        return ResolveElementName(_binding.ElementName);
    }

    /// <summary>Looks the named source up from the target, or from the mentor of a nonvisual target.</summary>
    /// <param name="name">The element name.</param>
    /// <returns>The named element, or null while it is unavailable.</returns>
    private object? ResolveElementName(string name)
    {
        ClearRelativeSubscriptions();
        RefreshNameScopes();
        var owner = ContextTarget.RawTemplatedParent;
        for (Visual? visual = ContextTarget; visual is not null; visual = NextNameScopeVisual(visual))
        {
            if (visual is not FrameworkElement scope)
            {
                continue;
            }

            if (!ReferenceEquals(scope.RawTemplatedParent, owner))
            {
                // The target is a part of a template and sits inside the template of another part, such as the presenter of a scroll
                // viewer: those parts hold no names of its template, which continues above them.
                if (owner is not null)
                {
                    continue;
                }

                break;
            }

            if (scope.FindBindingName(name, owner) is { } named)
            {
                return named;
            }

            if (NameScope.GetNameScope(scope) is not null)
            {
                break;
            }
        }

        return null;
    }

    /// <summary>Retains subscriptions while the visual ancestor chain is unchanged.</summary>
    private void RefreshNameScopes()
    {
        var index = 0;
        var unchanged = _nameScopes is not null;
        for (Visual? visual = ContextTarget; visual is not null; visual = NextNameScopeVisual(visual))
        {
            if (visual is FrameworkElement element)
            {
                unchanged &= IsObservedScope(index, element);
                index++;
            }
        }

        if (unchanged && _nameScopes?.Count == index)
        {
            return;
        }

        ClearNameSubscriptions();
        _nameScopes ??= [];
        for (Visual? visual = ContextTarget; visual is not null; visual = NextNameScopeVisual(visual))
        {
            if (visual is FrameworkElement element)
            {
                _nameScopes.Add(element);
                element.NamesChanged += ContextChanged;
                element.NameScopeParentChanged += ContextChanged;
            }
        }
    }

    /// <summary>Checks whether an ancestor retains its observed position.</summary>
    /// <param name="index">The ancestor position.</param>
    /// <param name="element">The current ancestor.</param>
    /// <returns>True when the existing subscription observes this ancestor.</returns>
    private bool IsObservedScope(int index, FrameworkElement element) =>
        _nameScopes is not null && index < _nameScopes.Count && ReferenceEquals(_nameScopes[index], element);

    /// <summary>Detaches scope observers when the binding is replaced or disposed.</summary>
    private void ClearNameSubscriptions()
    {
        if (_nameScopes is null)
        {
            return;
        }

        foreach (var scope in _nameScopes)
        {
            scope.NamesChanged -= ContextChanged;
            scope.NameScopeParentChanged -= ContextChanged;
        }

        _nameScopes.Clear();
    }
}

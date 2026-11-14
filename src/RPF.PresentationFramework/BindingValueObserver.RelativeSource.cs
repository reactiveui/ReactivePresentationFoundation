// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Resolves relative sources against the retained parent and item occurrence models.</summary>
internal sealed partial class BindingValueObserver
{
    /// <summary>Retains parent observers only for tree-dependent modes.</summary>
    private List<FrameworkElement>? _relativeScopes;

    /// <summary>Retains a weak receiver for ancestor and collection events.</summary>
    private RelativeContextSubscription? _relativeContext;

    /// <summary>Retains the currently selected occurrence owner.</summary>
    private ItemsControl? _relativeItems;

    /// <summary>Distinguishes a preceding null item from an unavailable occurrence.</summary>
    private bool _hasPreviousData;

    /// <summary>Retains the explicit ancestor source selected when this observer first attaches successfully.</summary>
    private DependencyObject? _ancestorSource;

    /// <summary>Selects visual ancestry before falling back to logical ownership.</summary>
    /// <param name="element">The child whose parent is required.</param>
    /// <returns>The current relative-source parent.</returns>
    private static DependencyObject? RelativeParent(DependencyObject element) => element switch
    {
        Visual { VisualParent: { } visualParent } => visualParent,
        FrameworkElement framework => framework.Parent,
        _ => null,
    };

    /// <summary>Finds the generated group owning an item host, including templated hosts.</summary>
    /// <param name="host">The host whose visual ancestors are inspected.</param>
    /// <returns>The owning items control, or null.</returns>
    private static ItemsControl? FindGroupOwner(DependencyObject host)
    {
        for (var ancestor = RelativeParent(host); ancestor is not null; ancestor = RelativeParent(ancestor))
        {
            if (ancestor is GroupItem { Owner: { } owner })
            {
                return owner;
            }
        }

        return null;
    }

    /// <summary>Captures relative invalidation authority without adding ordinary observer fields.</summary>
    /// <returns>The tree-dependent revision, or null for other source modes.</returns>
    private SourceRevision? CaptureRelativeSourceRevision()
    {
        if (_target is FrameworkElement && _binding.RelativeSource?.Mode is RelativeSourceMode.FindAncestor or RelativeSourceMode.PreviousData)
        {
            _relativeContext ??= new(this);
        }

        return new(_relativeContext?.Revision, _pathRevision);
    }

    /// <summary>Checks disposal, path refresh and tree-dependent source authority.</summary>
    /// <param name="revision">The optional captured source revision.</param>
    /// <returns>Whether this operation may still publish or retire owned slots.</returns>
    private bool IsCurrentRelativeSource(SourceRevision? revision) => !_disposed &&
        (revision is null || (revision.Value.Relative == _relativeContext?.Revision && revision.Value.Path == _pathRevision));

    /// <summary>Dispatches each relative mode to its actual source producer.</summary>
    /// <returns>The source object, or null when unavailable.</returns>
    private object? ResolveRelativeSource()
    {
        var relative = _binding.RelativeSource;
        _hasPreviousData = false;
        if (relative is null || relative.Mode is RelativeSourceMode.Self or RelativeSourceMode.TemplatedParent)
        {
            ClearRelativeSubscriptions();
            return relative?.Mode switch
            {
                RelativeSourceMode.Self => _target,
                RelativeSourceMode.TemplatedParent => ContextTarget.TemplatedParent,
                _ => _usesVisualParentContext ? ResolveVisualParentContext() : ContextTarget.DataContext,
            };
        }

        if (relative.Mode == RelativeSourceMode.FindAncestor)
        {
            SetRelativeItems(null);
            if (_ancestorSource is not null)
            {
                return _ancestorSource;
            }

            var ancestor = FindRelativeAncestor(relative);
            if (ancestor is not null)
            {
                // WPF attaches its path worker to this explicit source, independently of later tree changes.
                _ancestorSource = ancestor;
                ClearRelativeScopes();
                return ancestor;
            }

            RefreshRelativeScopes();
            return null;
        }

        RefreshRelativeScopes();
        return FindPreviousData();
    }

    /// <summary>Finds the specified occurrence among assignable ancestor types.</summary>
    /// <param name="relative">The required type and matching occurrence.</param>
    /// <returns>The matching ancestor, or null.</returns>
    private DependencyObject? FindRelativeAncestor(RelativeSource relative)
    {
        var remaining = relative.AncestorLevel;
        for (var ancestor = RelativeParent(_target); ancestor is not null; ancestor = RelativeParent(ancestor))
        {
            if (relative.AncestorType?.IsInstanceOfType(ancestor) != true)
            {
                continue;
            }

            remaining--;
            if (remaining == 0)
            {
                return ancestor;
            }
        }

        return null;
    }

    /// <summary>Finds the preceding data item using committed source occurrence positions.</summary>
    /// <returns>The preceding item, including null when that is the actual item.</returns>
    private object? FindPreviousData()
    {
        for (DependencyObject? container = _target; container is not null; container = RelativeParent(container))
        {
            if (TryFindDirectPreviousData(container, out var item) || TryFindGroupedPreviousData(container, out item))
            {
                return item;
            }
        }

        SetRelativeItems(null);
        return null;
    }

    /// <summary>Resolves an occurrence hosted directly by an items control.</summary>
    /// <param name="candidate">The possible item container.</param>
    /// <param name="item">The preceding item, when present.</param>
    /// <returns>Whether the candidate belongs to a direct items host.</returns>
    private bool TryFindDirectPreviousData(DependencyObject candidate, out object? item)
    {
        item = null;
        if (candidate is not UIElement itemContainer || RelativeParent(candidate) is not { } host || RelativeParent(host) is not ItemsControl owner
            || !owner.IsRelativeSourceHost(host))
        {
            return false;
        }

        SetRelativeItems(owner);
        _hasPreviousData = owner.TryGetPreviousItem(itemContainer, out item);
        return true;
    }

    /// <summary>Resolves a group-local occurrence through default or templated group hosts.</summary>
    /// <param name="candidate">The possible leaf container.</param>
    /// <param name="item">The preceding item, when present.</param>
    /// <returns>Whether the candidate belongs to a grouped items host.</returns>
    private bool TryFindGroupedPreviousData(DependencyObject candidate, out object? item)
    {
        item = null;
        if (candidate is not UIElement groupedContainer || RelativeParent(candidate) is not StackPanel groupHost
            || FindGroupOwner(groupHost) is not { } owner || owner.RelativeSourceIndexFromContainer(groupedContainer) < 0)
        {
            return false;
        }

        SetRelativeItems(owner);
        var groupIndex = groupHost.Children.IndexOf(groupedContainer);
        _hasPreviousData = groupIndex >= 1 && owner.TryGetPreviousItem(groupedContainer, out item);
        return true;
    }

    /// <summary>Retains subscriptions while the selected parent route is unchanged.</summary>
    private void RefreshRelativeScopes()
    {
        if (HasCurrentRelativeScopes())
        {
            return;
        }

        ClearRelativeScopes();
        _relativeScopes ??= [];
        _relativeContext ??= new(this);
        for (DependencyObject? element = _target; element is not null; element = RelativeParent(element))
        {
            if (element is not FrameworkElement framework)
            {
                continue;
            }

            _relativeScopes.Add(framework);
            framework.NameScopeParentChanged += _relativeContext.ParentChanged;
        }
    }

    /// <summary>Checks parent identities without allocating a replacement route.</summary>
    /// <returns>Whether every existing parent observer remains current.</returns>
    private bool HasCurrentRelativeScopes()
    {
        var index = 0;
        var unchanged = _relativeScopes is not null;
        for (DependencyObject? element = _target; element is not null; element = RelativeParent(element))
        {
            if (element is FrameworkElement)
            {
                unchanged &= _relativeScopes is not null && index < _relativeScopes.Count && ReferenceEquals(_relativeScopes[index], element);
                index++;
            }
        }

        return unchanged && _relativeScopes?.Count == index;
    }

    /// <summary>Moves collection observation to the current item owner.</summary>
    /// <param name="owner">The occurrence owner, or null to detach.</param>
    private void SetRelativeItems(ItemsControl? owner)
    {
        if (ReferenceEquals(owner, _relativeItems))
        {
            return;
        }

        if (_relativeItems is not null)
        {
            _relativeContext!.ClearItemRegistration();
        }

        _relativeItems = owner;
        if (owner is null)
        {
            return;
        }

        _relativeContext ??= new(this);
        _relativeContext.SetItemRegistration(owner.RegisterRelativeSource(_relativeContext.ParentChanged));
    }

    /// <summary>Detaches every observer on the preceding parent route.</summary>
    private void ClearRelativeScopes()
    {
        if (_relativeScopes is null)
        {
            return;
        }

        foreach (var element in _relativeScopes)
        {
            element.NameScopeParentChanged -= _relativeContext!.ParentChanged;
        }

        _relativeScopes.Clear();
    }

    /// <summary>Retires both parent and item occurrence subscriptions.</summary>
    private void ClearRelativeSubscriptions()
    {
        _hasPreviousData = false;
        SetRelativeItems(null);
        ClearRelativeScopes();
    }

    /// <summary>Keeps an observed owner from retaining a detached binding target.</summary>
    /// <param name="observer">The weakly observed binding source resolver.</param>
    private sealed class RelativeContextSubscription(BindingValueObserver observer)
    {
        /// <summary>Does not let a long-lived owner retain a detached target.</summary>
        private readonly WeakReference<BindingValueObserver> _observer = new(observer);

        /// <summary>Retains only the currently owned occurrence subscription.</summary>
        private ItemsControl.RelativeSourceRegistration? _itemRegistration;

        /// <summary>Gets the latest accepted parent or occurrence invalidation revision.</summary>
        internal ulong Revision { get; private set; }

        /// <summary>Stores the identity captured by this occurrence subscription.</summary>
        /// <param name="registration">The newly registered identity.</param>
        internal void SetItemRegistration(ItemsControl.RelativeSourceRegistration registration) => _itemRegistration = registration;

        /// <summary>Retires the current identity before any removal callbacks can run.</summary>
        internal void ClearItemRegistration()
        {
            var registration = _itemRegistration;
            _itemRegistration = null;
            registration?.Dispose();
        }

        /// <summary>Refreshes the source after parent changes or item realization.</summary>
        /// <param name="sender">The event producer.</param>
        /// <param name="args">The context notification.</param>
        internal void ParentChanged(object? sender, EventArgs args)
        {
            if (_observer.TryGetTarget(out var target))
            {
                Revision = unchecked(Revision + 1);
                target.ContextChanged(sender, args);
            }
            else if (sender is FrameworkElement element)
            {
                element.NameScopeParentChanged -= ParentChanged;
                if (element is ItemsControl)
                {
                    ClearItemRegistration();
                }
            }
        }
    }
}

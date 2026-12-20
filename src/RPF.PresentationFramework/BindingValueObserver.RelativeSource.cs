// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Resolves relative sources against the retained parent and item occurrence models.</summary>
internal sealed partial class BindingValueObserver
{
    /// <summary>Retains parent observers only for tree-dependent modes.</summary>
    private List<FrameworkElement>? _relativeScopes;

    /// <summary>Retains a weak receiver for parent and predecessor events.</summary>
    private RelativeContextSubscription? _relativeContext;

    /// <summary>Weakly retains the visual sibling that supplied the previous data context at attachment.</summary>
    private WeakReference<FrameworkElement>? _previousDataContext;

    /// <summary>Distinguishes an attached null context from a pending lookup.</summary>
    private bool _previousDataAttached;

    /// <summary>Retains the explicit ancestor source selected when this observer first attaches successfully.</summary>
    private DependencyObject? _ancestorSource;

    /// <summary>Resolves the visual sibling whose data context a previous-data source reads, as WPF does for the context element of such a binding.</summary>
    /// <param name="sibling">The sibling, or null when the source has no predecessor.</param>
    /// <returns>False while the predecessor cannot be determined yet or when the source is not a previous-data source; otherwise true.</returns>
    internal bool TryGetPreviousDataElement(out FrameworkElement? sibling)
    {
        sibling = null;
        if (_disposed || _binding.RelativeSource?.Mode != RelativeSourceMode.PreviousData)
        {
            return false;
        }

        if (!_previousDataAttached)
        {
            _ = CaptureRelativeSourceRevision();
            _ = ResolvePreviousData();
            if (!_previousDataAttached)
            {
                return false;
            }
        }

        if (_previousDataContext is not null && _previousDataContext.TryGetTarget(out var attached))
        {
            sibling = attached;
        }

        return true;
    }

    /// <summary>Selects visual ancestry before falling back to logical ownership.</summary>
    /// <param name="element">The child whose parent is required.</param>
    /// <returns>The current relative-source parent.</returns>
    private static DependencyObject? RelativeParent(DependencyObject element) => element switch
    {
        Visual { ParentVisual: { } visualParent } => visualParent,
        FrameworkElement framework => framework.Parent,
        _ => null,
    };

    /// <summary>Selects the parent of a node on the inheritance-context route that a non-element target follows, as WPF does for a target that is neither a visual nor an element.</summary>
    /// <param name="node">The node whose parent is required.</param>
    /// <returns>The visual or logical parent, else the inheritance context.</returns>
    private static DependencyObject? GetInheritanceParent(DependencyObject node) => node switch
    {
        FrameworkContentElement content => content.Parent ?? content.InheritanceContext,
        FrameworkElement or Visual => RelativeParent(node) ?? node.InheritanceContext,
        _ => node.InheritanceContext,
    };

    /// <summary>Finds the nearest local data scope, skipping a presenter that forwards its owner's context.</summary>
    /// <param name="target">The target whose containing data scope is required.</param>
    /// <returns>The scope, or null if it is not available yet.</returns>
    private static FrameworkElement? FindPreviousDataScope(DependencyObject target)
    {
        for (DependencyObject? element = target; element is not null; element = RelativeParent(element))
        {
            if (element is not FrameworkElement child || !HasPreviousDataScope(child))
            {
                continue;
            }

            var scope = ForwardDataScope(child);
            if (HasPreviousDataScope(scope))
            {
                return scope;
            }

            element = scope;
        }

        return null;
    }

    /// <summary>
    /// Follows the owners that only forward the context of a scope: a factory root to its presenter, and a presenter to the content control
    /// that templates it, which shares the same context as in WPF.
    /// </summary>
    /// <param name="scope">The local data scope.</param>
    /// <returns>The outermost owner sharing the context, which has no local context itself when the search must continue above it.</returns>
    private static FrameworkElement ForwardDataScope(FrameworkElement scope)
    {
        while (FindForwardingDataScope(scope) is { } parent && AreSourceItemsEqual(scope.DataContext, parent.DataContext))
        {
            scope = parent;
            if (!HasPreviousDataScope(scope))
            {
                break;
            }
        }

        return scope;
    }

    /// <summary>Finds the owner of a framework-provided or portable factory data context.</summary>
    /// <param name="child">The element whose scope may forward its owner's data context.</param>
    /// <returns>The possible forwarding owner.</returns>
    private static FrameworkElement? FindForwardingDataScope(FrameworkElement child) => child switch
    {
        ContentPresenter { TemplatedParent: ContentControl or HeaderedItemsControl } presenter => (FrameworkElement)presenter.TemplatedParent!,
        { ParentVisual: (ContentControl or ContentPresenter) and FrameworkElement owner } when DataTemplate.GetContentTemplate(child) is { Factory: not null, HasCompiledFactory: false } => owner,
        _ => RelativeParent(child) as Controls.Primitives.GridViewRowPresenterBase,
    };

    /// <summary>Checks whether the data context is provided by this element.</summary>
    /// <param name="element">The source scope candidate.</param>
    /// <returns>Whether the context comes from this element's own effective value.</returns>
    private static bool HasPreviousDataScope(FrameworkElement element)
    {
        var source = DependencyPropertyHelper.GetValueSource(element, FrameworkElement.DataContextProperty);
        return source.BaseValueSource switch
        {
            BaseValueSource.Inherited => false,
            BaseValueSource.Default => source.IsExpression || source.IsAnimated || source.IsCoerced || source.IsCurrent,
            _ => true,
        };
    }

    /// <summary>Finds the predecessor from a finalized items host, or accepts a null context outside one.</summary>
    /// <param name="scope">The current data scope.</param>
    /// <param name="sibling">The previous visual sibling when one exists.</param>
    /// <returns>Whether the scope is settled enough to attach.</returns>
    private static bool TryFindPreviousSibling(FrameworkElement scope, out FrameworkElement? sibling)
    {
        sibling = null;
        var host = scope.ParentVisual;
        if (host is null || ItemsControl.GetItemsOwner(host) is not { } owner)
        {
            return true;
        }

        // Group construction temporarily places the leaf containers in the flat host.
        if (owner.IsGrouping && scope is not GroupItem && owner.IsRelativeSourceHost(host))
        {
            return false;
        }

        sibling = FindPreviousSibling(host, scope);
        return true;
    }

    /// <summary>Finds the preceding child in the actual visual host.</summary>
    /// <param name="host">The visual parent of the current data scope.</param>
    /// <param name="scope">The current data scope.</param>
    /// <returns>The previous sibling, or null if there is none.</returns>
    private static FrameworkElement? FindPreviousSibling(Visual host, Visual scope)
    {
        Visual? previous = null;
        foreach (var child in host.VisualChildren)
        {
            if (ReferenceEquals(child, scope))
            {
                return previous as FrameworkElement;
            }

            previous = child;
        }

        return null;
    }

    /// <summary>Selects the parent that the current relative search follows from a node.</summary>
    /// <param name="node">The node whose parent is required.</param>
    /// <returns>The next node of the route, or null at its end.</returns>
    private DependencyObject? NextRelative(DependencyObject node) =>
        _binding.RelativeSource?.Mode == RelativeSourceMode.FindAncestor ? GetInheritanceParent(node) : RelativeParent(node);

    /// <summary>Captures relative invalidation authority without adding ordinary observer fields.</summary>
    /// <returns>The tree-dependent revision, or null for other source modes.</returns>
    private SourceRevision? CaptureRelativeSourceRevision()
    {
        if (_binding.RelativeSource?.Mode is RelativeSourceMode.FindAncestor or RelativeSourceMode.PreviousData)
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

        return ResolvePreviousData();
    }

    /// <summary>Finds the specified occurrence among assignable ancestor types.</summary>
    /// <param name="relative">The required type and matching occurrence.</param>
    /// <returns>The matching ancestor, or null.</returns>
    private DependencyObject? FindRelativeAncestor(RelativeSource relative)
    {
        var remaining = relative.AncestorLevel;
        for (var ancestor = NextRelative(_target); ancestor is not null; ancestor = NextRelative(ancestor))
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

    /// <summary>Resolves the previous visual sibling once and subsequently reads its data context.</summary>
    /// <returns>The selected data, or null when none is available.</returns>
    private object? ResolvePreviousData()
    {
        if (_previousDataAttached)
        {
            return ReadAttachedPreviousData();
        }

        var revision = new SourceRevision(_relativeContext?.Revision, _pathRevision);
        RefreshRelativeScopes();
        if (FindPreviousDataScope(RelativeStart) is not { } scope || !CanAttachPreviousData(scope) ||
            !TryFindPreviousSibling(scope, out var sibling) || !IsCurrentRelativeSource(revision))
        {
            return null;
        }

        AttachPreviousData(sibling);
        return sibling?.DataContext;
    }

    /// <summary>Reads the attached context without looking up a new predecessor.</summary>
    /// <returns>The active source or the disconnected-item sentinel.</returns>
    private object? ReadAttachedPreviousData()
    {
        if (_previousDataContext is null)
        {
            return null;
        }

        return _previousDataContext.TryGetTarget(out var previous) ? previous.DataContext : ContentControl.DisconnectedItem;
    }

    /// <summary>Waits for generated wrappers to join their host and defers other scopes until data binding runs.</summary>
    /// <param name="scope">The nearest local data scope.</param>
    /// <returns>Whether the context can be attached now.</returns>
    private bool CanAttachPreviousData(FrameworkElement scope)
    {
        var item = scope.ReadLocalValue(ItemContainerGenerator.ItemForItemContainerProperty);
        if (!ReferenceEquals(item, DependencyProperty.UnsetValue) && !ReferenceEquals(item, scope))
        {
            return scope.ParentVisual is not null;
        }

        if (_relativeContext!.CanAttachPreviousData)
        {
            return true;
        }

        _relativeContext.QueuePreviousDataAttachment(_target.Dispatcher);
        return false;
    }

    /// <summary>Records the initial predecessor and retires the pending tree observers.</summary>
    /// <param name="sibling">The selected sibling, or null when no predecessor exists.</param>
    private void AttachPreviousData(FrameworkElement? sibling)
    {
        _previousDataAttached = true;
        if (sibling is not null)
        {
            _previousDataContext = new(sibling);
            sibling.PreviousDataContextChanged += _relativeContext!.DataContextChanged;
        }

        ContextTarget.DataContextChanged -= ContextChanged;
        ClearRelativeScopes();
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
        for (DependencyObject? element = RelativeStart; element is not null; element = NextRelative(element))
        {
            if (element is not FrameworkElement framework)
            {
                continue;
            }

            _relativeScopes.Add(framework);
            framework.NameScopeParentChanged += _relativeContext.ParentChangedHandler;
            if (_binding.RelativeSource?.Mode == RelativeSourceMode.FindAncestor)
            {
                // The ancestor search continues through the inheritance context of an element without a parent, such as the content of a brush.
                framework.InheritanceContextChanged += _relativeContext.ParentChangedHandler;
            }
        }
    }

    /// <summary>Checks parent identities without allocating a replacement route.</summary>
    /// <returns>Whether every existing parent observer remains current.</returns>
    private bool HasCurrentRelativeScopes()
    {
        var index = 0;
        var unchanged = _relativeScopes is not null;
        for (DependencyObject? element = RelativeStart; element is not null; element = NextRelative(element))
        {
            if (element is FrameworkElement)
            {
                unchanged &= _relativeScopes is not null && index < _relativeScopes.Count && ReferenceEquals(_relativeScopes[index], element);
                index++;
            }
        }

        return unchanged && _relativeScopes?.Count == index;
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
            element.NameScopeParentChanged -= _relativeContext!.ParentChangedHandler;
            element.InheritanceContextChanged -= _relativeContext.ParentChangedHandler;
        }

        _relativeScopes.Clear();
    }

    /// <summary>Retires both pending parent and attached predecessor subscriptions.</summary>
    private void ClearRelativeSubscriptions()
    {
        if (_previousDataContext?.TryGetTarget(out var context) == true)
        {
            context.PreviousDataContextChanged -= _relativeContext!.DataContextChanged;
        }

        _previousDataContext = null;
        _previousDataAttached = false;
        ClearRelativeScopes();
    }

    /// <summary>Keeps an observed owner from retaining a detached binding target.</summary>
    /// <param name="observer">The weakly observed binding source resolver.</param>
    private sealed class RelativeContextSubscription(BindingValueObserver observer)
    {
        /// <summary>Does not let a long-lived owner retain a detached target.</summary>
        private readonly WeakReference<BindingValueObserver> _observer = new(observer);

        /// <summary>Whether the observer already queued its deferred attachment.</summary>
        private bool _attachmentQueued;

        /// <summary>Gets the latest accepted parent or predecessor invalidation revision.</summary>
        internal ulong Revision { get; private set; }

        /// <summary>Gets whether the deferred attempt may attach to an application-supplied data scope.</summary>
        internal bool CanAttachPreviousData { get; private set; }

        /// <summary>Gets the one delegate of <see cref="ParentChanged"/>, so that adding and removing the handler on each element of a route allocates nothing.</summary>
        internal EventHandler ParentChangedHandler => field ??= ParentChanged;

        /// <summary>Queues one owner-thread retry for an application-supplied data scope.</summary>
        /// <param name="dispatcher">The binding target's dispatcher.</param>
        internal void QueuePreviousDataAttachment(Threading.Dispatcher dispatcher)
        {
            if (_attachmentQueued)
            {
                return;
            }

            _attachmentQueued = true;
            _ = dispatcher.BeginInvoke(RetryPreviousDataAttachment, Threading.DispatcherPriority.DataBind);
        }

        /// <summary>Refreshes only from the selected predecessor and removes retired receivers.</summary>
        /// <param name="sender">The predecessor.</param>
        /// <param name="args">The accepted data context change.</param>
        internal void DataContextChanged(object? sender, EventArgs args)
        {
            if (sender is not FrameworkElement context)
            {
                return;
            }

            if (!_observer.TryGetTarget(out var target) || target._disposed)
            {
                context.PreviousDataContextChanged -= DataContextChanged;
                return;
            }

            if (target._previousDataContext?.TryGetTarget(out var previous) != true || !ReferenceEquals(context, previous))
            {
                return;
            }

            Revision = unchecked(Revision + 1);
            target.ContextChanged(sender, args);
        }

        /// <summary>Refreshes a pending source after a parent change.</summary>
        /// <param name="sender">The event producer.</param>
        /// <param name="args">The context notification.</param>
        private void ParentChanged(object? sender, EventArgs args)
        {
            if (!_observer.TryGetTarget(out var target) || target._disposed)
            {
                if (sender is FrameworkElement element)
                {
                    element.NameScopeParentChanged -= ParentChangedHandler;
                    element.InheritanceContextChanged -= ParentChangedHandler;
                }

                return;
            }

            if (target._ancestorSource is not null || target._previousDataAttached)
            {
                return;
            }

            Revision = unchecked(Revision + 1);
            target.ContextChanged(sender, args);
        }

        /// <summary>Attempts initial attachment once the dispatcher begins processing data binding work.</summary>
        private void RetryPreviousDataAttachment()
        {
            CanAttachPreviousData = true;
            ParentChanged(null, EventArgs.Empty);
        }
    }
}

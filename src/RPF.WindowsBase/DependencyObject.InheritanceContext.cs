// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Coordinates inheritance mentors and ancestry change notifications.</summary>
public partial class DependencyObject
{
    /// <summary>Guards a context walk against cycles and reentrant descendant notification.</summary>
    private bool _notifyingInheritanceContext;

    /// <summary>Remembers a fresh change received during a context walk.</summary>
    private bool _pendingInheritanceContextNotification;

    /// <summary>Identifies the active replacement for each callback-bearing child transfer.</summary>
    private Dictionary<DependencyProperty, object>? _freezableChildTransfers;

    /// <summary>Occurs when this object's inheritance mentor or its ancestry changes.</summary>
    internal event EventHandler? InheritanceContextChanged;

    /// <summary>Gets the inheritance mentor accepted by this object.</summary>
    internal virtual DependencyObject? InheritanceContext => null;

    /// <summary>Gets whether the object has permanently acquired ambiguous mentors.</summary>
    internal virtual bool HasMultipleInheritanceContexts => false;

    /// <summary>Gets or sets whether this object can mentor an inheritance child.</summary>
    internal bool CanBeInheritanceContext { get; set; } = true;

    /// <summary>Gets or sets whether this object's inheritance context is sealed.</summary>
    internal bool IsInheritanceContextSealed { get; set; }

    /// <summary>Releases mutable context listeners when a Freezable is published.</summary>
    internal void ClearInheritanceContextListeners() => InheritanceContextChanged = null;

    /// <summary>Offers this object as the value's inheritance context.</summary>
    /// <param name="value">The potential inheritance child.</param>
    /// <param name="property">The optional ownership property.</param>
    /// <returns>Whether the child acquired this context.</returns>
    internal bool ProvideSelfAsInheritanceContext(DependencyObject? value, DependencyProperty? property)
    {
        if (value is null || !ShouldProvideInheritanceContext(value, property) ||
            (value is not Freezable && (!CanBeInheritanceContext || value.IsInheritanceContextSealed)))
        {
            return false;
        }

        var previous = value.InheritanceContext;
        value.AddInheritanceContext(this, property);
        return ReferenceEquals(value.InheritanceContext, this) && !ReferenceEquals(previous, this);
    }

    /// <summary>Withdraws this object's inheritance context from a value.</summary>
    /// <param name="value">The former inheritance child.</param>
    /// <param name="property">The optional ownership property.</param>
    /// <returns>Whether the child lost this context.</returns>
    internal bool RemoveSelfAsInheritanceContext(DependencyObject? value, DependencyProperty? property)
    {
        if (value is null || !ShouldProvideInheritanceContext(value, property) ||
            (value is not Freezable && (!CanBeInheritanceContext || value.IsInheritanceContextSealed)))
        {
            return false;
        }

        var previous = value.InheritanceContext;
        value.RemoveInheritanceContext(this, property);
        return ReferenceEquals(previous, this) && !ReferenceEquals(value.InheritanceContext, this);
    }

    /// <summary>Accepts an inheritance context in subclasses that support mentoring.</summary>
    /// <param name="context">The potential mentor.</param>
    /// <param name="property">The optional ownership property.</param>
    internal virtual void AddInheritanceContext(DependencyObject context, DependencyProperty? property)
    {
    }

    /// <summary>Removes an inheritance context in subclasses that support mentoring.</summary>
    /// <param name="context">The former mentor.</param>
    /// <param name="property">The optional ownership property.</param>
    internal virtual void RemoveInheritanceContext(DependencyObject context, DependencyProperty? property)
    {
    }

    /// <summary>Determines whether this owner offers inheritance context to a value.</summary>
    /// <param name="target">The potential child.</param>
    /// <param name="property">The optional ownership property.</param>
    /// <returns>Whether an offer is permitted.</returns>
    internal virtual bool ShouldProvideInheritanceContext(DependencyObject target, DependencyProperty? property) => true;

    /// <summary>Notifies listeners and locally owned descendants of an ancestry change.</summary>
    /// <param name="args">The change arguments.</param>
    internal void OnInheritanceContextChanged(EventArgs args)
    {
        var walk = args as InheritanceContextWalk ?? new InheritanceContextWalk();
        if (walk.Active.Contains(this))
        {
            return;
        }

        if (_notifyingInheritanceContext)
        {
            _pendingInheritanceContextNotification = true;
            return;
        }

        _notifyingInheritanceContext = true;
        _ = walk.Active.Add(this);
        try
        {
            DependencyObject? previous;
            do
            {
                _pendingInheritanceContextNotification = false;
                previous = InheritanceContext;
                InheritanceContextChanged?.Invoke(this, args);
                NotifyInheritanceChildren(walk);
            }
            while (_pendingInheritanceContextNotification || !ReferenceEquals(previous, InheritanceContext));
        }
        finally
        {
            _notifyingInheritanceContext = false;
            _pendingInheritanceContextNotification = false;
            _ = walk.Active.Remove(this);
        }
    }

    /// <summary>Allows internal collection implementations to notify their owned children.</summary>
    /// <param name="args">The change arguments.</param>
    internal virtual void OnInheritanceContextChangedCore(EventArgs args)
    {
    }

    /// <summary>Walks a snapshot of local children before collection-specific propagation.</summary>
    /// <param name="args">The change arguments.</param>
    private void NotifyInheritanceChildren(EventArgs args)
    {
        args = args as InheritanceContextWalk ?? new InheritanceContextWalk();
        var values = GetLocalValueEnumerator();
        while (values.MoveNext())
        {
            if (values.Current.Value is DependencyObject child && ReferenceEquals(child.InheritanceContext, this))
            {
                child.OnInheritanceContextChanged(args);
            }
        }

        OnInheritanceContextChangedCore(args);
    }

    /// <summary>Distinguishes cyclic traversal from a newly committed reentrant change.</summary>
    private sealed class InheritanceContextWalk : EventArgs
    {
        /// <summary>Gets the nodes on the current traversal stack.</summary>
        internal HashSet<DependencyObject> Active { get; } = [with(comparer: ReferenceEqualityComparer.Instance)];
    }
}

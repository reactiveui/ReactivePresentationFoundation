// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Resolves a visual DataContext binding against the containing element.</summary>
internal sealed partial class BindingValueObserver
{
    /// <summary>Distinguishes the implicit source of a DataContext target from its own output.</summary>
    private bool _usesVisualParentContext;

    /// <summary>Weakly retains the containing element selected during attachment.</summary>
    private WeakReference<DependencyObject>? _visualContextParent;

    /// <summary>Keeps parent events from retaining a removed binding target.</summary>
    private VisualContextSubscription? _visualContextSubscription;

    /// <summary>
    /// Records whether the target property obtains its implicit source from its parent: the data context itself, and, as in WPF, the content of
    /// a presenter, whose own data context is the content it presents.
    /// </summary>
    /// <param name="property">The target property.</param>
    internal void ConfigureVisualParentContext(DependencyProperty? property) =>
        _usesVisualParentContext = (ReferenceEquals(property, FrameworkElement.DataContextProperty) ||
            (_target is ContentPresenter && ReferenceEquals(property, ContentPresenter.ContentProperty))) &&
            !_binding.HasExplicitSource && _binding.RelativeSource is null && string.IsNullOrEmpty(_binding.ElementName);

    /// <summary>Subscribes to the appropriate source-context changes.</summary>
    private void ObserveContext()
    {
        if (_usesVisualParentContext)
        {
            ContextTarget.NameScopeParentChanged += ContextChanged;
        }
        else if (_binding.RelativeSource?.Mode != RelativeSourceMode.FindAncestor)
        {
            ContextTarget.DataContextChanged += ContextChanged;
        }
    }

    /// <summary>Reads the containing context without reading the property this expression supplies.</summary>
    /// <returns>The containing element's current context.</returns>
    private object? ResolveVisualParentContext()
    {
        if (_visualContextParent is null)
        {
            SetVisualContextParent(ContextTarget.Parent ?? RelativeParent(ContextTarget));
        }

        return _visualContextParent?.TryGetTarget(out var parent) == true
            ? parent.GetValue(FrameworkElement.DataContextProperty)
            : Root;
    }

    /// <summary>Captures the containing source once, matching native binding attachment.</summary>
    /// <param name="parent">The current parent, or null while detached.</param>
    private void SetVisualContextParent(DependencyObject? parent)
    {
        var previous = _visualContextParent?.TryGetTarget(out var current) == true ? current : null;
        if (ReferenceEquals(previous, parent))
        {
            return;
        }

        UnsubscribeVisualContextParent(previous);

        _visualContextParent = parent is null ? null : new(parent);
        if (parent is not null)
        {
            ContextTarget.NameScopeParentChanged -= ContextChanged;
        }

        _visualContextSubscription ??= new(this);
        if (parent is FrameworkElement element)
        {
            element.DataContextChanged += _visualContextSubscription.Changed;
        }
        else if (parent is FrameworkContentElement content)
        {
            content.DataContextChanged += _visualContextSubscription.Changed;
        }
    }

    /// <summary>Detaches the previous parent notification.</summary>
    /// <param name="parent">The previous context producer.</param>
    private void UnsubscribeVisualContextParent(DependencyObject? parent)
    {
        if (parent is FrameworkElement element)
        {
            element.DataContextChanged -= _visualContextSubscription!.Changed;
        }
        else if (parent is FrameworkContentElement content)
        {
            content.DataContextChanged -= _visualContextSubscription!.Changed;
        }
    }

    /// <summary>Receives parent context changes without owning the expression.</summary>
    /// <param name="observer">The weakly referenced binding observer.</param>
    private sealed class VisualContextSubscription(BindingValueObserver observer)
    {
        /// <summary>References the expression without extending its lifetime.</summary>
        private readonly WeakReference<BindingValueObserver> _observer = new(observer);

        /// <summary>Refreshes only the current parent's context and retires dead receivers.</summary>
        /// <param name="sender">The context producer.</param>
        /// <param name="args">The changed context.</param>
        internal void Changed(object? sender, DependencyPropertyChangedEventArgs args)
        {
            if (_observer.TryGetTarget(out var owner) && !owner._disposed)
            {
                if (owner._visualContextParent?.TryGetTarget(out var parent) == true && ReferenceEquals(sender, parent))
                {
                    owner.RequestChange();
                }

                return;
            }

            if (sender is FrameworkElement element)
            {
                element.DataContextChanged -= Changed;
            }
            else if (sender is FrameworkContentElement content)
            {
                content.DataContextChanged -= Changed;
            }
        }
    }
}

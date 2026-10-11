// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Data;

namespace System.Windows.Controls.Primitives;

/// <summary>Coordinates selector state with collection-view currency without extending the public WPF API.</summary>
internal sealed class SelectionCurrencyCoordinator
{
    /// <summary>Stores the active collection view.</summary>
    private ICollectionView? _view;

    /// <summary>Stores the weak current-item subscription.</summary>
    private CurrentChangedSubscription? _subscription;

    /// <summary>Prevents selection and currency callbacks from feeding back into one another.</summary>
    private bool _synchronizing;

    /// <summary>Stores whether the current synchronization mode is active.</summary>
    private bool _active;

    /// <summary>Responds to selector dependency-property changes.</summary>
    /// <param name="owner">The selector whose state changed.</param>
    /// <param name="args">The property change.</param>
    internal void OnPropertyChanged(Selector owner, DependencyPropertyChangedEventArgs args)
    {
        if (args.Property == ItemsControl.ItemsSourceProperty || args.Property == Selector.IsSynchronizedWithCurrentItemProperty)
        {
            Configure(owner);
            return;
        }

        if (!_active || _synchronizing || owner.IsSelectionUpdating ||
            (args.Property != Selector.SelectedIndexProperty &&
             args.Property != Selector.SelectedItemProperty &&
             args.Property != Selector.SelectedValueProperty))
        {
            return;
        }

        MoveCurrencyToSelection(owner);
    }

    /// <summary>Determines whether the nullable WPF synchronization mode is active for a view.</summary>
    /// <param name="owner">The selector.</param>
    /// <param name="view">The active view, if one exists.</param>
    /// <returns>Whether current item and selection must be synchronized.</returns>
    private static bool IsSynchronizationActive(Selector owner, ICollectionView? view) => owner.IsSynchronizedWithCurrentItem switch
    {
        true => view is not null,
        false => false,
        null => view is not null && !CollectionViewSource.IsDefaultView(view),
    };

    /// <summary>Finds the current occurrence, preferring its position so duplicate items remain distinct.</summary>
    /// <param name="owner">The selector exposing the projected items.</param>
    /// <param name="view">The view exposing currency.</param>
    /// <returns>The current occurrence index, or minus one for a boundary position.</returns>
    private static int FindCurrentIndex(Selector owner, ICollectionView view)
    {
        var position = view.CurrentPosition;
        if (position < 0 || position >= owner.Items.Count)
        {
            return -1;
        }

        var current = view.CurrentItem;
        if (ReferenceEquals(owner.Items[position], current) || Equals(owner.Items[position], current))
        {
            return position;
        }

        for (var index = 0; index < owner.Items.Count; index++)
        {
            if (ReferenceEquals(owner.Items[index], current))
            {
                return index;
            }
        }

        return owner.Items.IndexOf(current);
    }

    /// <summary>Replaces the current-item subscription after the item source or synchronization mode changes.</summary>
    /// <param name="owner">The selector whose view is being configured.</param>
    private void Configure(Selector owner)
    {
        var view = owner.Items.CollectionView;
        var active = IsSynchronizationActive(owner, view);
        if (ReferenceEquals(_view, view) && _active == active)
        {
            return;
        }

        _subscription?.Detach();
        _subscription = null;
        _view = view;
        _active = active;
        if (!active || view is null)
        {
            return;
        }

        _subscription = new(this, owner, view);
        if (owner.SelectedIndex >= 0 && owner.SelectedIndex < owner.Items.Count)
        {
            MoveCurrencyToSelection(owner);
            return;
        }

        MoveSelectionToCurrency(owner);
    }

    /// <summary>Moves view currency to the selected occurrence while preserving duplicate positions.</summary>
    /// <param name="owner">The selector supplying the selected occurrence.</param>
    private void MoveCurrencyToSelection(Selector owner)
    {
        if (_view is null)
        {
            return;
        }

        _synchronizing = true;
        try
        {
            _ = _view.MoveCurrentToPosition(owner.SelectedIndex);
        }
        finally
        {
            _synchronizing = false;
        }
    }

    /// <summary>Moves selection to the view's current occurrence.</summary>
    /// <param name="owner">The selector receiving the current occurrence.</param>
    private void MoveSelectionToCurrency(Selector owner)
    {
        if (_view is null)
        {
            return;
        }

        var index = FindCurrentIndex(owner, _view);
        _synchronizing = true;
        try
        {
            owner.CommitSelectionAtIndex(index);
        }
        finally
        {
            _synchronizing = false;
        }
    }

    /// <summary>Receives a live view's current-item notification.</summary>
    /// <param name="owner">The selector synchronized with the view.</param>
    /// <param name="view">The notifying view.</param>
    private void HandleCurrentChanged(Selector owner, ICollectionView view)
    {
        if (!_active || _synchronizing || !ReferenceEquals(_view, view))
        {
            return;
        }

        MoveSelectionToCurrency(owner);
    }

    /// <summary>Relays view currency changes without allowing a long-lived view to retain its selector.</summary>
    private sealed class CurrentChangedSubscription
    {
        /// <summary>Stores the coordinator weakly.</summary>
        private readonly WeakReference<SelectionCurrencyCoordinator> _coordinator;

        /// <summary>Stores the selector weakly.</summary>
        private readonly WeakReference<Selector> _owner;

        /// <summary>Stores the source weakly for detachment.</summary>
        private readonly WeakReference<ICollectionView> _source;

        /// <summary>Initializes a new instance of the <see cref="CurrentChangedSubscription"/> class.</summary>
        /// <param name="coordinator">The coordinator receiving changes.</param>
        /// <param name="owner">The selector receiving currency.</param>
        /// <param name="source">The active collection view.</param>
        internal CurrentChangedSubscription(SelectionCurrencyCoordinator coordinator, Selector owner, ICollectionView source)
        {
            _coordinator = new(coordinator);
            _owner = new(owner);
            _source = new(source);
            source.CurrentChanged += HandleCurrentChanged;
        }

        /// <summary>Removes the current-item handler.</summary>
        internal void Detach()
        {
            if (!_source.TryGetTarget(out var source))
            {
                return;
            }

            source.CurrentChanged -= HandleCurrentChanged;
        }

        /// <summary>Relays a current-item change or detaches after its target has been collected.</summary>
        /// <param name="sender">The event source.</param>
        /// <param name="args">The event data.</param>
        private void HandleCurrentChanged(object? sender, EventArgs args)
        {
            if (_coordinator.TryGetTarget(out var coordinator) && _owner.TryGetTarget(out var owner) && _source.TryGetTarget(out var view))
            {
                coordinator.HandleCurrentChanged(owner, view);
                return;
            }

            Detach();
        }
    }
}

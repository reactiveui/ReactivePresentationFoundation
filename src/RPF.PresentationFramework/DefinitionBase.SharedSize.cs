// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/DefinitionBase.cs.
#nullable disable annotations
namespace System.Windows.Controls;

/// <content>Shares the size of the tracks that name the same group inside a shared size scope.</content>
public abstract partial class DefinitionBase
{
    /// <summary>Identifies the inherited property that carries the shared size scope an element lies in.</summary>
    internal static readonly DependencyProperty PrivateSharedSizeScopeProperty = DependencyProperty.RegisterAttached(
        "PrivateSharedSizeScope",
        typeof(SharedSizeScope),
        typeof(DefinitionBase),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits, OnPrivateSharedSizeScopeChanged));

    /// <summary>The number the sum of two sizes is padded with before it scales the smallest difference that counts.</summary>
    private const double ClosePadding = 10;

    /// <summary>The smallest difference between one and the next larger number, which scales the difference that counts.</summary>
    private const double MachineEpsilon = 2.2204460492503131e-016;

    /// <summary>Stores the group this track shares its size with; null for a track of its own.</summary>
    private SharedSizeState _sharedState;

    /// <summary>Stores whether the last layout found other tracks of the group to be larger, so this track takes the size of the group.</summary>
    private bool _useSharedMinimum;

    /// <summary>Stores whether the grid measured this track since the group last compared its tracks.</summary>
    private bool _layoutWasUpdated;

    /// <summary>Gets a value indicating whether the track shares its size with a group.</summary>
    internal bool IsShared => _sharedState is not null;

    /// <summary>Gets the length the grid lays the track out with: the length of the group for a shared track, which is never proportional.</summary>
    internal GridLength LayoutLength => _sharedState is null ? Length : _sharedState.UserSize;

    /// <summary>Gets the size the grid lays the track out with: its measured size, or the size of its group when that is larger.</summary>
    internal double LayoutSize
    {
        get
        {
            var shared = _useSharedMinimum || !_layoutWasUpdated ? _sharedState : null;
            return shared is null ? MeasuredSize : Math.Max(MeasuredSize, shared.MinSize);
        }
    }

    /// <summary>Gives an element a shared size scope of its own, or takes it away.</summary>
    /// <param name="d">The element.</param>
    /// <param name="e">The change of <see cref="Grid.IsSharedSizeScopeProperty"/>.</param>
    internal static void OnIsSharedSizeScopePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if ((bool)e.NewValue)
        {
            d.SetValue(PrivateSharedSizeScopeProperty, new SharedSizeScope());
            return;
        }

        d.ClearValue(PrivateSharedSizeScopeProperty);
    }

    /// <summary>Prepares the track for a measurement of its grid: the group compares its tracks once the layout has settled.</summary>
    /// <param name="grid">The grid.</param>
    internal void OnBeforeLayout(Grid grid)
    {
        UpdateSharedState(grid);
        _layoutWasUpdated = true;
        _sharedState?.EnsureDeferredValidation(grid);
    }

    /// <summary>Joins the group the track names in the scope of its grid, and leaves the group it was in.</summary>
    /// <param name="grid">The grid that owns the track; null for a track without a grid.</param>
    internal void UpdateSharedState(Grid grid)
    {
        SharedSizeState state = null;
        if (grid is not null && SharedSizeGroup is { } group && grid.GetValue(PrivateSharedSizeScopeProperty) is SharedSizeScope scope)
        {
            state = scope.EnsureSharedState(group);
        }

        if (ReferenceEquals(state, _sharedState))
        {
            return;
        }

        _sharedState?.RemoveMember(this);
        _sharedState = state;
        _useSharedMinimum = false;
        state?.AddMember(this);
    }

    /// <summary>Determines whether two sizes differ by no more than rounding.</summary>
    /// <param name="value1">The first size.</param>
    /// <param name="value2">The second size.</param>
    /// <returns>Whether the sizes are the same for layout.</returns>
    private static bool AreClose(double value1, double value2)
    {
        var tolerance = (Math.Abs(value1) + Math.Abs(value2) + ClosePadding) * MachineEpsilon;
        var delta = value1 - value2;
        return -tolerance < delta && tolerance > delta;
    }

    /// <summary>Moves the tracks of a grid to the groups of the scope the grid now lies in.</summary>
    /// <param name="d">The element whose scope changed.</param>
    /// <param name="e">The change.</param>
    private static void OnPrivateSharedSizeScopeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => (d as Grid)?.UpdateSharedSizeStates();

    /// <summary>Moves the track to the group it now names.</summary>
    /// <param name="d">The track.</param>
    /// <param name="e">The change.</param>
    private static void OnSharedSizeGroupChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var definition = (DefinitionBase)d;
        definition.UpdateSharedState(definition.Owner);
    }

    /// <summary>The groups of a shared size scope, by name.</summary>
    private sealed class SharedSizeScope
    {
        /// <summary>Stores the groups that have tracks.</summary>
        private readonly Dictionary<string, SharedSizeState> _registry = [with(StringComparer.Ordinal)];

        /// <summary>Gets the group with a name, creating it for its first track.</summary>
        /// <param name="sharedSizeGroup">The name of the group.</param>
        /// <returns>The group.</returns>
        internal SharedSizeState EnsureSharedState(string sharedSizeGroup)
        {
            if (_registry.TryGetValue(sharedSizeGroup, out var state))
            {
                return state;
            }

            state = new(this, sharedSizeGroup);
            _registry[sharedSizeGroup] = state;
            return state;
        }

        /// <summary>Forgets a group that has lost its last track.</summary>
        /// <param name="sharedSizeGroup">The name of the group.</param>
        internal void Remove(string sharedSizeGroup) => _ = _registry.Remove(sharedSizeGroup);
    }

    /// <summary>The size the tracks of one group share.</summary>
    private sealed class SharedSizeState
    {
        /// <summary>Stores the scope the group belongs to.</summary>
        private readonly SharedSizeScope _sharedSizeScope;

        /// <summary>Stores the name of the group.</summary>
        private readonly string _sharedSizeGroupId;

        /// <summary>Stores the tracks of the group.</summary>
        private readonly List<DefinitionBase> _registry = [];

        /// <summary>Stores the handler that compares the tracks after a layout.</summary>
        private readonly EventHandler _layoutUpdated;

        /// <summary>Stores the element whose layout the group waits for; null while no comparison is pending.</summary>
        private UIElement _layoutUpdatedHost;

        /// <summary>Stores whether a change of the group has yet to be passed on to the grids of its tracks.</summary>
        private bool _broadcastInvalidation = true;

        /// <summary>Stores whether the shared length is up to date.</summary>
        private bool _userSizeValid;

        /// <summary>Stores the shared length.</summary>
        private GridLength _userSize;

        /// <summary>Stores the shared size.</summary>
        private double _minSize;

        /// <summary>Initializes a new instance of the <see cref="SharedSizeState"/> class.</summary>
        /// <param name="sharedSizeScope">The scope the group belongs to.</param>
        /// <param name="sharedSizeGroupId">The name of the group.</param>
        internal SharedSizeState(SharedSizeScope sharedSizeScope, string sharedSizeGroupId)
        {
            _sharedSizeScope = sharedSizeScope;
            _sharedSizeGroupId = sharedSizeGroupId;
            _layoutUpdated = OnLayoutUpdated;
        }

        /// <summary>Gets the size the tracks of the group share: the largest size any of them needed in the last layout.</summary>
        internal double MinSize
        {
            get
            {
                EnsureUserSizeValid();
                return _minSize;
            }
        }

        /// <summary>Gets the length the tracks of the group share: the largest fixed length among them, else automatic.</summary>
        internal GridLength UserSize
        {
            get
            {
                EnsureUserSizeValid();
                return _userSize;
            }
        }

        /// <summary>Adds a track to the group.</summary>
        /// <param name="member">The track.</param>
        internal void AddMember(DefinitionBase member)
        {
            _registry.Add(member);
            Invalidate();
        }

        /// <summary>Removes a track from the group, and the group from its scope with its last track.</summary>
        /// <param name="member">The track.</param>
        internal void RemoveMember(DefinitionBase member)
        {
            Invalidate();
            _ = _registry.Remove(member);
            if (_registry.Count != 0)
            {
                return;
            }

            _sharedSizeScope.Remove(_sharedSizeGroupId);
        }

        /// <summary>Has the group compare its tracks once the layout that is under way has settled.</summary>
        /// <param name="layoutUpdatedHost">The grid that is laid out.</param>
        internal void EnsureDeferredValidation(UIElement layoutUpdatedHost)
        {
            if (_layoutUpdatedHost is not null)
            {
                return;
            }

            _layoutUpdatedHost = layoutUpdatedHost;
            _layoutUpdatedHost.LayoutUpdated += _layoutUpdated;
        }

        /// <summary>Marks the shared length as out of date and has the grids of the tracks measure again.</summary>
        private void Invalidate()
        {
            _userSizeValid = false;
            if (!_broadcastInvalidation)
            {
                return;
            }

            foreach (var definition in _registry)
            {
                definition.Owner?.InvalidateMeasure();
            }

            _broadcastInvalidation = false;
        }

        /// <summary>Computes the shared length. A fixed length also is the least the shared size can be, so that every grid arranges the tracks alike.</summary>
        private void EnsureUserSizeValid()
        {
            if (_userSizeValid)
            {
                return;
            }

            _userSize = GridLength.Auto;
            foreach (var definition in _registry)
            {
                var length = definition.Length;
                if (length.IsAbsolute && (_userSize.IsAuto || _userSize.Value < length.Value))
                {
                    _userSize = length;
                }
            }

            _minSize = _userSize.IsAbsolute ? _userSize.Value : 0;
            _userSizeValid = true;
        }

        /// <summary>
        /// Compares the tracks after a layout: the largest one sets the shared size, and a grid whose track used another size is laid
        /// out again. A grid whose last measurement is still right is left alone, which keeps the layout from running in circles.
        /// </summary>
        /// <param name="sender">The grid the group waited for.</param>
        /// <param name="e">The event data.</param>
        private void OnLayoutUpdated(object sender, EventArgs e)
        {
            var sharedMinSize = 0D;
            foreach (var definition in _registry)
            {
                sharedMinSize = Math.Max(sharedMinSize, definition.MeasuredSize);
            }

            var sharedMinSizeChanged = !AreClose(_minSize, sharedMinSize);
            foreach (var definition in _registry)
            {
                var useSharedMinimum = !AreClose(definition.MeasuredSize, sharedMinSize);
                if (!IsMeasureValid(definition, useSharedMinimum, sharedMinSizeChanged))
                {
                    definition.Owner?.InvalidateMeasure();
                }
                else if (!AreClose(sharedMinSize, definition.ActualSize))
                {
                    definition.Owner?.InvalidateArrange();
                }

                definition._useSharedMinimum = useSharedMinimum;
                definition._layoutWasUpdated = false;
            }

            _minSize = sharedMinSize;
            _layoutUpdatedHost.LayoutUpdated -= _layoutUpdated;
            _layoutUpdatedHost = null;
            _broadcastInvalidation = true;
        }

        /// <summary>Determines whether the last measurement of the grid of a track used the size the track now gets.</summary>
        /// <param name="definition">The track.</param>
        /// <param name="useSharedMinimum">Whether other tracks of the group are now larger than the track.</param>
        /// <param name="sharedMinSizeChanged">Whether the shared size changed.</param>
        /// <returns>Whether the grid can keep its measurement.</returns>
        private bool IsMeasureValid(DefinitionBase definition, bool useSharedMinimum, bool sharedMinSizeChanged)
        {
            if (!definition._useSharedMinimum)
            {
                // The track was the largest one and was measured with its own size, which is right while it still is the largest.
                return !useSharedMinimum;
            }

            // A track that was not the largest one and still is not was measured with the shared size. A track that has become the
            // largest one is measured right when it grew up to the old shared size, and wrong when the larger tracks shrank and left
            // it measured with a shared size that no longer holds.
            return useSharedMinimum
                ? !sharedMinSizeChanged
                : definition._layoutWasUpdated && (definition.MeasuredSize > MinSize || AreClose(definition.MeasuredSize, MinSize));
        }
    }
}
#nullable restore annotations

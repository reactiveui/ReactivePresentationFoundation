// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Shared-size scope, grid line and serialization members of <see cref="Grid"/>.</summary>
public partial class Grid
{
    /// <summary>Identifies the attached property that marks an element as the root of a shared-size scope.</summary>
    public static readonly DependencyProperty IsSharedSizeScopeProperty = DependencyProperty.RegisterAttached(
        "IsSharedSizeScope",
        typeof(bool),
        typeof(Grid),
        new FrameworkPropertyMetadata(false, DefinitionBase.OnIsSharedSizeScopePropertyChanged));

    /// <summary>Identifies the property that shows the grid lines.</summary>
    public static readonly DependencyProperty ShowGridLinesProperty = DependencyProperty.Register(
        nameof(ShowGridLines),
        typeof(bool),
        typeof(Grid),
        new FrameworkPropertyMetadata(false, OnShowGridLinesPropertyChanged));

    /// <summary>Gets or sets whether grid lines are visible.</summary>
    public bool ShowGridLines
    {
        get => (bool)GetValue(ShowGridLinesProperty);
        set => SetValue(ShowGridLinesProperty, value);
    }

    /// <summary>Gets whether an element is the root of a shared-size scope.</summary>
    /// <param name="element">The element to query.</param>
    /// <returns>The attached value.</returns>
    public static bool GetIsSharedSizeScope(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsSharedSizeScopeProperty);
    }

    /// <summary>Sets whether an element is the root of a shared-size scope.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="value">The attached value.</param>
    public static void SetIsSharedSizeScope(UIElement element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsSharedSizeScopeProperty, value);
    }

    /// <summary>Gets whether the column definitions need to be serialized.</summary>
    /// <returns><see langword="true"/> when columns are defined.</returns>
    public bool ShouldSerializeColumnDefinitions() => _columnDefinitions is { Count: > 0 };

    /// <summary>Gets whether the row definitions need to be serialized.</summary>
    /// <returns><see langword="true"/> when rows are defined.</returns>
    public bool ShouldSerializeRowDefinitions() => _rowDefinitions is { Count: > 0 };

    /// <summary>Moves the tracks of the grid to the groups of the shared size scope the grid now lies in.</summary>
    internal void UpdateSharedSizeStates()
    {
        if (_rowDefinitions is not null)
        {
            var rows = _rowDefinitions.InternalItems;
            for (var index = 0; index < _rowDefinitions.Count; index++)
            {
                rows[index].UpdateSharedState(this);
            }
        }

        if (_columnDefinitions is null)
        {
            return;
        }

        var columns = _columnDefinitions.InternalItems;
        for (var index = 0; index < _columnDefinitions.Count; index++)
        {
            columns[index].UpdateSharedState(this);
        }
    }

    /// <summary>Redraws the grid, which adds or removes the grid lines renderer when it arranges.</summary>
    /// <param name="d">The grid.</param>
    /// <param name="e">The property change.</param>
    private static void OnShowGridLinesPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // A grid without definitions is one cell and has no lines to show.
        if (d is not Grid { _data: not null, ListenToNotifications: true } grid)
        {
            return;
        }

        grid.InvalidateVisual();
    }
}

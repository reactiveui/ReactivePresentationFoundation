// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Controls;

/// <summary>Provides track definitions and attached cell coordinates.</summary>
public partial class Grid
{
    /// <summary>Identifies the attached Row property.</summary>
    public static readonly DependencyProperty RowProperty = DependencyProperty.RegisterAttached(
        "Row",
        typeof(int),
        typeof(Grid),
        new(0, CellChanged),
        static value => value is int number && number >= 0);

    /// <summary>Identifies the attached Column property.</summary>
    public static readonly DependencyProperty ColumnProperty = DependencyProperty.RegisterAttached(
        "Column",
        typeof(int),
        typeof(Grid),
        new(0, CellChanged),
        static value => value is int number && number >= 0);

    /// <summary>Identifies the attached RowSpan property.</summary>
    public static readonly DependencyProperty RowSpanProperty = DependencyProperty.RegisterAttached(
        "RowSpan",
        typeof(int),
        typeof(Grid),
        new(1, CellChanged),
        static value => value is int number && number >= 1);

    /// <summary>Identifies the attached ColumnSpan property.</summary>
    public static readonly DependencyProperty ColumnSpanProperty = DependencyProperty.RegisterAttached(
        "ColumnSpan",
        typeof(int),
        typeof(Grid),
        new(1, CellChanged),
        static value => value is int number && number >= 1);

    /// <summary>The lazily created row definitions.</summary>
    private RowDefinitionCollection? _rowDefinitions;

    /// <summary>The lazily created column definitions.</summary>
    private ColumnDefinitionCollection? _columnDefinitions;

    /// <summary>Gets or sets the row definitions. Setting moves the supplied definitions into this grid.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2305", Justification = "WPF 11 declares a public setter on the Grid definition collections.")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public RowDefinitionCollection RowDefinitions
    {
        get
        {
            _data ??= new();
            return _rowDefinitions ??= new(this);
        }

        set
        {
            var target = RowDefinitions;
            if (ReferenceEquals(value, target))
            {
                return;
            }

            RowDefinition[] moved = value is null ? [] : [.. value];
            value?.Clear();
            target.Clear();
            foreach (var definition in moved)
            {
                target.Add(definition);
            }
        }
    }

    /// <summary>Gets or sets the column definitions. Setting moves the supplied definitions into this grid.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2305", Justification = "WPF 11 declares a public setter on the Grid definition collections.")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public ColumnDefinitionCollection ColumnDefinitions
    {
        get
        {
            _data ??= new();
            return _columnDefinitions ??= new(this);
        }

        set
        {
            var target = ColumnDefinitions;
            if (ReferenceEquals(value, target))
            {
                return;
            }

            ColumnDefinition[] moved = value is null ? [] : [.. value];
            value?.Clear();
            target.Clear();
            foreach (var definition in moved)
            {
                target.Add(definition);
            }
        }
    }

    /// <summary>Gets the attached Row value.</summary>
    /// <param name="element">The target element.</param>
    /// <returns>The cell coordinate or span.</returns>
    public static int GetRow(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (int)element.GetValue(RowProperty)!;
    }

    /// <summary>Sets the attached Row value.</summary>
    /// <param name="element">The target element.</param>
    /// <param name="value">The cell coordinate or span.</param>
    public static void SetRow(UIElement element, int value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(RowProperty, value);
    }

    /// <summary>Gets the attached Column value.</summary>
    /// <param name="element">The target element.</param>
    /// <returns>The cell coordinate or span.</returns>
    public static int GetColumn(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (int)element.GetValue(ColumnProperty)!;
    }

    /// <summary>Sets the attached Column value.</summary>
    /// <param name="element">The target element.</param>
    /// <param name="value">The cell coordinate or span.</param>
    public static void SetColumn(UIElement element, int value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ColumnProperty, value);
    }

    /// <summary>Gets the attached RowSpan value.</summary>
    /// <param name="element">The target element.</param>
    /// <returns>The cell coordinate or span.</returns>
    public static int GetRowSpan(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (int)element.GetValue(RowSpanProperty)!;
    }

    /// <summary>Sets the attached RowSpan value.</summary>
    /// <param name="element">The target element.</param>
    /// <param name="value">The cell coordinate or span.</param>
    public static void SetRowSpan(UIElement element, int value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(RowSpanProperty, value);
    }

    /// <summary>Gets the attached ColumnSpan value.</summary>
    /// <param name="element">The target element.</param>
    /// <returns>The cell coordinate or span.</returns>
    public static int GetColumnSpan(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (int)element.GetValue(ColumnSpanProperty)!;
    }

    /// <summary>Sets the attached ColumnSpan value.</summary>
    /// <param name="element">The target element.</param>
    /// <param name="value">The cell coordinate or span.</param>
    public static void SetColumnSpan(UIElement element, int value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ColumnSpanProperty, value);
    }

    /// <summary>Invalidates the containing grid when a cell changes.</summary>
    /// <param name="target">The target element.</param>
    /// <param name="args">The property change.</param>
    private static void CellChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not UIElement { ParentVisual: Grid { _data: not null, ListenToNotifications: true } grid })
        {
            return;
        }

        grid.Invalidate();
    }
}

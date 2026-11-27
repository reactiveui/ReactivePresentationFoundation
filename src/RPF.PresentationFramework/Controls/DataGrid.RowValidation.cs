// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/DataGrid.cs.

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows.Data;

namespace System.Windows.Controls;

/// <summary>The validation of the rows of the <see cref="DataGrid"/>.</summary>
public partial class DataGrid
{
    /// <summary>Applies a change of <see cref="RowValidationErrorTemplate"/> to the realized rows.</summary>
    /// <param name="d">The grid.</param>
    /// <param name="e">The change.</param>
    private static void OnRowValidationErrorTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var grid = (DataGrid)d;
        for (var i = 0; i < grid.Items.Count; i++)
        {
            grid.RowAt(i)?.CoerceValue(DataGridRow.ValidationErrorTemplateProperty);
        }
    }

    /// <summary>Gets the collection of the row validation rules, creating it and listening to it on first use.</summary>
    /// <returns>The collection.</returns>
    private ObservableCollection<ValidationRule> EnsureRowValidationRules()
    {
        if (_rowValidationRules is null)
        {
            _rowValidationRules = [];
            _rowValidationRules.CollectionChanged += OnRowValidationRulesChanged;
        }

        return _rowValidationRules;
    }

    /// <summary>Gives the realized rows the changed rules.</summary>
    /// <param name="sender">The collection of the rules.</param>
    /// <param name="e">The change.</param>
    private void OnRowValidationRulesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        for (var i = 0; i < Items.Count; i++)
        {
            if (RowAt(i) is not { } row)
            {
                continue;
            }

            if (row.GridBindingGroup is { } group)
            {
                SyncRules(group);
                if (_rowValidationRules is not { Count: > 0 })
                {
                    row.ClearValue(FrameworkElement.BindingGroupProperty);
                    row.GridBindingGroup = null;
                }

                continue;
            }

            EnsureRowBindingGroup(row);
        }
    }

    /// <summary>Gives a row a binding group with the row validation rules when it has none and the grid has rules.</summary>
    /// <param name="row">The row.</param>
    private void EnsureRowBindingGroup(DataGridRow row)
    {
        if (row.GridBindingGroup is { } existing)
        {
            SyncRules(existing);
            return;
        }

        if (row.BindingGroup is not null || _rowValidationRules is not { Count: > 0 })
        {
            return;
        }

        var group = new BindingGroup();
        SyncRules(group);
        row.GridBindingGroup = group;
        row.BindingGroup = group;
    }

    /// <summary>Makes the rules of a binding group the row validation rules of the grid.</summary>
    /// <param name="group">The binding group.</param>
    private void SyncRules(BindingGroup group)
    {
        group.ValidationRules.Clear();
        if (_rowValidationRules is null)
        {
            return;
        }

        foreach (var rule in _rowValidationRules)
        {
            group.ValidationRules.Add(rule);
        }
    }
}

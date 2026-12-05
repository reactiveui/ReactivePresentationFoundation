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
    /// <summary>The binding group that the grid created for <see cref="ItemsControl.ItemBindingGroup"/>, so that a group that the user set is left alone.</summary>
    private BindingGroup? _defaultBindingGroup;

    /// <inheritdoc/>
    internal override void OnItemBindingGroupReplaced(BindingGroup newGroup)
    {
        if (newGroup is null || ReferenceEquals(newGroup, _defaultBindingGroup))
        {
            return;
        }

        // The rows that exist hold copies of the previous group.
        for (var i = 0; i < Items.Count; i++)
        {
            if (RowAt(i) is { } row && row.ReadLocalValue(FrameworkElement.BindingGroupProperty) is BindingGroup { IsContainerCopy: true })
            {
                row.ClearValue(FrameworkElement.BindingGroupProperty);
                ApplyItemBindingGroup(row);
            }
        }
    }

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

        EnsureItemBindingGroup();
        return _rowValidationRules;
    }

    /// <summary>Gives the rows the changed rules: the rows share the validation rules of the item binding group.</summary>
    /// <param name="sender">The collection of the rules.</param>
    /// <param name="e">The change.</param>
    private void OnRowValidationRulesChanged(object? sender, NotifyCollectionChangedEventArgs e) => SyncDefaultRules();

    /// <summary>Makes sure rows get a binding group of their own that shares the proposed values, as WPF does before the rows are generated.</summary>
    private void EnsureItemBindingGroup()
    {
        if (ItemBindingGroup is null)
        {
            _defaultBindingGroup = new();
            SetCurrentValue(ItemBindingGroupProperty, _defaultBindingGroup);
        }

        ItemBindingGroup!.SharesProposedValues = true;
        SyncDefaultRules();
    }

    /// <summary>Copies the row validation rules into the binding group that the grid created.</summary>
    private void SyncDefaultRules()
    {
        if (_defaultBindingGroup is not { } group || !ReferenceEquals(ItemBindingGroup, group))
        {
            return;
        }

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

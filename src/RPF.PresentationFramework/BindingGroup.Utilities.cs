// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <content>Provides identity-safe proposal and item helpers.</content>
public partial class BindingGroup
{
    /// <summary>Reads a raw value without running binding validation.</summary>
    /// <param name="binding">The binding whose target supplies the raw value.</param>
    /// <param name="value">The raw target value.</param>
    /// <returns>Whether a dependency-property value was available.</returns>
    private static bool ReadRawValue(BindingExpression binding, out object? value)
    {
        value = binding.TargetProperty is { } property
            ? binding.Target.GetValue(property)
            : DependencyProperty.UnsetValue;
        return !ReferenceEquals(value, DependencyProperty.UnsetValue);
    }

    /// <summary>Finds a proposal using source-object identity and an ordinal property name.</summary>
    /// <param name="proposals">The proposals to search.</param>
    /// <param name="item">The requested source item.</param>
    /// <param name="propertyName">The requested source property.</param>
    /// <returns>The matching proposal, if present.</returns>
    private static ProposedValue? FindProposal(List<ProposedValue> proposals, object item, string propertyName)
    {
        foreach (var proposal in proposals)
        {
            if (ReferenceEquals(proposal.Item, item) && string.Equals(proposal.PropertyName, propertyName, StringComparison.Ordinal))
            {
                return proposal;
            }
        }

        return null;
    }

    /// <summary>Adds an item only when the same object is not already present.</summary>
    /// <param name="items">The distinct item destination.</param>
    /// <param name="item">The candidate item.</param>
    private static void AddUniqueItem(List<object> items, object item)
    {
        foreach (var existing in items)
        {
            if (ReferenceEquals(existing, item))
            {
                return;
            }
        }

        items.Add(item);
    }

    /// <summary>Runs the reverse converters of the multi-binding members for the edits they hold.</summary>
    /// <returns>Whether every member prepared its proposal.</returns>
    private bool PrepareMultiProposals()
    {
        var result = true;
        foreach (var expression in Expressions)
        {
            if (expression is MultiBindingExpression multi)
            {
                result = multi.PrepareGroupProposal() && result;
            }
        }

        return result;
    }

    /// <summary>Writes the prepared edits of the multi-binding members.</summary>
    /// <returns>Whether every member wrote its sources.</returns>
    private bool UpdateMultiValues()
    {
        var result = true;
        foreach (var expression in Expressions)
        {
            if (expression is MultiBindingExpression multi)
            {
                result = multi.UpdateSourceFromBindingGroup() && result;
            }
        }

        return result;
    }
}

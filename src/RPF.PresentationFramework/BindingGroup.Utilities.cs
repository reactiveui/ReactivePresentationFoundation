// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <content>Provides identity-safe proposal and item helpers.</content>
public partial class BindingGroup
{
    /// <summary>Re-reads the sources of one-way bindings that were initialized from a proposal that no longer exists.</summary>
    /// <param name="dependents">The dependent bindings, or null.</param>
    private static void RefreshDependents(List<BindingExpression>? dependents)
    {
        if (dependents is null)
        {
            return;
        }

        for (var index = dependents.Count - 1; index >= 0; index--)
        {
            if (!dependents[index].IsDetached)
            {
                dependents[index].UpdateTarget();
            }
        }
    }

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

    /// <summary>Adds the proposal of one single-source member when it writes a resolved source property.</summary>
    /// <param name="expression">The member.</param>
    /// <param name="proposals">The proposals collected so far.</param>
    /// <param name="validateRaw">Whether binding raw-value rules should run.</param>
    /// <returns>False when raw validation rejected the member's value.</returns>
    private static bool AddSingleProposal(BindingExpressionBase expression, List<ProposedValue> proposals, bool validateRaw)
    {
        if (GetSourceBinding(expression) is not { } binding || !binding.CanUpdateSource || binding.SourceItem is null || string.IsNullOrEmpty(binding.SourcePropertyName))
        {
            return true;
        }

        var valid = validateRaw ? binding.TryGetGroupRawValue(out var rawValue) : ReadRawValue(binding, out rawValue);
        if (valid)
        {
            proposals.Add(new(binding, rawValue, DependencyProperty.UnsetValue));
        }

        return valid;
    }

    /// <summary>Adds the proposals that the children of a multi-binding hold for the edit of its target.</summary>
    /// <param name="multi">The multi-binding member.</param>
    /// <param name="proposals">The proposals collected so far.</param>
    /// <param name="validateRaw">Whether the raw-value rules of the multi-binding run and its reverse converter splits the edit.</param>
    /// <returns>Whether the raw stage accepted the edit.</returns>
    private static bool AddMultiProposals(MultiBindingExpression multi, List<ProposedValue> proposals, bool validateRaw)
    {
        if (!multi.TryGetGroupProposals(validateRaw, out var children))
        {
            return false;
        }

        foreach (var child in children)
        {
            if (FindProposal(proposals, child.Item, child.PropertyName) is null)
            {
                proposals.Add(new(multi, child, DependencyProperty.UnsetValue));
            }
        }

        return true;
    }

    /// <summary>Converts the proposals of the multi-binding members and runs their converted-value rules.</summary>
    /// <returns>Whether every member converted its proposals and passed its rules.</returns>
    private bool ConvertMultiProposals()
    {
        var result = true;
        foreach (var expression in Expressions)
        {
            if (expression is not MultiBindingExpression multi || !multi.HasGroupProposals)
            {
                continue;
            }

            if (!multi.TryConvertGroupProposals())
            {
                result = false;
                continue;
            }

            foreach (var proposal in _proposedValues)
            {
                if (ReferenceEquals(proposal.Multi, multi))
                {
                    proposal.ConvertedValue = multi.GetGroupConvertedValue(proposal.ChildIndex);
                }
            }
        }

        return result;
    }

    /// <summary>Runs the committed-value rules of the multi-binding members.</summary>
    /// <returns>Whether every member accepted its committed values.</returns>
    private bool ValidateMultiCommittedValues()
    {
        var result = true;
        foreach (var expression in Expressions)
        {
            if (expression is MultiBindingExpression multi)
            {
                result = multi.ValidateGroupCommittedValues() && result;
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

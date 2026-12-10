// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Media;

namespace System.Windows.Data;

/// <content>Provides transactional binding-group participation.</content>
public sealed partial class BindingExpression
{
    /// <summary>The group owning an edit adopted during the initial transfer.</summary>
    private BindingGroup? _pendingSharedProposalGroup;

    /// <summary>The source item associated with an edit adopted during the initial transfer.</summary>
    private object? _pendingSharedProposalItem;

    /// <summary>Finds a locally owned named group through intervening differently named groups.</summary>
    /// <param name="element">The binding target where the ancestor search begins.</param>
    /// <param name="name">The requested group name.</param>
    /// <returns>The nearest matching named group, or null.</returns>
    internal static BindingGroup? FindNamedBindingGroup(FrameworkElement element, string name)
    {
        for (DependencyObject? current = element; current is not null; current = GetBindingGroupParent(current))
        {
            if (current is not FrameworkElement candidate || !candidate.HasLocalValue(FrameworkElement.BindingGroupProperty))
            {
                continue;
            }

            if (candidate.GetValue(FrameworkElement.BindingGroupProperty) is not BindingGroup group)
            {
                return null;
            }

            if (string.Equals(name, group.Name, StringComparison.Ordinal))
            {
                return group;
            }
        }

        return null;
    }

    /// <inheritdoc/>
    internal override void RefreshBindingGroupMembership()
    {
        if (_multiChild is not null)
        {
            return;
        }

        if (IsDetached || HasExplicitBindingGroup || Target is not FrameworkElement element)
        {
            return;
        }

        if (!IsPriorityActive)
        {
            return;
        }

        SetBindingGroup(FindProposalGroup(element), false);
    }

    /// <summary>Reads and validates the raw target proposal for a group transaction.</summary>
    /// <param name="value">The current raw target value.</param>
    /// <returns>Whether raw-value validation succeeded.</returns>
    internal bool TryGetGroupRawValue(out object? value)
    {
        value = GetSourceWriteProposal();
        return !NeedsValidation || ValidateRules(value, ValidationStep.RawProposedValue);
    }

    /// <summary>Converts and validates a raw proposal for a group transaction.</summary>
    /// <param name="rawValue">The raw target value.</param>
    /// <param name="convertedValue">The converted source value.</param>
    /// <returns>Whether conversion and converted-value validation succeeded.</returns>
    internal bool TryGetGroupConvertedValue(object? rawValue, out object? convertedValue)
    {
        convertedValue = ConvertProposedValue(rawValue);
        return ReferenceEquals(convertedValue, Binding.DoNothing)
            ? !IsDetached
            : !ShouldSkipSourceUpdate(convertedValue) && (!NeedsValidation || ValidateRules(convertedValue, ValidationStep.ConvertedProposedValue));
    }

    /// <summary>Writes one prevalidated proposal and runs the updated-value validation stage.</summary>
    /// <param name="value">The converted proposal.</param>
    /// <returns>Whether the source write and updated-value validation succeeded.</returns>
    internal bool UpdateSourceFromBindingGroup(object? value)
    {
        if (!NeedsValidation && !_isDirty)
        {
            return true;
        }

        if (IsDetached || _updating || !WritesSource)
        {
            return false;
        }

        _updating = true;
        try
        {
            return WriteBindingGroupProposal(value) &&
                !IsDetached &&
                ValidateRules(value, ValidationStep.UpdatedValue) &&
                ApplyImplicitDataErrorValidation();
        }
        finally
        {
            _updating = false;
        }
    }

    /// <summary>Runs the binding's committed-value rules after an item transaction commits.</summary>
    /// <param name="value">The converted value written during the transaction.</param>
    /// <returns>Whether committed-value validation succeeded.</returns>
    internal bool ValidateGroupCommittedValue(object? value)
    {
        if (!NeedsValidation)
        {
            return true;
        }

        if (IsDetached || !ValidateRules(value, ValidationStep.CommittedValue))
        {
            return false;
        }

        _needsValidation = false;
        return true;
    }

    /// <summary>Adopts a compatible retained proposal without losing its pending source update.</summary>
    /// <param name="group">The group that owns the proposal.</param>
    /// <param name="item">The original source item.</param>
    /// <param name="value">The original raw target value.</param>
    internal void AdoptSharedProposal(BindingGroup group, object item, object? value)
    {
        if (TargetProperty is not { } property)
        {
            return;
        }

        Target.SetCurrentValue(property, value!);
        if (IsDetached || !ReferenceEquals(BindingGroup, group) || !ReferenceEquals(SourceItem, item))
        {
            return;
        }

        _needsValidation = true;
        _isDirty = true;
        if (_hasCompletedTargetTransfer)
        {
            return;
        }

        _pendingSharedProposalGroup = group;
        _pendingSharedProposalItem = item;
    }

    /// <summary>Gets the next logical or visual ancestor used for named-group discovery.</summary>
    /// <param name="current">The current ancestor.</param>
    /// <returns>The next ancestor, or null at the tree root.</returns>
    private static DependencyObject? GetBindingGroupParent(DependencyObject current) => current switch
    {
        FrameworkElement { Parent: { } parent } => parent,
        Visual visual => visual.ParentVisual,
        _ => null,
    };

    /// <summary>Retains an adopted edit after the initial source-to-target transfer finishes.</summary>
    private void CompleteSharedProposalAdoption()
    {
        var group = _pendingSharedProposalGroup;
        var item = _pendingSharedProposalItem;
        _pendingSharedProposalGroup = null;
        _pendingSharedProposalItem = null;
        if (group is null || IsDetached || !ReferenceEquals(BindingGroup, group) || !ReferenceEquals(SourceItem, item))
        {
            return;
        }

        _needsValidation = true;
        _isDirty = true;
    }

    /// <summary>Scopes notification reads and preserves a dirty value before its data context changes.</summary>
    /// <param name="transferring">The requested source-to-target transfer state.</param>
    /// <param name="failed">Whether the notification getter failed before target transfer.</param>
    /// <returns>The previous state to restore after the observer finishes reading.</returns>
    private bool ExchangeNotificationTransfer(bool transferring, bool failed)
    {
        var previous = _transferringTarget;
        _transferringTarget = transferring;
        if (transferring && !previous)
        {
            PreserveSharedProposalForContextChange();
        }

        if (failed)
        {
            _isDirty = false;
        }

        return previous;
    }

    /// <summary>Captures an ordinary data-context proposal before the observer switches sources.</summary>
    private void PreserveSharedProposalForContextChange()
    {
        if (_source.IsDirectSourceChange || !_isDirty || BindingGroup is not { SharesProposedValues: true } group ||
            ParentBinding.HasExplicitSource || ParentBinding.RelativeSource is not null || ParentBinding.ElementName is not null ||
            Target is not FrameworkElement element || ReferenceEquals(element.DataContext, DataItem))
        {
            return;
        }

        group.PreserveSharedProposal(this);
    }

    /// <summary>Writes a group proposal only when the binding has a source update to perform.</summary>
    /// <param name="value">The prevalidated proposal.</param>
    /// <returns>Whether no write was required or the source setter succeeded.</returns>
    private bool WriteBindingGroupProposal(object? value) =>
        !_isDirty || ReferenceEquals(value, Binding.DoNothing) || AttemptSourceUpdate(value, out _);

    /// <summary>Checks whether the candidate group accepts this binding by name or source identity.</summary>
    /// <param name="candidate">The candidate group.</param>
    /// <param name="requestedName">The requested group name.</param>
    /// <returns>Whether this binding belongs to the group.</returns>
    private bool JoinsBindingGroup(BindingGroup candidate, string? requestedName) => !string.IsNullOrEmpty(requestedName)
        ? string.Equals(requestedName, candidate.Name, StringComparison.Ordinal)
        : ReferenceEquals(DataItem, candidate.Owner?.GetValue(FrameworkElement.DataContextProperty));

    /// <summary>Finds the group this binding would join if it wrote its source, even when it is read-only.</summary>
    /// <param name="element">The binding target.</param>
    /// <returns>The group, or null.</returns>
    private BindingGroup? FindProposalGroup(FrameworkElement element)
    {
        var requestedName = _priorityOwner?.ParentPriorityBinding.BindingGroupName ?? ParentBinding.BindingGroupName;
        var candidate = string.IsNullOrEmpty(requestedName)
            ? element.BindingGroup
            : FindNamedBindingGroup(element, requestedName);
        return candidate is not null && JoinsBindingGroup(candidate, requestedName) ? candidate : null;
    }

    /// <summary>Gets the value the initial transfer converts: a proposal retained by the group, or else the source value.</summary>
    /// <param name="sourceValue">The value read from the source.</param>
    /// <returns>The value to convert for the target.</returns>
    private object? ResolveInitialSourceValue(object? sourceValue) => TryGetInitialSharedProposal(out var proposed) ? proposed : sourceValue;

    /// <summary>Replaces the source value of the initial transfer with the proposal a group retained for the same source property.</summary>
    /// <param name="sourceValue">The converted proposal, or the unavailable sentinel when it did not convert.</param>
    /// <returns>Whether a retained proposal supplies the initial value.</returns>
    private bool TryGetInitialSharedProposal(out object? sourceValue)
    {
        sourceValue = DependencyProperty.UnsetValue;
        if (_hasLookedForSharedProposal || WritesSource || IsDetached || !IsPriorityActive || Target is not FrameworkElement element ||
            SourceItem is not { } item || SourcePropertyName is not { Length: > 0 } property)
        {
            return false;
        }

        // The first transfer can run before the data context reaches the target, so the lookup waits for the first one that has a source item.
        _hasLookedForSharedProposal = true;

        return FindProposalGroup(element) is { SharesProposedValues: true } group && group.TryUseSharedProposal(this, item, property, out sourceValue);
    }
}

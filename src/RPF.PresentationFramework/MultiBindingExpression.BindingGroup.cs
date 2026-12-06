// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Data/MultiBindingExpression.cs.
namespace System.Windows.Data;

/// <content>Provides binding-group participation of a multi-binding.</content>
public sealed partial class MultiBindingExpression
{
    /// <summary>The child values the reverse converter produced for the group transaction in progress, or null when none are pending.</summary>
    private object?[]? _groupRaw;

    /// <summary>The child values after their own conversion for the group transaction in progress, or null when none are pending.</summary>
    private object?[]? _groupConverted;

    /// <summary>Stores whether the implicit group waits for a previous-data child to find its predecessor.</summary>
    private bool _previousDataGroupPending;

    /// <summary>Gets whether the group transaction in progress holds the split edit of this expression.</summary>
    internal bool HasGroupProposals => _groupRaw is not null;

    /// <summary>Gets whether a target edit waits for the group instead of writing the sources at once.</summary>
    private bool DefersToBindingGroup => BindingGroup is not null && ParentMultiBinding.UpdateSourceTrigger == UpdateSourceTrigger.Default;

    /// <inheritdoc/>
    internal override void RefreshBindingGroupMembership()
    {
        if (IsDetached || HasExplicitBindingGroup || Target is not FrameworkElement element)
        {
            return;
        }

        var name = ParentMultiBinding.BindingGroupName;
        SetBindingGroup(string.IsNullOrEmpty(name) ? FindImplicitBindingGroup(element) : BindingExpression.FindNamedBindingGroup(element, name), false);
    }

    /// <summary>Gets the source objects that the children write to, so the group can run their edit transactions.</summary>
    /// <returns>The distinct source owners of the writable children.</returns>
    internal object[] GetGroupItems()
    {
        List<object> items = [];
        foreach (var child in _children)
        {
            if (child.WritesSource && child.GetSourceItem(null) is { } item && !items.Contains(item))
            {
                items.Add(item);
            }
        }

        return [.. items];
    }

    /// <summary>Gets the proposals that the children hold for the pending edit of the target.</summary>
    /// <param name="validateRaw">Whether the raw-value rules run and the reverse converter splits the edit; otherwise each child holds the target value.</param>
    /// <param name="proposals">The proposals, empty when no edit is pending.</param>
    /// <returns>Whether the raw stage accepted the edit.</returns>
    internal bool TryGetGroupProposals(bool validateRaw, out ChildProposal[] proposals)
    {
        proposals = [];
        _groupRaw = null;
        _groupConverted = null;
        if (IsDetached || !_isDirty || !WritesSource || _updatingSource || !EnsureChildren())
        {
            return true;
        }

        if (!validateRaw)
        {
            var targets = new object?[_children.Length];
            Array.Fill(targets, NormalizeRawTargetNull(Target.GetValue(TargetProperty!)));
            proposals = CreateChildProposals(targets);
            return true;
        }

        if (!TrySplitTarget(out _groupRaw))
        {
            return false;
        }

        if (_groupRaw is null || IsDetached)
        {
            return !IsDetached;
        }

        proposals = CreateChildProposals(_groupRaw);
        return true;
    }

    /// <summary>Converts the split edit for each child source and runs the converted-value rules.</summary>
    /// <returns>Whether every child converted and the rules accepted the values.</returns>
    internal bool TryConvertGroupProposals()
    {
        if (_groupRaw is not { } raw || IsDetached)
        {
            return !IsDetached;
        }

        var converted = new object?[Math.Min(raw.Length, _children.Length)];
        for (var index = 0; index < converted.Length; index++)
        {
            var child = _children[index];
            converted[index] = child.ValidateStep(raw[index], ValidationStep.RawProposedValue) ? child.ConvertBack(raw[index]) : DependencyProperty.UnsetValue;
            if (IsDetached)
            {
                return false;
            }
        }

        _groupConverted = converted;
        return ValidateRules(converted, ValidationStep.ConvertedProposedValue);
    }

    /// <summary>Gets the value that the conversion produced for one child.</summary>
    /// <param name="childIndex">The child position.</param>
    /// <returns>The converted value, or the unavailable sentinel.</returns>
    internal object? GetGroupConvertedValue(int childIndex) =>
        _groupConverted is { } converted && childIndex < converted.Length ? converted[childIndex] : DependencyProperty.UnsetValue;

    /// <summary>Writes the child values that the group prepared and refreshes the target.</summary>
    /// <returns>Whether the writing succeeded or nothing was pending.</returns>
    internal bool UpdateSourceFromBindingGroup()
    {
        var values = _groupConverted;
        if (values is null || IsDetached)
        {
            return true;
        }

        var wroteSource = WriteConvertedValues(values);
        if (IsDetached)
        {
            return true;
        }

        Binding.NotifyDataTransfer(ParentBindingBase, Target, TargetProperty, source: true);
        if (!wroteSource)
        {
            return false;
        }

        _isDirty = false;
        var result = ValidateRules(values, ValidationStep.UpdatedValue);
        if (_mode == BindingMode.TwoWay && !IsDetached)
        {
            RetransferAfterSourceUpdate();
        }

        return result;
    }

    /// <summary>Runs the committed-value rules and ends the group transaction of this expression.</summary>
    /// <returns>Whether the rules accepted the committed values.</returns>
    internal bool ValidateGroupCommittedValues()
    {
        var values = _groupConverted;
        _groupRaw = null;
        _groupConverted = null;
        return values is null || IsDetached || ValidateRules(values, ValidationStep.CommittedValue);
    }

    /// <summary>Checks whether a child writes its source, where Default follows the metadata of the target property as for a single binding.</summary>
    /// <param name="child">The child definition.</param>
    /// <param name="metadata">The metadata of the target property.</param>
    /// <returns>Whether the child direction writes its source.</returns>
    private static bool ChildWritesSource(Binding child, FrameworkPropertyMetadata? metadata)
    {
        var mode = child.Mode;
        if (mode == BindingMode.Default)
        {
            mode = metadata?.BindsTwoWayByDefault == true ? BindingMode.TwoWay : BindingMode.OneWay;
        }

        return mode is BindingMode.TwoWay or BindingMode.OneWayToSource;
    }

    /// <summary>Checks whether a child resolves its source through the data context of the target; a previous-data child has its own context element.</summary>
    /// <param name="child">The child definition.</param>
    /// <returns>Whether the child uses the data context.</returns>
    private static bool UsesDataContext(Binding child) =>
        !child.HasExplicitSource && child.RelativeSource is null && string.IsNullOrEmpty(child.ElementName);

    /// <summary>Gets the logical parent of an element, or else its visual parent.</summary>
    /// <param name="current">The element.</param>
    /// <returns>The parent, or null at the root.</returns>
    private static DependencyObject? GetParent(DependencyObject current) => current switch
    {
        FrameworkElement { Parent: { } parent } => parent,
        FrameworkContentElement { Parent: { } parent } => parent,
        Visual visual => visual.ParentVisual,
        _ => null,
    };

    /// <summary>Gets the group of a context element when the element has the data context of the owner of that group.</summary>
    /// <param name="context">The element whose data context a child resolves against.</param>
    /// <returns>The group, or null when there is none or the data contexts differ.</returns>
    private static BindingGroup? GetGroupSharingDataContext(FrameworkElement? context) =>
        context?.BindingGroup is { Owner: { } owner } group &&
        Equals(context.GetValue(FrameworkElement.DataContextProperty), owner.GetValue(FrameworkElement.DataContextProperty))
            ? group
            : null;

    /// <summary>Finds the implicit group the way WPF does for the children in order: the first child that writes its source and has a context element decides.</summary>
    /// <param name="element">The binding target.</param>
    /// <returns>The group, or null when the multi-binding stays ungrouped.</returns>
    private BindingGroup? FindImplicitBindingGroup(FrameworkElement element)
    {
        _previousDataGroupPending = false;
        if (!WritesSource)
        {
            return null;
        }

        var metadata = TargetProperty!.GetMetadata(Target.GetType()) as FrameworkPropertyMetadata;
        for (var index = 0; index < _definitions.Length; index++)
        {
            if (ChildWritesSource(_definitions[index], metadata) && TryDecideImplicitBindingGroup(index, element, out var group))
            {
                return group;
            }
        }

        return null;
    }

    /// <summary>Lets one writing child decide the implicit group: a child through the data context uses the target, a previous-data child uses its predecessor.</summary>
    /// <param name="index">The position of the child.</param>
    /// <param name="element">The binding target.</param>
    /// <param name="group">The group the child decided on, or null when it decided against joining or the decision waits.</param>
    /// <returns>Whether the child decided; a child without a context element does not.</returns>
    private bool TryDecideImplicitBindingGroup(int index, FrameworkElement element, out BindingGroup? group)
    {
        group = null;
        var child = _definitions[index];
        if (child.RelativeSource?.Mode != RelativeSourceMode.PreviousData)
        {
            if (!UsesDataContext(child))
            {
                return false;
            }

            group = GetGroupSharingDataContext(GetContextElement(element));
            return true;
        }

        if (!TryGetPreviousDataElement(index, out var previous))
        {
            _previousDataGroupPending = true;
            return true;
        }

        group = previous is null ? null : GetGroupSharingDataContext(previous);
        return previous is not null;
    }

    /// <summary>Resolves the predecessor element of a previous-data child, creating the children when they do not exist yet.</summary>
    /// <param name="index">The position of the child.</param>
    /// <param name="previous">The predecessor, or null when the child has none.</param>
    /// <returns>False while the predecessor is not known yet.</returns>
    private bool TryGetPreviousDataElement(int index, out FrameworkElement? previous)
    {
        previous = null;
        return EnsureChildren() && index < _children.Length && _children[index].TryGetPreviousDataElement(out previous);
    }

    /// <summary>Gets the element whose data context a child resolves against: the target, or its framework parent where the target property sets the data context.</summary>
    /// <param name="element">The binding target.</param>
    /// <returns>The context element, or null when there is none.</returns>
    private FrameworkElement? GetContextElement(FrameworkElement element)
    {
        var setsContext = TargetProperty == FrameworkElement.DataContextProperty ||
            (element is ContentPresenter && TargetProperty == ContentPresenter.ContentProperty);
        if (!setsContext)
        {
            return element;
        }

        var parent = GetParent(element);
        while (parent is not null and not FrameworkElement)
        {
            parent = GetParent(parent);
        }

        return parent as FrameworkElement;
    }

    /// <summary>Creates the proposals of the writable children that have a resolved source property.</summary>
    /// <param name="values">The raw value of each child.</param>
    /// <returns>The proposals.</returns>
    private ChildProposal[] CreateChildProposals(object?[] values)
    {
        List<ChildProposal> proposals = [];
        for (var index = 0; index < values.Length && index < _children.Length; index++)
        {
            var value = values[index];
            var child = _children[index];
            if (child.WritesSource && !ReferenceEquals(value, Binding.DoNothing) && child.GetSourceItem(null) is { } item &&
                child.SourcePropertyName is { Length: > 0 } name)
            {
                proposals.Add(new(index, item, name, value));
            }
        }

        return [.. proposals];
    }

    /// <summary>Describes the proposed value of one child of the aggregate.</summary>
    /// <param name="ChildIndex">The position of the child.</param>
    /// <param name="Item">The source object the child writes.</param>
    /// <param name="PropertyName">The source property the child writes.</param>
    /// <param name="RawValue">The value the reverse converter produced for the child.</param>
    internal readonly record struct ChildProposal(int ChildIndex, object Item, string PropertyName, object? RawValue);
}

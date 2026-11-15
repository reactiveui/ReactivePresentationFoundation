// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonGroup.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon.Primitives;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>The sizes of the group: which size of the controls goes with which size of the group.</content>
public partial class RibbonGroup
{
    /// <summary>The number of controls that become smaller together when a group is reduced.</summary>
    private const int ReductionStep = 3;

    /// <summary>Coerces the group size definitions: a value of the application is kept, an empty default collection is replaced by the derived sizes.</summary>
    /// <param name="d">The group.</param>
    /// <param name="baseValue">The value before coercion.</param>
    /// <returns>The coerced value.</returns>
    private static RibbonGroupSizeDefinitionBaseCollection CoerceGroupSizeDefinitions(DependencyObject d, object baseValue)
    {
        var group = (RibbonGroup)d;
        var defaultCollection = group._defaultGroupSizeDefinitionsRef.Target as RibbonGroupSizeDefinitionBaseCollection;
        var returnValue = baseValue as RibbonGroupSizeDefinitionBaseCollection;
        if (baseValue is null || (returnValue is { Count: 0 } && ReferenceEquals(returnValue, defaultCollection)))
        {
            // Until the containers are generated the value stays as it is, assuming that it is coerced again afterwards.
            returnValue = GetSizesToCoerce(group);
        }

        if (returnValue is not null)
        {
            return returnValue;
        }

        if (defaultCollection is null)
        {
            defaultCollection = [];
            group._defaultGroupSizeDefinitionsRef = new(defaultCollection);
        }

        return defaultCollection;
    }

    /// <summary>Gets the sizes of a group that has none of its own: until the containers are generated what it has, then those derived from its controls.</summary>
    /// <param name="group">The group.</param>
    /// <returns>The sizes; null when the group has no items.</returns>
    private static RibbonGroupSizeDefinitionBaseCollection GetSizesToCoerce(RibbonGroup group)
    {
        if (group.ItemContainerGenerator.Status != GeneratorStatus.ContainersGenerated)
        {
            return group.GroupSizeDefinitions;
        }

        _ = group.TryCreateGroupSizeDefinitions(out var derived);
        return derived;
    }

    /// <summary>Keeps the position of the size in range when the sizes change, and applies the size at the position.</summary>
    /// <param name="d">The group.</param>
    /// <param name="e">The change.</param>
    private static void OnGroupSizeDefinitionsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ribbonGroup = (RibbonGroup)d;
        var collection = ribbonGroup.GroupSizeDefinitions;
        if (collection is null)
        {
            return;
        }

        if (ribbonGroup._sizeDefinitionIndex >= collection.Count)
        {
            ribbonGroup._sizeDefinitionIndex = collection.Count - 1;
        }

        if (!ribbonGroup._groupPrepared || ribbonGroup._sizeDefinitionIndex < 0)
        {
            return;
        }

        ribbonGroup.ApplyGroupSizeDefinitionBase(collection[ribbonGroup._sizeDefinitionIndex]);
    }

    /// <summary>
    /// Makes a size that shrinks three consecutive controls of the same size, looking backwards from an index. Large controls with a label become
    /// small with a label, small controls with a label become small without one.
    /// </summary>
    /// <param name="groupSizeDefinition">The size to reduce.</param>
    /// <param name="repeatStartIndex">The index to start looking at, and then the index of the first reduced control.</param>
    /// <returns>The reduced size; null when there are no three consecutive controls that can be made smaller.</returns>
    private static RibbonGroupSizeDefinition ReduceGroupSizeDefinition(RibbonGroupSizeDefinition groupSizeDefinition, ref int repeatStartIndex)
    {
        if (!TryFindReducibleRun(groupSizeDefinition, ref repeatStartIndex))
        {
            return null;
        }

        var reduced = new RibbonGroupSizeDefinition();
        for (var i = 0; i < repeatStartIndex; i++)
        {
            reduced.ControlSizeDefinitions.Add((RibbonControlSizeDefinition)groupSizeDefinition.ControlSizeDefinitions[i].Clone());
        }

        var repeated = groupSizeDefinition.ControlSizeDefinitions[repeatStartIndex];
        var isNewLabelVisible = repeated.ImageSize == RibbonImageSize.Large && repeated.IsLabelVisible;
        for (var i = 0; i < ReductionStep; i++)
        {
            reduced.ControlSizeDefinitions.Add(new RibbonControlSizeDefinition { ImageSize = RibbonImageSize.Small, IsLabelVisible = isNewLabelVisible });
        }

        for (var i = repeatStartIndex + ReductionStep; i < groupSizeDefinition.ControlSizeDefinitions.Count; i++)
        {
            reduced.ControlSizeDefinitions.Add((RibbonControlSizeDefinition)groupSizeDefinition.ControlSizeDefinitions[i].Clone());
        }

        return reduced;
    }

    /// <summary>Looks backwards from an index for three consecutive controls of the same size that can be made smaller.</summary>
    /// <param name="groupSizeDefinition">The size.</param>
    /// <param name="repeatStartIndex">The index to start looking at, and then the index of the first of the three controls.</param>
    /// <returns>Whether three such controls were found.</returns>
    private static bool TryFindReducibleRun(RibbonGroupSizeDefinition groupSizeDefinition, ref int repeatStartIndex)
    {
        var lastControlSize = groupSizeDefinition.ControlSizeDefinitions[repeatStartIndex];
        var sameSizeCount = 1;
        for (var i = repeatStartIndex - 1; i >= 0; i--)
        {
            var controlSize = groupSizeDefinition.ControlSizeDefinitions[i];
            if (controlSize.ImageSize != RibbonImageSize.Collapsed
                && (controlSize.IsLabelVisible || controlSize.ImageSize == RibbonImageSize.Large)
                && controlSize.ImageSize == lastControlSize.ImageSize
                && controlSize.IsLabelVisible == lastControlSize.IsLabelVisible)
            {
                sameSizeCount++;
                if (sameSizeCount == ReductionStep)
                {
                    repeatStartIndex = i;
                    break;
                }
            }
            else
            {
                sameSizeCount = 1;
            }

            lastControlSize = controlSize;
        }

        return sameSizeCount == ReductionStep;
    }

    /// <summary>Tells whether the first controls of a size are large with a label.</summary>
    /// <param name="large">The size.</param>
    /// <param name="count">The number of controls to look at.</param>
    /// <returns>Whether each of them is large with a label.</returns>
    private static bool AreLargeWithLabel(RibbonGroupSizeDefinition large, int count)
    {
        for (var i = 0; i < count; i++)
        {
            if (large.ControlSizeDefinitions[i].ImageSize != RibbonImageSize.Large || !large.ControlSizeDefinitions[i].IsLabelVisible)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets the position of an element among the sizes of the controls of a size of the group.</summary>
    /// <param name="groupSizeDefinitions">The sizes of the group.</param>
    /// <param name="groupSizeDefinition">The size that is looked for.</param>
    /// <returns>The sizes of the controls of the last size before it that has some; an empty collection when there is none.</returns>
    private static RibbonControlSizeDefinitionCollection FindPrecedingControlDefinitions(
        RibbonGroupSizeDefinitionBaseCollection groupSizeDefinitions,
        RibbonGroupSizeDefinitionBase groupSizeDefinition)
    {
        for (var i = 0; i < groupSizeDefinitions.Count; i++)
        {
            if (ReferenceEquals(groupSizeDefinitions[i], groupSizeDefinition))
            {
                return [];
            }

            if (groupSizeDefinitions[i] is RibbonGroupSizeDefinition { ControlSizeDefinitions: { Count: > 0 } controlSizeDefinitions })
            {
                return controlSizeDefinitions;
            }
        }

        return [];
    }

    /// <summary>Gets the default size of the content of a ribbon control.</summary>
    /// <param name="ribbonControl">The container, or null.</param>
    /// <returns>The default size; null when there is no content.</returns>
    private static RibbonControlSizeDefinition GetDefaultControlSizeDefinition(RibbonControl ribbonControl)
    {
        var contentChild = ribbonControl?.ContentChild;
        if (contentChild is null)
        {
            return null;
        }

        var controlSizeDefinition = RibbonControlService.GetDefaultControlSizeDefinition(contentChild);
        if (controlSizeDefinition is not null)
        {
            return controlSizeDefinition;
        }

        contentChild.CoerceValue(RibbonControlService.DefaultControlSizeDefinitionProperty);
        return RibbonControlService.GetDefaultControlSizeDefinition(contentChild);
    }

    /// <summary>Derives the sizes from the controls of the group: the largest, then smaller ones, then the collapsed one.</summary>
    /// <param name="result">The sizes; null without items.</param>
    /// <returns>Whether the group has items to derive sizes from.</returns>
    private bool TryCreateGroupSizeDefinitions(out RibbonGroupSizeDefinitionBaseCollection result)
    {
        var large = GetLargeGroupSizeDefinition();
        if (large is null)
        {
            result = null;
            return false;
        }

        result = [large];
        AddReducedGroupSizeDefinitions(result, large);
        result.Add(new RibbonGroupSizeDefinition { IsCollapsed = true });
        result.Freeze();
        return true;
    }

    /// <summary>
    /// Builds the largest size of the group from the default sizes the controls have for their images and labels. A control without a container yet is
    /// assumed to be in its largest variant.
    /// </summary>
    /// <returns>The size; null without items.</returns>
    private RibbonGroupSizeDefinition GetLargeGroupSizeDefinition()
    {
        if (Items.IsEmpty)
        {
            return null;
        }

        var largeGroupSizeDefinition = new RibbonGroupSizeDefinition();
        if (IsCollapsed && _itemsPresenter?.ApplyTemplate() == true)
        {
            // The containers are needed to derive the sizes, so a collapsed group generates them now.
            _itemsPresenter.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        }

        for (var i = 0; i < Items.Count; i++)
        {
            var controlSizeDefinition = GetDefaultControlSizeDefinition(ItemContainerGenerator.ContainerFromIndex(i) as RibbonControl) ?? new RibbonControlSizeDefinition();
            largeGroupSizeDefinition.ControlSizeDefinitions.Add(controlSizeDefinition);
        }

        return largeGroupSizeDefinition;
    }

    /// <summary>Adds the smaller sizes of a group to the sizes: more than three controls shrink three at a time, two or three controls shrink all at once.</summary>
    /// <param name="result">The sizes, which hold the large size.</param>
    /// <param name="large">The large size.</param>
    private void AddReducedGroupSizeDefinitions(RibbonGroupSizeDefinitionBaseCollection result, RibbonGroupSizeDefinition large)
    {
        if (Items.Count > ReductionStep)
        {
            // Successively smaller sizes shrink three consecutive controls of the same size, looping backwards from the end.
            // L L L L -> L M M M -> L S S S -> collapsed; L L L L L L -> L L L M M M -> M M M M M M -> M M M S S S -> S S S S S S -> collapsed.
            var last = large;
            var lastRepeatStartIndex = last.ControlSizeDefinitions.Count - 1;
            while (ReduceGroupSizeDefinition(last, ref lastRepeatStartIndex) is { } reduced)
            {
                result.Add(reduced);
                last = reduced;
                if (lastRepeatStartIndex < ReductionStep)
                {
                    lastRepeatStartIndex = last.ControlSizeDefinitions.Count - 1;
                }
            }

            return;
        }

        // A group of two or three large controls with labels goes to a size with small controls with labels; the small ones do not shrink further.
        if (Items.Count < 2 || !AreLargeWithLabel(large, Items.Count))
        {
            return;
        }

        var medium = new RibbonGroupSizeDefinition();
        for (var i = 0; i < Items.Count; i++)
        {
            medium.ControlSizeDefinitions.Add(new RibbonControlSizeDefinition { ImageSize = RibbonImageSize.Small, IsLabelVisible = true });
        }

        result.Add(medium);
    }

    /// <summary>Gets the size of the control at an index in a size of the group.</summary>
    /// <param name="groupDefinition">The size of the group.</param>
    /// <param name="index">The index of the control.</param>
    /// <returns>The size; a collapsed group without sizes for its controls takes those of the last size before it that has some; null when there is none.</returns>
    private RibbonControlSizeDefinition GetControlSizeDefinitionAt(RibbonGroupSizeDefinition groupDefinition, int index)
    {
        var controlSizeDefinitions = groupDefinition.ControlSizeDefinitions;
        if (IsCollapsed && (controlSizeDefinitions is null || controlSizeDefinitions.Count == 0))
        {
            controlSizeDefinitions = GetControlDefinitionsForCollapsedGroup(groupDefinition);
        }

        return controlSizeDefinitions is not null && index < controlSizeDefinitions.Count ? controlSizeDefinitions[index] : null;
    }

    /// <summary>Gives a container the size at its index in the size of the group that is applied.</summary>
    /// <param name="element">The container.</param>
    private void PrepareContainerSize(DependencyObject element)
    {
        var index = ItemContainerGenerator.IndexFromContainer(element);
        var groupSizeDefinitions = GroupSizeDefinitions;
        if (_sizeDefinitionIndex < 0 || _sizeDefinitionIndex >= groupSizeDefinitions.Count || groupSizeDefinitions[_sizeDefinitionIndex] is not RibbonGroupSizeDefinition groupDefinition)
        {
            return;
        }

        var controlSizeDefinition = GetControlSizeDefinitionAt(groupDefinition, index);
        if (controlSizeDefinition is null)
        {
            element.ClearValue(RibbonControlService.ControlSizeDefinitionProperty);
            return;
        }

        RibbonControlService.SetControlSizeDefinition(element, controlSizeDefinition);
    }

    /// <summary>Applies a size of the group: the collapsed state, the visibility of the presenters, and the sizes of the controls or the template.</summary>
    /// <param name="definition">The size, or null for the default one.</param>
    private void ApplyGroupSizeDefinitionBase(RibbonGroupSizeDefinitionBase definition)
    {
        definition ??= DefaultGroupSizeDefinition;
        var remeasure = false;
        if (definition.IsCollapsed != IsCollapsed)
        {
            IsCollapsed = definition.IsCollapsed;
            remeasure = true;
        }

        if (definition is RibbonGroupSizeDefinition groupSizeDefinition)
        {
            remeasure |= ShowItemsPresenter();
            RemeasureForPresenter(remeasure);
            ApplyGroupSizeDefinition(groupSizeDefinition);
            return;
        }

        if (definition is not RibbonGroupTemplateSizeDefinition groupTemplateSizeDefinition)
        {
            return;
        }

        _ = SetAppropriatePresenterVisibility(Visibility.Collapsed);
        if (remeasure)
        {
            Measure(DesiredSize);
        }

        ApplyGroupTemplateSizeDefinition(groupTemplateSizeDefinition);
    }

    /// <summary>Shows the items presenter, and has the group measured again when it was hidden.</summary>
    /// <returns>Whether the items presenter became visible.</returns>
    private bool ShowItemsPresenter()
    {
        if (!SetAppropriatePresenterVisibility(Visibility.Visible))
        {
            return false;
        }

        TreeHelper.InvalidateMeasureForVisualAncestorPath<RibbonGroup>(_itemsPresenter);
        return true;
    }

    /// <summary>Measures the group again with its desired size when the items became visible or its collapsed state changed.</summary>
    /// <param name="remeasure">Whether the group is measured.</param>
    private void RemeasureForPresenter(bool remeasure)
    {
        if (!remeasure)
        {
            return;
        }

        Measure(DesiredSize);
    }

    /// <summary>Shows the items or the content of a template size definition.</summary>
    /// <param name="itemsPresenterVisibility">The visibility of the items presenter.</param>
    /// <returns>Whether the items presenter became visible, so that the group needs to be measured again.</returns>
    private bool SetAppropriatePresenterVisibility(Visibility itemsPresenterVisibility)
    {
        var remeasure = false;
        if (_itemsPresenter is not null && _itemsPresenter.Visibility != itemsPresenterVisibility)
        {
            _itemsPresenter.Visibility = itemsPresenterVisibility;
            remeasure = itemsPresenterVisibility == Visibility.Visible;
        }

        if (_templateContentControl is not null)
        {
            _templateContentControl.Visibility = itemsPresenterVisibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        }

        return remeasure;
    }

    /// <summary>Finds the sizes of the controls a collapsed size takes: those of the nearest larger size that has some.</summary>
    /// <param name="groupSizeDefinition">The collapsed size.</param>
    /// <returns>The sizes of the controls; null when there are none.</returns>
    private RibbonControlSizeDefinitionCollection GetControlDefinitionsForCollapsedGroup(RibbonGroupSizeDefinition groupSizeDefinition) =>
        FindPrecedingControlDefinitions(GroupSizeDefinitions, groupSizeDefinition);

    /// <summary>Gives each container the size of the control at its position in a size of the group.</summary>
    /// <param name="groupSizeDefinition">The size of the group.</param>
    private void ApplyGroupSizeDefinition(RibbonGroupSizeDefinition groupSizeDefinition)
    {
        var controlSizeDefinitions = groupSizeDefinition.ControlSizeDefinitions;
        if (IsCollapsed && (controlSizeDefinitions is null || controlSizeDefinitions.Count == 0))
        {
            controlSizeDefinitions = GetControlDefinitionsForCollapsedGroup(groupSizeDefinition);
        }

        var numDefinedSizes = controlSizeDefinitions?.Count ?? 0;
        for (var i = 0; i < Items.Count; i++)
        {
            var container = ItemContainerGenerator.ContainerFromIndex(i);
            if (container is null)
            {
                continue;
            }

            if (controlSizeDefinitions is not null && i < numDefinedSizes)
            {
                RibbonControlService.SetControlSizeDefinition(container, controlSizeDefinitions[i]);
            }
            else
            {
                container.ClearValue(RibbonControlService.ControlSizeDefinitionProperty);
            }

            TreeHelper.InvalidateMeasureForVisualAncestorPath<RibbonGroup>(container);
        }
    }

    /// <summary>Shows the template of a template size definition; a collapsed group without a template takes the one of the nearest larger size.</summary>
    /// <param name="grouptemplateSizeDefinition">The template size definition.</param>
    private void ApplyGroupTemplateSizeDefinition(RibbonGroupTemplateSizeDefinition grouptemplateSizeDefinition)
    {
        var contentTemplate = grouptemplateSizeDefinition.ContentTemplate;
        if (IsCollapsed && contentTemplate is null)
        {
            contentTemplate = FindPrecedingContentTemplate(grouptemplateSizeDefinition);
        }

        if (contentTemplate is null || _templateContentControl is null)
        {
            return;
        }

        _templateContentControl.ContentTemplate = contentTemplate;
        if (IsCollapsed)
        {
            return;
        }

        _templateContentControl.Measure(_templateContentControl.DesiredSize);
        _ = RibbonHelper.FixMeasureInvalidationPaths(_templateContentControl);
        TreeHelper.InvalidateMeasureForVisualAncestorPath<RibbonGroup>(_templateContentControl);
    }

    /// <summary>Finds the template of the nearest larger template size definition that has one.</summary>
    /// <param name="grouptemplateSizeDefinition">The template size definition without a template.</param>
    /// <returns>The template; null when there is none.</returns>
    private DataTemplate FindPrecedingContentTemplate(RibbonGroupTemplateSizeDefinition grouptemplateSizeDefinition)
    {
        var groupSizeDefinitions = GroupSizeDefinitions;
        for (var i = 0; i < groupSizeDefinitions.Count; i++)
        {
            var current = groupSizeDefinitions[i];
            if (ReferenceEquals(current, grouptemplateSizeDefinition))
            {
                return null;
            }

            if (current is RibbonGroupTemplateSizeDefinition { ContentTemplate: { } template })
            {
                return template;
            }
        }

        return null;
    }

    /// <summary>Computes the sizes of the group again, and applies the one at the current position.</summary>
    private void UpdateGroupSizeDefinitionsCallback()
    {
        CoerceValue(GroupSizeDefinitionsProperty);
        var collection = GroupSizeDefinitions;
        if (collection is { Count: > 0 } && _groupPrepared)
        {
            _sizeDefinitionIndex = Math.Min(Math.Max(_sizeDefinitionIndex, 0), collection.Count - 1);
            ApplyGroupSizeDefinitionBase(collection[_sizeDefinitionIndex]);
            _ = SetAppropriatePresenterVisibility(collection[_sizeDefinitionIndex] is RibbonGroupSizeDefinition ? Visibility.Visible : Visibility.Collapsed);
            TreeHelper.FindVisualAncestor<RibbonGroupsPanel>(this)?.InvalidateCachedMeasure();
        }

        _groupSizeUpdatePending = false;
    }
}

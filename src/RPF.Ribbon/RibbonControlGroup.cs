// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonControlGroup.cs.
using System.Windows.Automation.Peers;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Shows ribbon controls side by side as one group with a common border, and gives all of them the size of the group.</summary>
public partial class RibbonControlGroup : ItemsControl
{
    /// <summary>Identifies the <see cref="ControlSizeDefinition"/> dependency property.</summary>
    public static readonly DependencyProperty ControlSizeDefinitionProperty =
        RibbonControlService.ControlSizeDefinitionProperty.AddOwner(typeof(RibbonControlGroup), new FrameworkPropertyMetadata(OnControlSizeDefinitionChanged));

    /// <summary>Identifies the <see cref="Ribbon"/> dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty = RibbonControlService.RibbonProperty.AddOwner(typeof(RibbonControlGroup));

    /// <summary>Initializes static members of the <see cref="RibbonControlGroup"/> class.</summary>
    static RibbonControlGroup()
    {
        var ownerType = typeof(RibbonControlGroup);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        FocusableProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false));
        var template = new ItemsPanelTemplate { StandaloneFactory = static () => new StackPanel { Orientation = Orientation.Horizontal } };
        template.Seal();
        ItemsPanelProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(template));
        RibbonControlService.DefaultControlSizeDefinitionProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(null, CoerceDefaultControlSizeDefinition));
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Gets or sets the size the controls of the group are shown in.</summary>
    public RibbonControlSizeDefinition ControlSizeDefinition
    {
        get => RibbonControlService.GetControlSizeDefinition(this);
        set => RibbonControlService.SetControlSizeDefinition(this, value);
    }

    /// <summary>Gets the ribbon the group belongs to.</summary>
    public Ribbon Ribbon => RibbonControlService.GetRibbon(this);

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        CoerceValue(ControlSizeDefinitionProperty);
        base.OnApplyTemplate();
    }

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride() => new RibbonControl();

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is RibbonControl;

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        var ribbonControl = (RibbonControl)element;
        ribbonControl.IsInControlGroup = true;
        ribbonControl.ControlSizeDefinition = ControlSizeDefinition;
    }

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        base.ClearContainerForItemOverride(element, item);
        RibbonHelper.ClearPseudoInheritedProperties(element);
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonControlGroupAutomationPeer(this);

    /// <summary>Gives the new size of the group to its containers.</summary>
    /// <param name="d">The group.</param>
    /// <param name="e">The change.</param>
    private static void OnControlSizeDefinitionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((RibbonControlGroup)d).TransferPseudoInheritedProperties();

    /// <summary>
    /// Computes the size a group has when none is set: the largest image and the label that any of its visible controls shows by default.
    /// </summary>
    /// <param name="d">The group.</param>
    /// <param name="baseValue">The size that was set.</param>
    /// <returns>The size that was set, else the computed one; null when no control of the group has a default size.</returns>
    private static object CoerceDefaultControlSizeDefinition(DependencyObject d, object baseValue)
    {
        if (baseValue is not null)
        {
            return baseValue;
        }

        var group = (RibbonControlGroup)d;
        var imageSize = RibbonImageSize.Collapsed;
        var isLabelVisible = false;
        var childFound = false;
        for (var index = 0; index < group.Items.Count && !(isLabelVisible && imageSize == RibbonImageSize.Large); index++)
        {
            if (GetDefaultSizeOfItem(group, index) is not { } size)
            {
                continue;
            }

            childFound = true;
            if (imageSize == RibbonImageSize.Collapsed || size.ImageSize == RibbonImageSize.Large)
            {
                imageSize = size.ImageSize;
            }

            isLabelVisible |= size.IsLabelVisible;
        }

        return childFound ? RibbonControlSizeDefinition.GetFrozenControlSizeDefinition(imageSize, isLabelVisible) : null;
    }

    /// <summary>Gets the default size of the control that shows an item of a group.</summary>
    /// <param name="group">The group.</param>
    /// <param name="index">The index of the item.</param>
    /// <returns>The default size; null when the item has no visible control or the control has no default size.</returns>
    private static RibbonControlSizeDefinition GetDefaultSizeOfItem(RibbonControlGroup group, int index)
    {
        if (group.ItemContainerGenerator.ContainerFromIndex(index) is not RibbonControl { Visibility: not Visibility.Collapsed, ContentChild: { Visibility: not Visibility.Collapsed } contentChild })
        {
            return null;
        }

        if (RibbonControlService.GetDefaultControlSizeDefinition(contentChild) is { } size)
        {
            return size;
        }

        contentChild.CoerceValue(RibbonControlService.DefaultControlSizeDefinitionProperty);
        return RibbonControlService.GetDefaultControlSizeDefinition(contentChild);
    }

    /// <summary>Hands the size of the group down to the containers of its items.</summary>
    private void TransferPseudoInheritedProperties()
    {
        for (var index = 0; index < Items.Count; index++)
        {
            if (ItemContainerGenerator.ContainerFromIndex(index) is { } child)
            {
                RibbonHelper.TransferPseudoInheritedProperties(this, child);
            }
        }
    }
}

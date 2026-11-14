// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonControl.cs.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>
/// The container a ribbon group, a control group or the quick access toolbar wraps an item in. It hands the size and the placement the
/// item gets there down to the control that shows the item.
/// </summary>
[TemplatePart(Name = ContentPresenterPart, Type = typeof(RibbonContentPresenter))]
public partial class RibbonControl : ContentControl
{
    /// <summary>Identifies the <see cref="ControlSizeDefinition"/> dependency property.</summary>
    public static readonly DependencyProperty ControlSizeDefinitionProperty =
        RibbonControlService.ControlSizeDefinitionProperty.AddOwner(typeof(RibbonControl));

    /// <summary>Identifies the <see cref="IsInControlGroup"/> dependency property.</summary>
    public static readonly DependencyProperty IsInControlGroupProperty =
        RibbonControlService.IsInControlGroupProperty.AddOwner(typeof(RibbonControl));

    /// <summary>Identifies the <see cref="IsInQuickAccessToolBar"/> dependency property.</summary>
    public static readonly DependencyProperty IsInQuickAccessToolBarProperty =
        RibbonControlService.IsInQuickAccessToolBarProperty.AddOwner(typeof(RibbonControl));

    /// <summary>Identifies the property that holds the item this container was generated for.</summary>
    internal static readonly DependencyProperty ItemForItemContainerProperty = ItemContainerGenerator.ItemForItemContainerProperty.AddOwner(typeof(RibbonControl));

    /// <summary>The name of the template part that presents the content.</summary>
    private const string ContentPresenterPart = "PART_ContentPresenter";

    /// <summary>The template part that presents the content.</summary>
    private RibbonContentPresenter _partContentPresenter;

    /// <summary>Initializes static members of the <see cref="RibbonControl"/> class.</summary>
    static RibbonControl()
    {
        var ownerType = typeof(RibbonControl);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        FocusableProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false));
        IsInQuickAccessToolBarProperty.OverrideMetadata(
            ownerType,
            new FrameworkPropertyMetadata(OnPseudoInheritedPropertyChanged),
            RibbonControlService.IsInQuickAccessToolBarPropertyKey);
        IsInControlGroupProperty.OverrideMetadata(
            ownerType,
            new FrameworkPropertyMetadata(OnPseudoInheritedPropertyChanged),
            RibbonControlService.IsInControlGroupPropertyKey);
        ControlSizeDefinitionProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnControlSizeDefinitionChanged, CoerceControlSizeDefinition));
        ItemForItemContainerProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnItemForItemContainerChanged));
        AutomationProperties.IsOffscreenBehaviorProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(IsOffscreenBehavior.FromClip));
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Gets or sets the size the control is shown in.</summary>
    public RibbonControlSizeDefinition ControlSizeDefinition
    {
        get => RibbonControlService.GetControlSizeDefinition(this);
        set => RibbonControlService.SetControlSizeDefinition(this, value);
    }

    /// <summary>Gets a value indicating whether the control is in a control group.</summary>
    public bool IsInControlGroup
    {
        get => RibbonControlService.GetIsInControlGroup(this);
        internal set => RibbonControlService.SetIsInControlGroup(this, value);
    }

    /// <summary>Gets a value indicating whether the control is in the quick access toolbar.</summary>
    public bool IsInQuickAccessToolBar
    {
        get => RibbonControlService.GetIsInQuickAccessToolBar(this);
        internal set => RibbonControlService.SetIsInQuickAccessToolBar(this, value);
    }

    /// <summary>Gets the element that shows the content; null before the template is applied.</summary>
    internal UIElement ContentChild => _partContentPresenter?.ContentChild;

    /// <summary>Gets a value indicating whether the element that shows the content has a large image.</summary>
    internal bool ChildHasLargeImage => _partContentPresenter is { ChildHasLargeImage: true };

    /// <summary>Gets a value indicating whether the element that shows the content has a small image.</summary>
    internal bool ChildHasSmallImage => _partContentPresenter is { ChildHasSmallImage: true };

    /// <summary>Gets a value indicating whether the element that shows the content has a label.</summary>
    internal bool ChildHasLabel => _partContentPresenter is { ChildHasLabel: true };

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _partContentPresenter = GetTemplateChild(ContentPresenterPart) as RibbonContentPresenter;
        TransferPseudoInheritedProperties();
    }

    /// <summary>Gets whether the content is shown by a ribbon group, which is how a group appears in the quick access toolbar.</summary>
    /// <returns>True when the first visual below the content presenter is a ribbon group.</returns>
    internal bool HostsRibbonGroup() =>
        _partContentPresenter is not null &&
        VisualTreeHelper.GetChildrenCount(_partContentPresenter) > 0 &&
        VisualTreeHelper.GetChild(_partContentPresenter, 0) is RibbonGroup;

    /// <inheritdoc/>
    protected override void OnTemplateChanged(ControlTemplate oldTemplate, ControlTemplate newTemplate)
    {
        base.OnTemplateChanged(oldTemplate, newTemplate);
        if (oldTemplate is null || _partContentPresenter is null)
        {
            return;
        }

        RibbonHelper.ClearPseudoInheritedProperties(_partContentPresenter);
        _partContentPresenter = null;
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonControlAutomationPeer(this);

    /// <summary>
    /// Makes this container answer for the position of its item in the set of items, and for the size of that set, when the item is an
    /// element: UI Automation finds the item, which is shown inside the container, and asks the container.
    /// </summary>
    /// <param name="d">The container.</param>
    /// <param name="e">The change of the item.</param>
    private static void OnItemForItemContainerChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is UIElement previous)
        {
            previous.PositionAndSizeOfSetController = null;
        }

        if (e.NewValue is not UIElement current)
        {
            return;
        }

        current.PositionAndSizeOfSetController = (RibbonControl)d;
    }

    /// <summary>Hands the size down and makes sure the next layout reaches every element the new size affects.</summary>
    /// <param name="d">The control.</param>
    /// <param name="e">The change.</param>
    private static void OnControlSizeDefinitionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (RibbonControl)d;
        control.TransferPseudoInheritedProperties();
        _ = RibbonHelper.FixMeasureInvalidationPaths(control);
    }

    /// <summary>Keeps the size as it was set: the container has no size of its own to fall back to, unlike the control it shows.</summary>
    /// <param name="d">The control.</param>
    /// <param name="baseValue">The size that was set.</param>
    /// <returns>The same size.</returns>
    private static object CoerceControlSizeDefinition(DependencyObject d, object baseValue) => baseValue;

    /// <summary>Hands the placement down again when it changes.</summary>
    /// <param name="d">The control.</param>
    /// <param name="e">The change.</param>
    private static void OnPseudoInheritedPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((RibbonControl)d).TransferPseudoInheritedProperties();

    /// <summary>Hands the size and the placement of this control down to its content presenter.</summary>
    private void TransferPseudoInheritedProperties()
    {
        if (_partContentPresenter is null)
        {
            return;
        }

        RibbonHelper.TransferPseudoInheritedProperties(this, _partContentPresenter);
    }
}

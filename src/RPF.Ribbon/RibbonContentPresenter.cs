// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonContentPresenter.cs.
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>
/// Presents the content of a ribbon control and hands the settings the control gets from its place in the ribbon (its size, whether it is
/// in the quick access toolbar or in a control group, and its ribbon) down to the element that shows the content.
/// </summary>
public class RibbonContentPresenter : ContentPresenter
{
    /// <summary>Identifies the <see cref="ControlSizeDefinition"/> dependency property.</summary>
    public static readonly DependencyProperty ControlSizeDefinitionProperty =
        RibbonControlService.ControlSizeDefinitionProperty.AddOwner(typeof(RibbonContentPresenter));

    /// <summary>Identifies the <see cref="IsInControlGroup"/> dependency property.</summary>
    public static readonly DependencyProperty IsInControlGroupProperty =
        RibbonControlService.IsInControlGroupProperty.AddOwner(typeof(RibbonContentPresenter));

    /// <summary>Identifies the <see cref="IsInQuickAccessToolBar"/> dependency property.</summary>
    public static readonly DependencyProperty IsInQuickAccessToolBarProperty =
        RibbonControlService.IsInQuickAccessToolBarProperty.AddOwner(typeof(RibbonContentPresenter));

    /// <summary>The element that shows the content: the root of the data template, or the content itself when it is an element.</summary>
    private FrameworkElement _templateRoot;

    /// <summary>Initializes static members of the <see cref="RibbonContentPresenter"/> class.</summary>
    static RibbonContentPresenter()
    {
        var ownerType = typeof(RibbonContentPresenter);
        IsInQuickAccessToolBarProperty.OverrideMetadata(
            ownerType,
            new FrameworkPropertyMetadata(OnPseudoInheritedPropertyChanged),
            RibbonControlService.IsInQuickAccessToolBarPropertyKey);
        IsInControlGroupProperty.OverrideMetadata(
            ownerType,
            new FrameworkPropertyMetadata(OnPseudoInheritedPropertyChanged),
            RibbonControlService.IsInControlGroupPropertyKey);
        ControlSizeDefinitionProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnPseudoInheritedPropertyChanged, CoerceControlSizeDefinition));
        RibbonControlService.RibbonPropertyKey.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(OnPseudoInheritedPropertyChanged));
    }

    /// <summary>Gets or sets the size the presented control is shown in.</summary>
    public RibbonControlSizeDefinition ControlSizeDefinition
    {
        get => RibbonControlService.GetControlSizeDefinition(this);
        set => RibbonControlService.SetControlSizeDefinition(this, value);
    }

    /// <summary>Gets a value indicating whether the presented control is in a control group.</summary>
    public bool IsInControlGroup
    {
        get => RibbonControlService.GetIsInControlGroup(this);
        internal set => RibbonControlService.SetIsInControlGroup(this, value);
    }

    /// <summary>Gets a value indicating whether the presented control is in the quick access toolbar.</summary>
    public bool IsInQuickAccessToolBar
    {
        get => RibbonControlService.GetIsInQuickAccessToolBar(this);
        internal set => RibbonControlService.SetIsInQuickAccessToolBar(this, value);
    }

    /// <summary>Gets the element that shows the content; null before there is one.</summary>
    internal UIElement ContentChild => _templateRoot;

    /// <summary>Gets a value indicating whether the element that shows the content has a large image.</summary>
    internal bool ChildHasLargeImage => _templateRoot is not null && RibbonControlService.GetLargeImageSource(_templateRoot) is not null;

    /// <summary>Gets a value indicating whether the element that shows the content has a small image.</summary>
    internal bool ChildHasSmallImage => _templateRoot is not null && RibbonControlService.GetSmallImageSource(_templateRoot) is not null;

    /// <summary>Gets a value indicating whether the element that shows the content has a label.</summary>
    internal bool ChildHasLabel => _templateRoot is not null && !string.IsNullOrEmpty(RibbonControlService.GetLabel(_templateRoot));

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (VisualTreeHelper.GetChildrenCount(this) > 0)
        {
            _templateRoot = VisualTreeHelper.GetChild(this, 0) as FrameworkElement;
        }

        TransferPseudoInheritedProperties();
    }

    /// <summary>
    /// Follows the element that shows the content. WPF learns about it when the data template is applied; RPF also presents content that
    /// is an element without a template, so the element is taken when it becomes the visual child and released when it stops being it.
    /// </summary>
    /// <param name="visualAdded">The visual that was added; null when one was removed.</param>
    /// <param name="visualRemoved">The visual that was removed; null when one was added.</param>
    protected internal override void OnVisualChildrenChanged(DependencyObject visualAdded, DependencyObject visualRemoved)
    {
        base.OnVisualChildrenChanged(visualAdded, visualRemoved);
        if (visualRemoved is not null && ReferenceEquals(visualRemoved, _templateRoot))
        {
            ReleaseTemplateRoot();
        }

        if (visualAdded is not FrameworkElement root)
        {
            return;
        }

        _templateRoot = root;
        TransferPseudoInheritedProperties();
    }

    /// <inheritdoc/>
    protected override void OnTemplateChanged(DataTemplate oldTemplate, DataTemplate newTemplate)
    {
        base.OnTemplateChanged(oldTemplate, newTemplate);
        if (oldTemplate is null)
        {
            return;
        }

        ReleaseTemplateRoot();
    }

    /// <summary>Hands the settings down again when one of them changes.</summary>
    /// <param name="d">The presenter.</param>
    /// <param name="e">The change.</param>
    private static void OnPseudoInheritedPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((RibbonContentPresenter)d).TransferPseudoInheritedProperties();

    /// <summary>Keeps the size as it was set: a presenter has no size of its own to fall back to, unlike a ribbon control.</summary>
    /// <param name="d">The presenter.</param>
    /// <param name="baseValue">The size that was set.</param>
    /// <returns>The same size.</returns>
    private static object CoerceControlSizeDefinition(DependencyObject d, object baseValue) => baseValue;

    /// <summary>Takes the settings back from the element that showed the content and forgets it.</summary>
    private void ReleaseTemplateRoot()
    {
        RibbonHelper.ClearPseudoInheritedProperties(_templateRoot);
        _templateRoot?.ClearValue(RibbonControlService.RibbonPropertyKey);
        _templateRoot = null;
    }

    /// <summary>Hands the ribbon and the settings of this presenter down to the element that shows the content.</summary>
    private void TransferPseudoInheritedProperties()
    {
        if (_templateRoot is null)
        {
            return;
        }

        RibbonControlService.SetRibbon(_templateRoot, RibbonControlService.GetRibbon(this));
        RibbonHelper.TransferPseudoInheritedProperties(this, _templateRoot);
    }
}

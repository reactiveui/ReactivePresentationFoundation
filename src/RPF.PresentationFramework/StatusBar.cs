// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;

namespace System.Windows.Controls.Primitives;

/// <summary>Displays a horizontal strip of <see cref="StatusBarItem"/> entries.</summary>
public class StatusBar : ItemsControl
{
    /// <summary>Identifies the ItemContainerTemplateSelector dependency property.</summary>
    public static readonly DependencyProperty ItemContainerTemplateSelectorProperty = DependencyProperty.Register(
        nameof(ItemContainerTemplateSelector),
        typeof(ItemContainerTemplateSelector),
        typeof(StatusBar),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Identifies the UsesItemContainerTemplate dependency property.</summary>
    public static readonly DependencyProperty UsesItemContainerTemplateProperty = DependencyProperty.Register(
        nameof(UsesItemContainerTemplate),
        typeof(bool),
        typeof(StatusBar),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Initializes static members of the <see cref="StatusBar"/> class.</summary>
    static StatusBar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(StatusBar), new FrameworkPropertyMetadata(typeof(StatusBar)));
        IsTabStopProperty.OverrideMetadata(typeof(StatusBar), new FrameworkPropertyMetadata(false));

        // As in WPF, the items of a status bar are docked, and the last one fills the room that is left.
        var template = new ItemsPanelTemplate { StandaloneFactory = static () => new DockPanel() };
        template.Seal();
        ItemsPanelProperty.OverrideMetadata(typeof(StatusBar), new FrameworkPropertyMetadata(template));
    }

    /// <summary>Initializes a new instance of the status bar with horizontal item presentation.</summary>
    public StatusBar() => ItemPresentation.Orientation = Orientation.Horizontal;

    /// <summary>Gets the resource key of the default separator style.</summary>
    public static ResourceKey SeparatorStyleKey => new ComponentResourceKey(typeof(StatusBar), "SeparatorStyleKey");

    /// <summary>Gets or sets the selector that chooses the template of each item container.</summary>
    public ItemContainerTemplateSelector? ItemContainerTemplateSelector
    {
        get => (ItemContainerTemplateSelector?)GetValue(ItemContainerTemplateSelectorProperty);
        set => SetValue(ItemContainerTemplateSelectorProperty, value);
    }

    /// <summary>Gets or sets a value that indicates whether item containers use the item container template.</summary>
    public bool UsesItemContainerTemplate
    {
        get => (bool)GetValue(UsesItemContainerTemplateProperty)!;
        set => SetValue(UsesItemContainerTemplateProperty, value);
    }

    /// <summary>Creates a status bar item container for each non-container item.</summary>
    /// <returns>A new status bar item container.</returns>
    protected override DependencyObject GetContainerForItemOverride() => new StatusBarItem();

    /// <summary>Uses existing status bar items and separators directly as their own containers.</summary>
    /// <param name="item">The item being added.</param>
    /// <returns>True when the item is a status bar item or a separator.</returns>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is StatusBarItem or Separator;

    /// <summary>Gets a value that indicates whether the container style should be applied to the container.</summary>
    /// <param name="container">The item container.</param>
    /// <param name="item">The item.</param>
    /// <returns>True when the container style should be applied.</returns>
    protected override bool ShouldApplyItemContainerStyle(DependencyObject container, object item) => item is not Separator;

    /// <summary>Prepares an item container using the status bar presentation.</summary>
    /// <param name="element">The item container.</param>
    /// <param name="item">The item.</param>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is not Separator separator)
        {
            return;
        }

        // A separator takes the separator style of the status bar unless it has a style of its own.
        if (DependencyPropertyHelper.GetValueSource(separator, StyleProperty).BaseValueSource <= BaseValueSource.ImplicitStyleReference)
        {
            separator.SetResourceReference(StyleProperty, SeparatorStyleKey);
        }

        separator.DefaultStyleKey = SeparatorStyleKey;
    }

    /// <summary>Creates the automation peer for the status bar.</summary>
    /// <returns>The automation peer, or null when none is supplied.</returns>
    protected override AutomationPeer? OnCreateAutomationPeer() => new StatusBarAutomationPeer(this);
}

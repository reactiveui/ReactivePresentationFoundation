// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Peers;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon quick access tool bar.</summary>
[SuppressMessage("Design", "SST2318", Justification = "Each method raises the routed event carried by its own event data.")]
public class RibbonQuickAccessToolBar : ItemsControl
{
    /// <summary>Identifies the clone routed event.</summary>
    public static readonly RoutedEvent CloneEvent =
        EventManager.RegisterRoutedEvent("Clone", RoutingStrategy.Bubble, typeof(RibbonQuickAccessToolBarCloneEventHandler), typeof(RibbonQuickAccessToolBar));

    /// <summary>Identifies the customize menu button dependency property.</summary>
    public static readonly DependencyProperty CustomizeMenuButtonProperty =
        DependencyProperty.Register(nameof(CustomizeMenuButton), typeof(RibbonMenuButton), typeof(RibbonQuickAccessToolBar));

    /// <summary>Identifies the has overflow items dependency property.</summary>
    public static readonly DependencyProperty HasOverflowItemsProperty;

    /// <summary>Identifies the is overflow item dependency property.</summary>
    public static readonly DependencyProperty IsOverflowItemProperty = DependencyProperty.RegisterAttached("IsOverflowItem", typeof(bool), typeof(RibbonQuickAccessToolBar));

    /// <summary>Identifies the is overflow open dependency property.</summary>
    public static readonly DependencyProperty IsOverflowOpenProperty = DependencyProperty.Register(nameof(IsOverflowOpen), typeof(bool), typeof(RibbonQuickAccessToolBar));

    /// <summary>Identifies the ribbon dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty;

    /// <summary>Stores the key that writes the has overflow items dependency property.</summary>
    private static readonly DependencyPropertyKey HasOverflowItemsPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(HasOverflowItems), typeof(bool), typeof(RibbonQuickAccessToolBar), new(default(bool)));

    /// <summary>Stores the key that writes the ribbon dependency property.</summary>
    private static readonly DependencyPropertyKey RibbonPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(Ribbon), typeof(Ribbon), typeof(RibbonQuickAccessToolBar), new(default(Ribbon)));

    /// <summary>Initializes static members of the <see cref="RibbonQuickAccessToolBar"/> class.</summary>
    static RibbonQuickAccessToolBar()
    {
        HasOverflowItemsProperty = HasOverflowItemsPropertyKey.DependencyProperty;
        RibbonProperty = RibbonPropertyKey.DependencyProperty;
    }

    /// <summary>Gets or sets the customize menu button.</summary>
    public RibbonMenuButton CustomizeMenuButton
    {
        get => (RibbonMenuButton)GetValue(CustomizeMenuButtonProperty);
        set => SetValue(CustomizeMenuButtonProperty, value);
    }

    /// <summary>Gets a value indicating whether has overflow items applies.</summary>
    public bool HasOverflowItems
    {
        get => (bool)GetValue(HasOverflowItemsProperty);
    }

    /// <summary>Gets or sets a value indicating whether is overflow open applies.</summary>
    public bool IsOverflowOpen
    {
        get => (bool)GetValue(IsOverflowOpenProperty);
        set => SetValue(IsOverflowOpenProperty, value);
    }

    /// <summary>Gets the ribbon.</summary>
    public Ribbon Ribbon
    {
        get => (Ribbon)GetValue(RibbonProperty);
    }

    /// <summary>Performs the add clone handler operation.</summary>
    /// <param name="element">The element.</param>
    /// <param name="handler">The handler.</param>
    public static void AddCloneHandler(DependencyObject element, RibbonQuickAccessToolBarCloneEventHandler handler) => EventTarget(element).AddHandler(CloneEvent, handler);

    /// <summary>Gets the is overflow item.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public static bool GetIsOverflowItem(DependencyObject element) => (bool)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(IsOverflowItemProperty);

    /// <summary>Performs the remove clone handler operation.</summary>
    /// <param name="element">The element.</param>
    /// <param name="handler">The handler.</param>
    public static void RemoveCloneHandler(DependencyObject element, RibbonQuickAccessToolBarCloneEventHandler handler) => EventTarget(element).RemoveHandler(CloneEvent, handler);

    /// <summary>Responds to the activating key tip notification.</summary>
    /// <param name="e">The e.</param>
    protected virtual void OnActivatingKeyTip(ActivatingKeyTipEventArgs e) =>
        throw new NotSupportedException("RibbonQuickAccessToolBar.OnActivatingKeyTip is not implemented by RPF yet.");

    /// <summary>Responds to the create automation peer notification.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonQuickAccessToolBarAutomationPeer(this);

    /// <summary>Responds to the preview key tip accessed notification.</summary>
    /// <param name="e">The e.</param>
    protected virtual void OnPreviewKeyTipAccessed(KeyTipAccessedEventArgs e) =>
        throw new NotSupportedException("RibbonQuickAccessToolBar.OnPreviewKeyTipAccessed is not implemented by RPF yet.");

    /// <summary>Gets the element that owns routed event handlers for an attached event.</summary>
    /// <param name="element">The element to attach to.</param>
    /// <returns>The element as a routed event source.</returns>
    private static UIElement EventTarget(DependencyObject element) =>
        element as UIElement ?? throw new ArgumentException("The element must be a UIElement.", nameof(element));
}

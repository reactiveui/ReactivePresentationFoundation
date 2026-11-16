// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Displays a row of commands and controls that a tool bar tray arranges in bands.</summary>
public class ToolBar : HeaderedItemsControl
{
    /// <summary>Identifies the Band dependency property, which is the band of the tray that holds the tool bar.</summary>
    public static readonly DependencyProperty BandProperty = DependencyProperty.Register(
        nameof(Band),
        typeof(int),
        typeof(ToolBar),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Identifies the BandIndex dependency property, which is the position of the tool bar within its band.</summary>
    public static readonly DependencyProperty BandIndexProperty = DependencyProperty.Register(
        nameof(BandIndex),
        typeof(int),
        typeof(ToolBar),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Identifies the HasOverflowItems dependency property.</summary>
    public static readonly DependencyProperty HasOverflowItemsProperty;

    /// <summary>Identifies the IsOverflowItem attached dependency property, which is true for items placed in the overflow.</summary>
    public static readonly DependencyProperty IsOverflowItemProperty;

    /// <summary>Identifies the IsOverflowOpen dependency property.</summary>
    public static readonly DependencyProperty IsOverflowOpenProperty = DependencyProperty.Register(
        nameof(IsOverflowOpen),
        typeof(bool),
        typeof(ToolBar),
        new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the Orientation dependency property, which the tool bar tray sets.</summary>
    public static readonly DependencyProperty OrientationProperty;

    /// <summary>Identifies the OverflowMode attached dependency property, which controls whether an item can move to the overflow.</summary>
    public static readonly DependencyProperty OverflowModeProperty = DependencyProperty.RegisterAttached(
        nameof(OverflowMode),
        typeof(OverflowMode),
        typeof(ToolBar),
        new FrameworkPropertyMetadata(OverflowMode.AsNeeded, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Authorizes the tool bar to set whether it has overflow items.</summary>
    private static readonly DependencyPropertyKey HasOverflowItemsPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasOverflowItems),
        typeof(bool),
        typeof(ToolBar),
        new FrameworkPropertyMetadata(false));

    /// <summary>Authorizes the tool bar to set whether an item is in the overflow.</summary>
    private static readonly DependencyPropertyKey IsOverflowItemPropertyKey = DependencyProperty.RegisterAttachedReadOnly(
        "IsOverflowItem",
        typeof(bool),
        typeof(ToolBar),
        new FrameworkPropertyMetadata(false));

    /// <summary>Authorizes the tool bar tray to set the orientation of the tool bar.</summary>
    private static readonly DependencyPropertyKey OrientationPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(Orientation),
        typeof(Orientation),
        typeof(ToolBar),
        new FrameworkPropertyMetadata(Orientation.Horizontal, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Initializes the public read-only properties from their keys.</summary>
    static ToolBar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ToolBar), new FrameworkPropertyMetadata(typeof(ToolBar)));
        HasOverflowItemsProperty = HasOverflowItemsPropertyKey.DependencyProperty;
        IsOverflowItemProperty = IsOverflowItemPropertyKey.DependencyProperty;
        OrientationProperty = OrientationPropertyKey.DependencyProperty;
    }

    /// <summary>Gets the resource key of the default button style.</summary>
    public static ResourceKey ButtonStyleKey => new ComponentResourceKey(typeof(ToolBar), "ButtonStyleKey");

    /// <summary>Gets the resource key of the default check box style.</summary>
    public static ResourceKey CheckBoxStyleKey => new ComponentResourceKey(typeof(ToolBar), "CheckBoxStyleKey");

    /// <summary>Gets the resource key of the default combo box style.</summary>
    public static ResourceKey ComboBoxStyleKey => new ComponentResourceKey(typeof(ToolBar), "ComboBoxStyleKey");

    /// <summary>Gets the resource key of the default menu style.</summary>
    public static ResourceKey MenuStyleKey => new ComponentResourceKey(typeof(ToolBar), "MenuStyleKey");

    /// <summary>Gets the resource key of the default radio button style.</summary>
    public static ResourceKey RadioButtonStyleKey => new ComponentResourceKey(typeof(ToolBar), "RadioButtonStyleKey");

    /// <summary>Gets the resource key of the default separator style.</summary>
    public static ResourceKey SeparatorStyleKey => new ComponentResourceKey(typeof(ToolBar), "SeparatorStyleKey");

    /// <summary>Gets the resource key of the default text box style.</summary>
    public static ResourceKey TextBoxStyleKey => new ComponentResourceKey(typeof(ToolBar), "TextBoxStyleKey");

    /// <summary>Gets the resource key of the default toggle button style.</summary>
    public static ResourceKey ToggleButtonStyleKey => new ComponentResourceKey(typeof(ToolBar), "ToggleButtonStyleKey");

    /// <summary>Gets or sets the band of the tray that holds the tool bar.</summary>
    public int Band
    {
        get => (int)GetValue(BandProperty)!;
        set => SetValue(BandProperty, value);
    }

    /// <summary>Gets or sets the position of the tool bar within its band.</summary>
    public int BandIndex
    {
        get => (int)GetValue(BandIndexProperty)!;
        set => SetValue(BandIndexProperty, value);
    }

    /// <summary>Gets a value that indicates whether the tool bar has items in its overflow.</summary>
    public bool HasOverflowItems => (bool)GetValue(HasOverflowItemsProperty)!;

    /// <summary>Gets or sets a value that indicates whether the overflow of the tool bar is open.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsOverflowOpen
    {
        get => (bool)GetValue(IsOverflowOpenProperty)!;
        set => SetValue(IsOverflowOpenProperty, value);
    }

    /// <summary>Gets the orientation of the tool bar, which the tool bar tray sets.</summary>
    public Orientation Orientation => (Orientation)GetValue(OrientationProperty)!;

    /// <summary>Gets a value that indicates whether an element is in the overflow of its tool bar.</summary>
    /// <param name="element">The element.</param>
    /// <returns>True when the element is in the overflow.</returns>
    public static bool GetIsOverflowItem(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsOverflowItemProperty)!;
    }

    /// <summary>Gets the overflow mode of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The overflow mode.</returns>
    public static OverflowMode GetOverflowMode(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (OverflowMode)element.GetValue(OverflowModeProperty)!;
    }

    /// <summary>Sets the overflow mode of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="mode">The overflow mode.</param>
    public static void SetOverflowMode(DependencyObject element, OverflowMode mode)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(OverflowModeProperty, mode);
    }

    /// <summary>Sets the orientation of the tool bar as the tool bar tray reports it.</summary>
    /// <param name="value">The orientation.</param>
    internal void SetToolBarOrientation(Orientation value) => SetValue(OrientationPropertyKey, value);

    /// <summary>Measures the tool bar with the base items layout.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The desired size.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF FrameworkElement override parameter name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF FrameworkElement override parameter name.")]
    protected override Size MeasureOverride(Size constraint) => base.MeasureOverride(constraint);

    /// <summary>Creates the automation peer of the tool bar.</summary>
    /// <returns>The tool bar automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new ToolBarAutomationPeer(this);

    /// <summary>Handles an items change with the base items behaviour.</summary>
    /// <param name="e">The change.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Maintainability", "SST1181", Justification = "WPF 10.0.13 declares this protected override on ToolBar, so the public surface must keep it.")]
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e) => base.OnItemsChanged(e);

    /// <summary>Handles a key press with the base input behaviour.</summary>
    /// <param name="e">The key event.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Maintainability", "SST1181", Justification = "WPF 10.0.13 declares this protected override on ToolBar, so the public surface must keep it.")]
    protected override void OnKeyDown(KeyEventArgs e) => base.OnKeyDown(e);

    /// <summary>Handles a loss of mouse capture with the base input behaviour.</summary>
    /// <param name="e">The mouse event.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Maintainability", "SST1181", Justification = "WPF 10.0.13 declares this protected override on ToolBar, so the public surface must keep it.")]
    protected override void OnLostMouseCapture(MouseEventArgs e) => base.OnLostMouseCapture(e);

    /// <summary>Prepares an item container with the base items behaviour.</summary>
    /// <param name="element">The item container.</param>
    /// <param name="item">The item.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Maintainability", "SST1181", Justification = "WPF 10.0.13 declares this protected override on ToolBar, so the public surface must keep it.")]
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item) =>
        base.PrepareContainerForItemOverride(element, item);
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ToolBar.cs.
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;

namespace System.Windows.Controls;

/// <summary>Displays a row of commands and controls that a tool bar tray arranges in bands, with an overflow for the items that do not fit.</summary>
[TemplatePart(Name = ToolBarPanelTemplateName, Type = typeof(ToolBarPanel))]
[TemplatePart(Name = ToolBarOverflowPanelTemplateName, Type = typeof(ToolBarOverflowPanel))]
public class ToolBar : HeaderedItemsControl
{
    /// <summary>Identifies the Band dependency property, which is the band of the tray that holds the tool bar.</summary>
    public static readonly DependencyProperty BandProperty = DependencyProperty.Register(
        nameof(Band),
        typeof(int),
        typeof(ToolBar),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsParentMeasure));

    /// <summary>Identifies the BandIndex dependency property, which is the position of the tool bar within its band.</summary>
    public static readonly DependencyProperty BandIndexProperty = DependencyProperty.Register(
        nameof(BandIndex),
        typeof(int),
        typeof(ToolBar),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsParentMeasure));

    /// <summary>Identifies the HasOverflowItems dependency property.</summary>
    public static readonly DependencyProperty HasOverflowItemsProperty;

    /// <summary>Identifies the IsOverflowItem attached dependency property, which is true for items placed in the overflow.</summary>
    public static readonly DependencyProperty IsOverflowItemProperty;

    /// <summary>Identifies the IsOverflowOpen dependency property.</summary>
    public static readonly DependencyProperty IsOverflowOpenProperty = DependencyProperty.Register(
        nameof(IsOverflowOpen),
        typeof(bool),
        typeof(ToolBar),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnOverflowOpenChanged, CoerceIsOverflowOpen));

    /// <summary>Identifies the Orientation dependency property, which the tool bar tray sets.</summary>
    public static readonly DependencyProperty OrientationProperty;

    /// <summary>Identifies the OverflowMode attached dependency property, which controls whether an item can move to the overflow.</summary>
    public static readonly DependencyProperty OverflowModeProperty = DependencyProperty.RegisterAttached(
        nameof(OverflowMode),
        typeof(OverflowMode),
        typeof(ToolBar),
        new FrameworkPropertyMetadata(OverflowMode.AsNeeded, OnOverflowModeChanged),
        IsValidOverflowMode);

    /// <summary>Authorizes the tool bar to set whether it has overflow items.</summary>
    internal static readonly DependencyPropertyKey HasOverflowItemsPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HasOverflowItems),
        typeof(bool),
        typeof(ToolBar),
        new FrameworkPropertyMetadata(false));

    /// <summary>Authorizes the tool bar to set whether an item is in the overflow.</summary>
    internal static readonly DependencyPropertyKey IsOverflowItemPropertyKey = DependencyProperty.RegisterAttachedReadOnly(
        "IsOverflowItem",
        typeof(bool),
        typeof(ToolBar),
        new FrameworkPropertyMetadata(false));

    /// <summary>The name of the panel that holds the items of the tool bar in its template.</summary>
    private const string ToolBarPanelTemplateName = "PART_ToolBarPanel";

    /// <summary>The name of the panel that holds the overflow items of the tool bar in its template.</summary>
    private const string ToolBarOverflowPanelTemplateName = "PART_ToolBarOverflowPanel";

    /// <summary>Authorizes the tool bar to take the orientation of its tray.</summary>
    private static readonly DependencyPropertyKey OrientationPropertyKey = DependencyProperty.RegisterAttachedReadOnly(
        nameof(Orientation),
        typeof(Orientation),
        typeof(ToolBar),
        new FrameworkPropertyMetadata(Orientation.Horizontal, null, CoerceOrientation));

    /// <summary>The smallest length of the tool bar along its orientation, which is the length when everything that can overflow does.</summary>
    private double _minLength;

    /// <summary>The largest length of the tool bar along its orientation, which is the length when nothing overflows.</summary>
    private double _maxLength;

    /// <summary>Initializes the public read-only properties from their keys and the defaults of the control.</summary>
    static ToolBar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ToolBar), new FrameworkPropertyMetadata(typeof(ToolBar)));

        // The tool tip service is touched after the framework element is initialized, which the line above makes sure of.
        ToolTipService.IsEnabledProperty.OverrideMetadata(typeof(ToolBar), new FrameworkPropertyMetadata(null, CoerceToolTipIsEnabled));
        IsTabStopProperty.OverrideMetadata(typeof(ToolBar), new FrameworkPropertyMetadata(false));
        FocusableProperty.OverrideMetadata(typeof(ToolBar), new FrameworkPropertyMetadata(false));
        KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(typeof(ToolBar), new FrameworkPropertyMetadata(KeyboardNavigationMode.Cycle));
        KeyboardNavigation.TabNavigationProperty.OverrideMetadata(typeof(ToolBar), new FrameworkPropertyMetadata(KeyboardNavigationMode.Cycle));
        KeyboardNavigation.ControlTabNavigationProperty.OverrideMetadata(typeof(ToolBar), new FrameworkPropertyMetadata(KeyboardNavigationMode.Once));
        FocusManager.IsFocusScopeProperty.OverrideMetadata(typeof(ToolBar), new FrameworkPropertyMetadata(true));
        EventManager.RegisterClassHandler(typeof(ToolBar), Mouse.MouseDownEvent, new MouseButtonEventHandler(OnMouseButtonDown), true);
        EventManager.RegisterClassHandler(typeof(ToolBar), ButtonBase.ClickEvent, new RoutedEventHandler(OnClickHandler));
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
    [Bindable(true)]
    [Browsable(false)]
    [Category("Appearance")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsOverflowOpen
    {
        get => (bool)GetValue(IsOverflowOpenProperty)!;
        set => SetValue(IsOverflowOpenProperty, value);
    }

    /// <summary>Gets the orientation of the tool bar, which it takes from the tool bar tray that holds it.</summary>
    public Orientation Orientation => (Orientation)GetValue(OrientationProperty)!;

    /// <summary>Gets the smallest length of the tool bar along its orientation.</summary>
    internal double MinLength => _minLength;

    /// <summary>Gets the largest length of the tool bar along its orientation.</summary>
    internal double MaxLength => _maxLength;

    /// <summary>Gets the panel of the template that holds the items, or null when the template has none.</summary>
    internal ToolBarPanel? ToolBarPanel => FindPart<ToolBarPanel>(ToolBarPanelTemplateName);

    /// <summary>Gets the panel of the template that holds the overflow items, or null when the template has none.</summary>
    internal ToolBarOverflowPanel? ToolBarOverflowPanel => FindPart<ToolBarOverflowPanel>(ToolBarOverflowPanelTemplateName);

    /// <summary>Gets the tool bar tray that holds the tool bar, or null.</summary>
    private ToolBarTray? ToolBarTray => Parent as ToolBarTray;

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
    [AttachedPropertyBrowsableForChildren(IncludeDescendants = true)]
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

    /// <summary>Gives the orientation of the tool bar to the panel of its template, unless the panel has an orientation of its own.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (ToolBarPanel is not { } panel || DependencyPropertyHelper.GetValueSource(panel, StackPanel.OrientationProperty).BaseValueSource != BaseValueSource.Default)
        {
            return;
        }

        _ = panel.SetBinding(
            StackPanel.OrientationProperty,
            new Data.Binding { RelativeSource = Data.RelativeSource.TemplatedParent, Path = new(OrientationProperty) });
    }

    /// <summary>Records that an element is, or is not, in the overflow of its tool bar.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">True when the element is in the overflow.</param>
    internal static void SetIsOverflowItem(DependencyObject element, bool value) => element.SetValue(IsOverflowItemPropertyKey, value);

    /// <summary>Takes the orientation of the tray again, after the tray or its orientation changed.</summary>
    internal void UpdateOrientation() => CoerceValue(OrientationProperty);

    /// <summary>Takes the orientation of the tray again when the tool bar moves into or out of a tray.</summary>
    /// <param name="oldParent">The previous visual parent.</param>
    protected internal override void OnVisualParentChanged(DependencyObject oldParent)
    {
        base.OnVisualParentChanged(oldParent);
        UpdateOrientation();
    }

    /// <summary>Measures the tool bar and records the shortest and the longest length that its tray lays it out with.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The desired size.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        var desiredSize = base.MeasureOverride(constraint);
        if (ToolBarPanel is not { } panel)
        {
            return desiredSize;
        }

        // The tray lays the tool bars out by these lengths: the panel reports its own, and the space around it is added.
        var margin = panel.Margin;
        var extraLength = panel.Orientation == Orientation.Horizontal
            ? Math.Max(0.0, desiredSize.Width - panel.DesiredSize.Width + margin.Left + margin.Right)
            : Math.Max(0.0, desiredSize.Height - panel.DesiredSize.Height + margin.Top + margin.Bottom);
        _minLength = panel.MinLength + extraLength;
        _maxLength = panel.MaxLength + extraLength;
        return desiredSize;
    }

    /// <summary>Creates the automation peer of the tool bar.</summary>
    /// <returns>The tool bar automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new ToolBarAutomationPeer(this);

    /// <summary>Gives the container of an item the tool bar style of its type, unless it has a style of its own.</summary>
    /// <param name="element">The item container.</param>
    /// <param name="item">The item.</param>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is not FrameworkElement container || GetItemStyleKey(container.GetType()) is not { } key)
        {
            return;
        }

        if (DependencyPropertyHelper.GetValueSource(container, StyleProperty).BaseValueSource <= BaseValueSource.ImplicitStyleReference)
        {
            container.SetResourceReference(StyleProperty, key);
        }

        container.DefaultStyleKey = key;
    }

    /// <summary>Decides again which items are in the overflow when the items change.</summary>
    /// <param name="e">The change.</param>
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        InvalidateLayout();
        base.OnItemsChanged(e);
    }

    /// <summary>Closes the overflow when the mouse capture is lost.</summary>
    /// <param name="e">The mouse event.</param>
    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);

        // The tool bar holds the capture while its overflow is open.
        if (Mouse.Captured is not null)
        {
            return;
        }

        Close();
    }

    /// <summary>Moves the focus with Home and End and closes the overflow with Escape.</summary>
    /// <param name="e">The key event.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (e.Source is UIElement current && ReferenceEquals(ItemsControlFromItemContainer(current), this) && current.ParentVisual is Panel itemsHost)
        {
            HandleKey(e, itemsHost);
        }

        if (e.Handled)
        {
            return;
        }

        base.OnKeyDown(e);
    }

    /// <summary>Gets the orientation of the tray that holds the tool bar, or the value that was set.</summary>
    /// <param name="d">The tool bar.</param>
    /// <param name="value">The value that was set.</param>
    /// <returns>The orientation.</returns>
    private static object? CoerceOrientation(DependencyObject d, object? value) => ((ToolBar)d).ToolBarTray?.Orientation ?? value;

    /// <summary>Keeps the overflow closed until the tool bar is loaded, and opens it once it is.</summary>
    /// <param name="d">The tool bar.</param>
    /// <param name="value">The value that was set.</param>
    /// <returns>The value to use.</returns>
    private static object? CoerceIsOverflowOpen(DependencyObject d, object? value)
    {
        if (value is not true || ((ToolBar)d).IsLoaded)
        {
            return value;
        }

        ((ToolBar)d).RegisterToOpenOnLoad();
        return false;
    }

    /// <summary>Turns tool tips off while the overflow is open.</summary>
    /// <param name="d">The tool bar.</param>
    /// <param name="value">The value that was set.</param>
    /// <returns>The value to use.</returns>
    private static object? CoerceToolTipIsEnabled(DependencyObject d, object? value) => ((ToolBar)d).IsOverflowOpen ? false : value;

    /// <summary>Takes the mouse capture and the focus when the overflow opens, and gives them back when it closes.</summary>
    /// <param name="element">The tool bar.</param>
    /// <param name="e">The change.</param>
    private static void OnOverflowOpenChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        var toolBar = (ToolBar)element;
        if ((bool)e.NewValue!)
        {
            // When the overflow opens, the tool bar takes the capture.
            _ = Mouse.Capture(toolBar, CaptureMode.SubTree);
            toolBar.SetFocusOnToolBarOverflowPanel();
        }
        else
        {
            // Focus that is still in the overflow goes back to the main focus scope.
            if (toolBar.ToolBarOverflowPanel is { IsKeyboardFocusWithin: true })
            {
                _ = Keyboard.Focus(null);
            }

            if (ReferenceEquals(Mouse.Captured, toolBar))
            {
                _ = Mouse.Capture(null);
            }
        }

        toolBar.CoerceValue(ToolTipService.IsEnabledProperty);
    }

    /// <summary>Lays the tool bar out again when the overflow mode of one of its items changes.</summary>
    /// <param name="element">The item container.</param>
    /// <param name="e">The change.</param>
    private static void OnOverflowModeChanged(DependencyObject element, DependencyPropertyChangedEventArgs e) =>
        (ItemsControlFromItemContainer(element) as ToolBar)?.InvalidateLayout();

    /// <summary>Gets a value that indicates whether a value is an overflow mode.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True for an overflow mode.</returns>
    private static bool IsValidOverflowMode(object? value) => value is OverflowMode.AsNeeded or OverflowMode.Always or OverflowMode.Never;

    /// <summary>Closes the overflow for every mouse press that nothing handled.</summary>
    /// <param name="sender">The tool bar.</param>
    /// <param name="e">The event.</param>
    private static void OnMouseButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.Handled)
        {
            return;
        }

        ((ToolBar)sender).Close();
        e.Handled = true;
    }

    /// <summary>Closes the overflow when one of the buttons of the tool bar is clicked.</summary>
    /// <param name="sender">The tool bar.</param>
    /// <param name="args">The event.</param>
    private static void OnClickHandler(object sender, RoutedEventArgs args)
    {
        var toolBar = (ToolBar)sender;
        if (!toolBar.IsOverflowOpen || args.OriginalSource is not ButtonBase button || !ReferenceEquals(button.Parent, toolBar))
        {
            return;
        }

        toolBar.Close();
    }

    /// <summary>Gets the key of the tool bar style for an item of a type.</summary>
    /// <param name="type">The exact type of the container.</param>
    /// <returns>The key, or null for a type that has no tool bar style.</returns>
    private static ResourceKey? GetItemStyleKey(Type type)
    {
        if (type == typeof(Button))
        {
            return ButtonStyleKey;
        }

        if (type == typeof(ToggleButton))
        {
            return ToggleButtonStyleKey;
        }

        if (type == typeof(Separator))
        {
            return SeparatorStyleKey;
        }

        if (type == typeof(CheckBox))
        {
            return CheckBoxStyleKey;
        }

        if (type == typeof(RadioButton))
        {
            return RadioButtonStyleKey;
        }

        if (type == typeof(ComboBox))
        {
            return ComboBoxStyleKey;
        }

        if (type == typeof(TextBox))
        {
            return TextBoxStyleKey;
        }

        return type == typeof(Menu) ? MenuStyleKey : null;
    }

    /// <summary>Finds a part of the template.</summary>
    /// <typeparam name="T">The expected type of the part.</typeparam>
    /// <param name="name">The name of the part.</param>
    /// <returns>The part, or null when the template has none.</returns>
    private T? FindPart<T>(string name)
        where T : class
    {
        var child = GetTemplateChild(name);
        return child is null || child is T
            ? child as T
            : throw new NotSupportedException($"The template part {name} of a ToolBar must be a {typeof(T).Name}, not a {child.GetType()}.");
    }

    /// <summary>Opens the overflow once the tool bar is loaded, after it has rendered.</summary>
    private void RegisterToOpenOnLoad() => Loaded += OpenOnLoad;

    /// <summary>Asks for the overflow to open after the first render.</summary>
    /// <param name="sender">The tool bar.</param>
    /// <param name="e">The event.</param>
    private void OpenOnLoad(object sender, RoutedEventArgs e)
    {
        Loaded -= OpenOnLoad;
        _ = Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(CoerceIsOverflowOpenValue));
    }

    /// <summary>Evaluates the requested state of the overflow again.</summary>
    private void CoerceIsOverflowOpenValue() => CoerceValue(IsOverflowOpenProperty);

    /// <summary>Moves the focus into the overflow after it opened: to the first item for the keyboard, to the panel otherwise.</summary>
    private void SetFocusOnToolBarOverflowPanel() => _ = Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(FocusOverflowPanel));

    /// <summary>Focuses the overflow panel, or its first item when the keyboard opened the overflow.</summary>
    private void FocusOverflowPanel()
    {
        if (ToolBarOverflowPanel is not { } overflow)
        {
            return;
        }

        if (InputManager.Current.MostRecentInputDevice is KeyboardDevice)
        {
            _ = overflow.MoveFocus(new(FocusNavigationDirection.Next));
            return;
        }

        _ = overflow.Focus();
    }

    /// <summary>Makes the items be placed in the main bar or the overflow again, and the lengths be measured again.</summary>
    private void InvalidateLayout()
    {
        _minLength = 0.0;
        _maxLength = 0.0;
        InvalidateMeasure();

        // Whether an element is in the overflow is decided when the panel of the items is measured.
        ToolBarPanel?.InvalidateMeasure();
    }

    /// <summary>Handles Home, End and Escape for an item of the tool bar.</summary>
    /// <param name="e">The key event.</param>
    /// <param name="itemsHost">The panel that holds the item, which is the panel of the items or the overflow panel.</param>
    private void HandleKey(KeyEventArgs e, Panel itemsHost)
    {
        if (e.Key == Key.Escape)
        {
            CloseOnEscape();
            return;
        }

        UIElement? newFocusElement = e.Key switch
        {
            Key.Home => itemsHost.Children[0],
            Key.End => itemsHost.Children[^1],
            _ => null,
        };
        if (newFocusElement?.Focus() != true)
        {
            return;
        }

        e.Handled = true;
    }

    /// <summary>Moves the focus out of the overflow, or out of the tool bar, and closes the overflow.</summary>
    private void CloseOnEscape()
    {
        // Focus in the overflow goes to the button that opened it, otherwise the focus leaves the tool bar.
        if (ToolBarOverflowPanel is { IsKeyboardFocusWithin: true })
        {
            _ = MoveFocus(new(FocusNavigationDirection.Last));
        }
        else
        {
            _ = Keyboard.Focus(null);
        }

        Close();
    }

    /// <summary>Closes the overflow.</summary>
    private void Close() => SetCurrentValue(IsOverflowOpenProperty, false);
}

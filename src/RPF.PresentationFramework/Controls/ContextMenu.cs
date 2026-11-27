// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Presents a list of items as a transient menu that is attached to an element.</summary>
public partial class ContextMenu : MenuBase
{
    /// <summary>Identifies the horizontal displacement from the placement origin.</summary>
    public static readonly DependencyProperty HorizontalOffsetProperty = ContextMenuService.HorizontalOffsetProperty.AddOwner(typeof(ContextMenu));

    /// <summary>Identifies the vertical displacement from the placement origin.</summary>
    public static readonly DependencyProperty VerticalOffsetProperty = ContextMenuService.VerticalOffsetProperty.AddOwner(typeof(ContextMenu));

    /// <summary>Identifies whether the menu is open.</summary>
    public static readonly DependencyProperty IsOpenProperty = Popup.IsOpenProperty.AddOwner(
        typeof(ContextMenu),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>Identifies the element the menu is positioned relative to.</summary>
    public static readonly DependencyProperty PlacementTargetProperty = ContextMenuService.PlacementTargetProperty.AddOwner(typeof(ContextMenu));

    /// <summary>Identifies the rectangle the menu is positioned relative to.</summary>
    public static readonly DependencyProperty PlacementRectangleProperty = ContextMenuService.PlacementRectangleProperty.AddOwner(typeof(ContextMenu));

    /// <summary>Identifies how the menu is positioned.</summary>
    public static readonly DependencyProperty PlacementProperty = ContextMenuService.PlacementProperty.AddOwner(typeof(ContextMenu));

    /// <summary>Identifies whether the menu has a drop shadow.</summary>
    public static readonly DependencyProperty HasDropShadowProperty = ContextMenuService.HasDropShadowProperty.AddOwner(typeof(ContextMenu));

    /// <summary>Identifies the provider used for custom placement.</summary>
    public static readonly DependencyProperty CustomPopupPlacementCallbackProperty = Popup.CustomPopupPlacementCallbackProperty.AddOwner(typeof(ContextMenu));

    /// <summary>Identifies whether outside interaction leaves the menu open.</summary>
    public static readonly DependencyProperty StaysOpenProperty = Popup.StaysOpenProperty.AddOwner(typeof(ContextMenu), new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the event raised after the menu opens.</summary>
    public static readonly RoutedEvent OpenedEvent = EventManager.RegisterRoutedEvent(
        nameof(Opened),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(ContextMenu));

    /// <summary>Identifies the event raised after the menu closes.</summary>
    public static readonly RoutedEvent ClosedEvent = EventManager.RegisterRoutedEvent(
        nameof(Closed),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(ContextMenu));

    /// <summary>Stores the composed transient presenter.</summary>
    private readonly Popup _popup = new();

    /// <summary>Stores the element whose menu is being shown.</summary>
    private DependencyObject? _owner;

    /// <summary>Stores whether the menu was requested from the keyboard.</summary>
    private bool _keyboard;

    /// <summary>Prevents mirrored state changes from restarting presentation.</summary>
    private bool _synchronizing;

    /// <summary>Initializes the default menu behavior.</summary>
    static ContextMenu()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ContextMenu), new FrameworkPropertyMetadata(typeof(ContextMenu)));
        IsTabStopProperty.OverrideMetadata(typeof(ContextMenu), new FrameworkPropertyMetadata(false));
        EventManager.RegisterClassHandler(typeof(ContextMenu), AccessKeyManager.AccessKeyPressedEvent, new AccessKeyPressedEventHandler(OnAccessKeyPressed));
    }

    /// <summary>Initializes a new instance of the <see cref="ContextMenu"/> class.</summary>
    public ContextMenu()
    {
        _popup.Opened += HandlePopupOpened;
        _popup.Closed += HandlePopupClosed;
    }

    /// <summary>Occurs after the menu opens.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2304", Justification = "Preserves the public WPF RoutedEventHandler contract.")]
    public event RoutedEventHandler Opened { add => AddHandler(OpenedEvent, value); remove => RemoveHandler(OpenedEvent, value); }

    /// <summary>Occurs after the menu closes.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2304", Justification = "Preserves the public WPF RoutedEventHandler contract.")]
    public event RoutedEventHandler Closed { add => AddHandler(ClosedEvent, value); remove => RemoveHandler(ClosedEvent, value); }

    /// <summary>Gets or sets the horizontal displacement from the placement origin.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double HorizontalOffset { get => (double)GetValue(HorizontalOffsetProperty)!; set => SetValue(HorizontalOffsetProperty, value); }

    /// <summary>Gets or sets the vertical displacement from the placement origin.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double VerticalOffset { get => (double)GetValue(VerticalOffsetProperty)!; set => SetValue(VerticalOffsetProperty, value); }

    /// <summary>Gets or sets whether the menu is open.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsOpen { get => (bool)GetValue(IsOpenProperty)!; set => SetValue(IsOpenProperty, value); }

    /// <summary>Gets or sets the element the menu is positioned relative to.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public UIElement? PlacementTarget { get => (UIElement?)GetValue(PlacementTargetProperty); set => SetValue(PlacementTargetProperty, value); }

    /// <summary>Gets or sets the rectangle the menu is positioned relative to.</summary>
    public Rect PlacementRectangle { get => (Rect)GetValue(PlacementRectangleProperty)!; set => SetValue(PlacementRectangleProperty, value); }

    /// <summary>Gets or sets how the menu is positioned.</summary>
    public PlacementMode Placement { get => (PlacementMode)GetValue(PlacementProperty)!; set => SetValue(PlacementProperty, value); }

    /// <summary>Gets or sets whether the menu has a drop shadow.</summary>
    public bool HasDropShadow { get => (bool)GetValue(HasDropShadowProperty)!; set => SetValue(HasDropShadowProperty, value); }

    /// <summary>Gets or sets the custom placement provider.</summary>
    public CustomPopupPlacementCallback? CustomPopupPlacementCallback
    {
        get => (CustomPopupPlacementCallback?)GetValue(CustomPopupPlacementCallbackProperty);
        set => SetValue(CustomPopupPlacementCallbackProperty, value);
    }

    /// <summary>Gets or sets whether outside interaction leaves the menu open.</summary>
    public bool StaysOpen { get => (bool)GetValue(StaysOpenProperty)!; set => SetValue(StaysOpenProperty, value); }

    /// <summary>Shows the menu for an element.</summary>
    /// <param name="owner">The element that owns the menu.</param>
    /// <param name="keyboard">Whether the request came from the keyboard.</param>
    internal void OpenForOwner(DependencyObject owner, bool keyboard)
    {
        if (IsOpen)
        {
            IsOpen = false;
        }

        _owner = owner;
        _keyboard = keyboard;
        IsOpen = true;
    }

    /// <summary>Closes the menu after an item was chosen or the menu was dismissed.</summary>
    internal void CloseFromNavigation()
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;
    }

    /// <summary>Raises the <see cref="Opened"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnOpened(RoutedEventArgs e) => RaiseEvent(e);

    /// <summary>Raises the <see cref="Closed"/> event.</summary>
    /// <param name="e">The event data.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Maintainability", "SST2318", Justification = "WPF declares separate Opened and Closed virtual hooks that must stay independently overridable.")]
    protected virtual void OnClosed(RoutedEventArgs e) => RaiseEvent(e);

    /// <inheritdoc/>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.ContextMenuAutomationPeer(this);

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.Key is not (Key.Down or Key.Up))
        {
            return;
        }

        Navigation.Move(e.Key == Key.Down ? 1 : -1);
        e.Handled = true;
    }

    /// <inheritdoc/>
    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.Handled || e.Key != Key.Apps || !IsOpen)
        {
            return;
        }

        IsOpen = false;
        e.Handled = true;
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (_synchronizing)
        {
            return;
        }

        try
        {
            ApplyPopupChange(e);
        }
        catch
        {
            _synchronizing = true;
            try
            {
                SetCurrentValue(IsOpenProperty, _popup.IsOpen);
            }
            finally
            {
                _synchronizing = false;
            }

            throw;
        }
    }

    /// <summary>Finds the visual a content element is hosted in.</summary>
    /// <param name="owner">The owner.</param>
    /// <returns>The nearest visual owner.</returns>
    private static UIElement? FindVisual(DependencyObject? owner)
    {
        while (owner is FrameworkContentElement content)
        {
            owner = content.Parent;
        }

        return owner as UIElement;
    }

    /// <summary>Raises the closing event on the element that owned the menu.</summary>
    /// <param name="owner">The owner, if any.</param>
    private static void RaiseClosing(DependencyObject? owner)
    {
        if (owner is null)
        {
            return;
        }

        var closing = new ContextMenuEventArgs(owner, false);
        (owner as UIElement)?.RaiseEvent(closing);
        (owner as ContentElement)?.RaiseEvent(closing);
    }

    /// <summary>Applies a menu change to the transient presenter.</summary>
    /// <param name="args">The changed property.</param>
    private void ApplyPopupChange(DependencyPropertyChangedEventArgs args)
    {
        if (args.Property == IsOpenProperty)
        {
            if (IsOpen)
            {
                PreparePopup();
            }

            _popup.IsOpen = IsOpen;
        }
        else if (args.Property == StaysOpenProperty)
        {
            _popup.StaysOpen = StaysOpen;
        }
        else if (args.Property == CustomPopupPlacementCallbackProperty)
        {
            _popup.CustomPopupPlacementCallback = CustomPopupPlacementCallback;
        }
    }

    /// <summary>Resolves a menu value from the menu itself, then from the owner's attached value.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="own">The menu property.</param>
    /// <param name="attached">The attached property of the owner.</param>
    /// <returns>The effective value.</returns>
    private T Effective<T>(DependencyProperty own, DependencyProperty attached)
    {
        var useOwner = _owner is not null && ReadLocalValue(own) == DependencyProperty.UnsetValue;
        return (T)(useOwner ? _owner!.GetValue(attached) : GetValue(own))!;
    }

    /// <summary>Copies presentation settings before the menu is attached to its transient surface.</summary>
    private void PreparePopup()
    {
        var placement = Effective<PlacementMode>(PlacementProperty, ContextMenuService.PlacementProperty);
        if (_keyboard && placement is PlacementMode.MousePoint or PlacementMode.Mouse)
        {
            placement = PlacementMode.Bottom;
        }

        _popup.Placement = placement;
        _popup.PlacementTarget = Effective<UIElement?>(PlacementTargetProperty, ContextMenuService.PlacementTargetProperty) ?? FindVisual(_owner);
        _popup.PlacementRectangle = Effective<Rect>(PlacementRectangleProperty, ContextMenuService.PlacementRectangleProperty);
        _popup.HorizontalOffset = Effective<double>(HorizontalOffsetProperty, ContextMenuService.HorizontalOffsetProperty);
        _popup.VerticalOffset = Effective<double>(VerticalOffsetProperty, ContextMenuService.VerticalOffsetProperty);
        _popup.CustomPopupPlacementCallback = CustomPopupPlacementCallback;
        _popup.StaysOpen = StaysOpen;
        _popup.DataContext = ReadLocalValue(DataContextProperty) == DependencyProperty.UnsetValue && _owner is FrameworkElement fe ? fe.DataContext : DataContext;
        _popup.Child = this;
    }

    /// <summary>Publishes the opened notification.</summary>
    /// <param name="sender">The transient presenter.</param>
    /// <param name="args">The open notification.</param>
    private void HandlePopupOpened(object? sender, EventArgs args)
    {
        if (CurrentSelection is not null)
        {
            CurrentSelection = null;
        }

        IsMenuMode = true;

        // A button that is down when the menu opens must not close it when it is released.
        IgnoreNextLeftRelease = Mouse.LeftButton == MouseButtonState.Pressed;
        IgnoreNextRightRelease = Mouse.RightButton == MouseButtonState.Pressed;
        OnOpened(new(OpenedEvent, this));
    }

    /// <summary>Synchronizes native dismissal, then publishes the closed notifications.</summary>
    /// <param name="sender">The transient presenter.</param>
    /// <param name="args">The close notification.</param>
    private void HandlePopupClosed(object? sender, EventArgs args)
    {
        IgnoreNextLeftRelease = false;
        IgnoreNextRightRelease = false;
        IsMenuMode = false;
        _synchronizing = true;
        try
        {
            SetCurrentValue(IsOpenProperty, false);
        }
        finally
        {
            _synchronizing = false;
        }

        OnClosed(new(ClosedEvent, this));
        var owner = _owner;
        _owner = null;
        RaiseClosing(owner);
    }
}

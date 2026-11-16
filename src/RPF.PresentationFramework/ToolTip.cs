// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Controls;

/// <summary>Presents explanatory content in an independent transient desktop surface.</summary>
public partial class ToolTip : ContentControl
{
    /// <summary>Identifies whether explanatory content is presented.</summary>
    public static readonly DependencyProperty IsOpenProperty = Primitives.Popup.IsOpenProperty.AddOwner(
        typeof(ToolTip),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>Identifies whether outside input leaves the tooltip open.</summary>
    public static readonly DependencyProperty StaysOpenProperty = Primitives.Popup.StaysOpenProperty.AddOwner(typeof(ToolTip));

    /// <summary>Identifies the tooltip's placement mode.</summary>
    public static readonly DependencyProperty PlacementProperty = Primitives.Popup.PlacementProperty.AddOwner(typeof(ToolTip), new(Primitives.PlacementMode.Mouse));

    /// <summary>Identifies the placement reference element.</summary>
    public static readonly DependencyProperty PlacementTargetProperty = Primitives.Popup.PlacementTargetProperty.AddOwner(typeof(ToolTip));

    /// <summary>Identifies the target-relative placement rectangle.</summary>
    public static readonly DependencyProperty PlacementRectangleProperty = Primitives.Popup.PlacementRectangleProperty.AddOwner(typeof(ToolTip));

    /// <summary>Identifies the horizontal displacement.</summary>
    public static readonly DependencyProperty HorizontalOffsetProperty = Primitives.Popup.HorizontalOffsetProperty.AddOwner(typeof(ToolTip));

    /// <summary>Identifies the vertical displacement.</summary>
    public static readonly DependencyProperty VerticalOffsetProperty = Primitives.Popup.VerticalOffsetProperty.AddOwner(typeof(ToolTip));

    /// <summary>Identifies the provider used for custom tooltip placement.</summary>
    public static readonly DependencyProperty CustomPopupPlacementCallbackProperty = Primitives.Popup.CustomPopupPlacementCallbackProperty.AddOwner(typeof(ToolTip));

    /// <summary>Identifies the event raised after the tooltip is shown.</summary>
    public static readonly RoutedEvent OpenedEvent = EventManager.RegisterRoutedEvent(
        nameof(Opened),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(ToolTip));

    /// <summary>Identifies the event raised after the tooltip is dismissed.</summary>
    public static readonly RoutedEvent ClosedEvent = EventManager.RegisterRoutedEvent(
        nameof(Closed),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(ToolTip));

    /// <summary>The portable inset around explanatory content.</summary>
    private const double DefaultPadding = 6;

    /// <summary>Stores the portable outline around default explanatory content.</summary>
    private static readonly Pen DefaultOutline = RPF.Presentation.FrozenPens.Create(Brushes.Gray, 1);

    /// <summary>Stores the composed transient presenter.</summary>
    private readonly Primitives.Popup _popup = new();

    /// <summary>Prevents mirrored state changes from restarting presentation.</summary>
    private bool _synchronizing;

    /// <summary>Initializes portable explanatory content colors and nonfocusable behavior.</summary>
    static ToolTip()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ToolTip), new FrameworkPropertyMetadata(typeof(ToolTip)));
        FocusableProperty.OverrideMetadata(typeof(ToolTip), new FrameworkPropertyMetadata(false));
        PaddingProperty.OverrideMetadata(typeof(ToolTip), new FrameworkPropertyMetadata(new Thickness(DefaultPadding)));
        DefaultControlStyle.Register(typeof(ToolTip), Brushes.Black, Brushes.LightYellow);
    }

    /// <summary>Initializes a new instance of the <see cref="ToolTip"/> class.</summary>
    public ToolTip()
    {
        _popup.Opened += (_, _) => OnOpened(new(OpenedEvent));
        _popup.Closed += HandlePopupClosed;
    }

    /// <summary>Occurs after explanatory content is shown.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2304", Justification = "Preserves the public WPF RoutedEventHandler contract.")]
    public event RoutedEventHandler Opened { add => AddHandler(OpenedEvent, value); remove => RemoveHandler(OpenedEvent, value); }

    /// <summary>Occurs after explanatory content is dismissed.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2304", Justification = "Preserves the public WPF RoutedEventHandler contract.")]
    public event RoutedEventHandler Closed { add => AddHandler(ClosedEvent, value); remove => RemoveHandler(ClosedEvent, value); }

    /// <summary>Gets or sets whether the explanatory surface is open.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsOpen { get => (bool)GetValue(IsOpenProperty)!; set => SetValue(IsOpenProperty, value); }

    /// <summary>Gets or sets whether outside interaction leaves the tooltip open.</summary>
    public bool StaysOpen { get => (bool)GetValue(StaysOpenProperty)!; set => SetValue(StaysOpenProperty, value); }

    /// <summary>Gets or sets the placement anchor.</summary>
    public Primitives.PlacementMode Placement { get => (Primitives.PlacementMode)GetValue(PlacementProperty)!; set => SetValue(PlacementProperty, value); }

    /// <summary>Gets or sets the placement reference element.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public UIElement? PlacementTarget { get => (UIElement?)GetValue(PlacementTargetProperty); set => SetValue(PlacementTargetProperty, value); }

    /// <summary>Gets or sets the target-relative placement rectangle.</summary>
    public Rect PlacementRectangle { get => (Rect)GetValue(PlacementRectangleProperty)!; set => SetValue(PlacementRectangleProperty, value); }

    /// <summary>Gets or sets the horizontal displacement.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double HorizontalOffset { get => (double)GetValue(HorizontalOffsetProperty)!; set => SetValue(HorizontalOffsetProperty, value); }

    /// <summary>Gets or sets the vertical displacement.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double VerticalOffset { get => (double)GetValue(VerticalOffsetProperty)!; set => SetValue(VerticalOffsetProperty, value); }

    /// <summary>Gets or sets the custom target-relative placement provider.</summary>
    public Primitives.CustomPopupPlacementCallback? CustomPopupPlacementCallback
    {
        get => (Primitives.CustomPopupPlacementCallback?)GetValue(CustomPopupPlacementCallbackProperty);
        set => SetValue(CustomPopupPlacementCallbackProperty, value);
    }

    /// <summary>Gets whether the retained presentation tree belongs to this tooltip's composed popup.</summary>
    internal bool HasOwnPopupParent => ReferenceEquals(Parent, _popup) && ReferenceEquals(_popup.Child, this);

    /// <summary>Creates the automation peer for this tool tip.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.ToolTipAutomationPeer(this);

    /// <summary>Paints portable tooltip chrome behind default explanatory content.</summary>
    /// <param name="drawingContext">The presentation drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        if (Template is not null)
        {
            base.OnRender(drawingContext);
            return;
        }

        drawingContext.DrawRectangle(Background, DefaultOutline, new(0, 0, RenderSize.Width, RenderSize.Height));
    }

    /// <summary>Synchronizes placement, context and lifetime with the transient presenter.</summary>
    /// <param name="e">The dependency property change.</param>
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
                SetCurrentValue(e.Property, e.Property == IsOpenProperty ? _popup.IsOpen : e.OldValue);
            }
            finally
            {
                _synchronizing = false;
            }

            throw;
        }
    }

    /// <summary>Checks whether a tooltip property has a corresponding transient presentation property.</summary>
    /// <param name="property">The changed property.</param>
    /// <returns>Whether the value should be forwarded to the transient presenter.</returns>
    private static bool IsPopupProperty(DependencyProperty property) => property == StaysOpenProperty || property == PlacementProperty
        || property == PlacementTargetProperty || property == PlacementRectangleProperty || property == HorizontalOffsetProperty
        || property == VerticalOffsetProperty || property == CustomPopupPlacementCallbackProperty;

    /// <summary>Applies the requested tooltip property to its transient presenter.</summary>
    /// <param name="args">The changed tooltip property.</param>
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
        else if (args.Property == DataContextProperty)
        {
            _popup.DataContext = DataContext;
        }
        else if (IsPopupProperty(args.Property))
        {
            _popup.SetCurrentValue(args.Property, args.NewValue);
        }
    }

    /// <summary>Copies presentation settings before the tooltip is attached to its independent surface.</summary>
    private void PreparePopup()
    {
        _popup.Placement = Placement;
        _popup.PlacementTarget = PlacementTarget;
        _popup.PlacementRectangle = PlacementRectangle;
        _popup.HorizontalOffset = HorizontalOffset;
        _popup.VerticalOffset = VerticalOffset;
        _popup.CustomPopupPlacementCallback = CustomPopupPlacementCallback;
        _popup.StaysOpen = StaysOpen;
        _popup.DataContext = DataContext;
        _popup.Child = this;
    }

    /// <summary>Synchronizes native dismissal before publishing the routed close event.</summary>
    /// <param name="sender">The transient presenter.</param>
    /// <param name="args">The close notification.</param>
    private void HandlePopupClosed(object? sender, EventArgs args)
    {
        _synchronizing = true;
        try
        {
            SetCurrentValue(IsOpenProperty, false);
        }
        finally
        {
            _synchronizing = false;
        }

        OnClosed(new(ClosedEvent));
    }
}

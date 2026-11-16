// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Displays a header that expands or collapses its content.</summary>
public partial class Expander : HeaderedContentControl
{
    /// <summary>Identifies the expanded state.</summary>
    public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(
        nameof(IsExpanded),
        typeof(bool),
        typeof(Expander),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>Identifies the expansion direction.</summary>
    public static readonly DependencyProperty ExpandDirectionProperty = DependencyProperty.Register(
        nameof(ExpandDirection),
        typeof(ExpandDirection),
        typeof(Expander),
        new(ExpandDirection.Down),
        static value => value is ExpandDirection.Down or ExpandDirection.Up or ExpandDirection.Left or ExpandDirection.Right);

    /// <summary>Identifies the expanded routed event.</summary>
    public static readonly RoutedEvent ExpandedEvent = EventManager.RegisterRoutedEvent(
        nameof(Expanded),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(Expander));

    /// <summary>Identifies the collapsed routed event.</summary>
    public static readonly RoutedEvent CollapsedEvent = EventManager.RegisterRoutedEvent(
        nameof(Collapsed),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(Expander));

    /// <summary>The space reserved for the expansion indicator.</summary>
    private const double IndicatorSpace = 20;

    /// <summary>Stores the complete interactive header rectangle.</summary>
    private Rect _headerBounds;

    /// <summary>Stores whether a header press began the current pointer gesture.</summary>
    private bool _headerPressed;

    /// <summary>Initializes the default expander text brush.</summary>
    static Expander()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(Expander), new FrameworkPropertyMetadata(typeof(Expander)));
        DefaultControlStyle.Register(typeof(Expander), Brushes.Black, horizontalContentAlignment: HorizontalAlignment.Stretch, verticalContentAlignment: VerticalAlignment.Stretch);
    }

    /// <summary>Initializes a new instance of the <see cref="Expander"/> class.</summary>
    public Expander()
    {
        ContentPresentation.Visibility = Visibility.Collapsed;
    }

    /// <summary>Gets or sets whether the content is expanded.</summary>
    public bool IsExpanded { get => (bool)GetValue(IsExpandedProperty)!; set => SetValue(IsExpandedProperty, value); }

    /// <summary>Gets or sets the direction in which content opens.</summary>
    public ExpandDirection ExpandDirection { get => (ExpandDirection)GetValue(ExpandDirectionProperty)!; set => SetValue(ExpandDirectionProperty, value); }

    /// <summary>Raises the expanded routed event.</summary>
    protected virtual void OnExpanded() => RaiseEvent(new(ExpandedEvent) { Source = this });

    /// <summary>Raises the collapsed routed event.</summary>
    protected virtual void OnCollapsed() => RaiseEvent(new(CollapsedEvent) { Source = this });

    /// <summary>Creates the automation peer for this expander.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.ExpanderAutomationPeer(this);

    /// <summary>Measures header and content in the expansion direction.</summary>
    /// <param name="constraint">The available space.</param>
    /// <returns>The required size.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        if (Template is not null)
        {
            return base.MeasureOverride(constraint);
        }

        RefreshPresentation();
        HeaderPresentation.Measure(new(Math.Max(0, constraint.Width - IndicatorSpace), constraint.Height));
        var header = HeaderSize();
        var horizontal = ExpandDirection is ExpandDirection.Left or ExpandDirection.Right;
        ContentPresentation.Measure(new(Math.Max(0, constraint.Width - (horizontal ? header.Width : 0)), Math.Max(0, constraint.Height - (horizontal ? 0 : header.Height))));
        var content = ContentPresentation.DesiredSize;
        return horizontal ? new(header.Width + content.Width, Math.Max(header.Height, content.Height)) : new(Math.Max(header.Width, content.Width), header.Height + content.Height);
    }

    /// <summary>Places expanded content on the requested side of the header.</summary>
    /// <param name="arrangeBounds">The assigned space.</param>
    /// <returns>The size the element was given.</returns>
    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        if (Template is not null)
        {
            return base.ArrangeOverride(arrangeBounds);
        }

        var header = HeaderSize();
        var width = Math.Min(arrangeBounds.Width, header.Width);
        var height = Math.Min(arrangeBounds.Height, header.Height);
        var horizontal = ExpandDirection is ExpandDirection.Left or ExpandDirection.Right;
        var contentWidth = Math.Max(0, arrangeBounds.Width - (horizontal ? width : 0));
        var contentHeight = Math.Max(0, arrangeBounds.Height - (horizontal ? 0 : height));
        _headerBounds = ExpandDirection switch
        {
            ExpandDirection.Up => new(0, contentHeight, arrangeBounds.Width, height),
            ExpandDirection.Left => new(contentWidth, 0, width, arrangeBounds.Height),
            ExpandDirection.Right => new(0, 0, width, arrangeBounds.Height),
            _ => new(0, 0, arrangeBounds.Width, height),
        };
        HeaderPresentation.Arrange(new(_headerBounds.X + IndicatorSpace, _headerBounds.Y, Math.Max(0, _headerBounds.Width - IndicatorSpace), _headerBounds.Height));
        var contentX = ExpandDirection == ExpandDirection.Right ? width : 0;
        var contentY = ExpandDirection == ExpandDirection.Down ? height : 0;
        ContentPresentation.Arrange(new(contentX, contentY, contentWidth, contentHeight));

        return arrangeBounds;
    }

    /// <summary>Draws the header's expansion indicator.</summary>
    /// <param name="drawingContext">The retained drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (Template is not null)
        {
            return;
        }

        const double Inset = 4;
        const double IndicatorSize = 12;
        const double MarkInset = 7;
        const double MarkSize = 6;
        const double MarkThickness = 2;
        drawingContext.DrawRectangle(Background, new(Foreground, 1), new(_headerBounds.X + Inset, _headerBounds.Y + Inset, IndicatorSize, IndicatorSize));
        drawingContext.DrawRectangle(Foreground, null, new(_headerBounds.X + MarkInset, _headerBounds.Y + MarkInset + MarkThickness, MarkSize, MarkThickness));
        if (IsExpanded)
        {
            return;
        }

        drawingContext.DrawRectangle(Foreground, null, new(_headerBounds.X + MarkInset + MarkThickness, _headerBounds.Y + MarkInset, MarkThickness, MarkSize));
    }

    /// <summary>Changes the presentation host visibility while preserving content ancestry.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property != IsExpandedProperty)
        {
            return;
        }

        ContentPresentation.Visibility = IsExpanded ? Visibility.Visible : Visibility.Collapsed;
        if (IsExpanded)
        {
            OnExpanded();
        }
        else
        {
            OnCollapsed();
        }
    }

    /// <summary>Toggles expansion using the header keyboard activation keys.</summary>
    /// <param name="e">The keyboard event.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || !IsEnabled || !IsKeyboardFocused || e.IsRepeat || e.Key is not (Input.Key.Space or Input.Key.Return))
        {
            return;
        }

        SetCurrentValue(IsExpandedProperty, !IsExpanded);
        e.Handled = true;
    }

    /// <summary>Begins a header activation gesture.</summary>
    /// <param name="position">The local pointer position.</param>
    protected override void OnPointerPressed(Point position)
    {
        base.OnPointerPressed(position);
        _headerPressed = ContainsHeader(position);
    }

    /// <summary>Completes a header activation gesture.</summary>
    /// <param name="position">The local pointer position.</param>
    protected override void OnPointerReleased(Point position)
    {
        base.OnPointerReleased(position);
        var activate = _headerPressed && ContainsHeader(position) && IsEnabled;
        _headerPressed = false;
        if (!activate)
        {
            return;
        }

        SetCurrentValue(IsExpandedProperty, !IsExpanded);
    }

    /// <summary>Computes header dimensions including the expansion indicator.</summary>
    /// <returns>The header's required size.</returns>
    private Size HeaderSize() => new(HeaderPresentation.DesiredSize.Width + IndicatorSpace, Math.Max(IndicatorSpace, HeaderPresentation.DesiredSize.Height));

    /// <summary>Checks whether a local point lies inside the interactive header.</summary>
    /// <param name="position">The element-local point.</param>
    /// <returns>Whether the header contains the point.</returns>
    private bool ContainsHeader(Point position) => position.X >= _headerBounds.X && position.Y >= _headerBounds.Y &&
        position.X < _headerBounds.X + _headerBounds.Width && position.Y < _headerBounds.Y + _headerBounds.Height;
}

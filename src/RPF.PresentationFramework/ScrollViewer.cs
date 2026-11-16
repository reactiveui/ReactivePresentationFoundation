// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ScrollViewer.cs.
using System.Windows.Automation;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Shapes;

namespace System.Windows.Controls;

/// <summary>
/// Shows content in a scrollable area. The scroll content presenter of the template scrolls the content, or hands the scrolling to content
/// that scrolls itself; the viewer shows the scroll bars its visibility settings and the extent of the content ask for, and answers the
/// scroll commands of the scroll bars, the keyboard and the mouse wheel.
/// </summary>
[TemplatePart(Name = HorizontalScrollBarTemplateName, Type = typeof(ScrollBar))]
[TemplatePart(Name = VerticalScrollBarTemplateName, Type = typeof(ScrollBar))]
[TemplatePart(Name = ScrollContentPresenterTemplateName, Type = typeof(ScrollContentPresenter))]
public partial class ScrollViewer : ContentControl
{
    /// <summary>Identifies the attached horizontal scroll bar visibility.</summary>
    public static readonly DependencyProperty HorizontalScrollBarVisibilityProperty = DependencyProperty.RegisterAttached(
        nameof(HorizontalScrollBarVisibility),
        typeof(ScrollBarVisibility),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(ScrollBarVisibility.Disabled, FrameworkPropertyMetadataOptions.AffectsMeasure),
        IsValidScrollBarVisibility);

    /// <summary>Identifies the attached vertical scroll bar visibility.</summary>
    public static readonly DependencyProperty VerticalScrollBarVisibilityProperty = DependencyProperty.RegisterAttached(
        nameof(VerticalScrollBarVisibility),
        typeof(ScrollBarVisibility),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(ScrollBarVisibility.Visible, FrameworkPropertyMetadataOptions.AffectsMeasure),
        IsValidScrollBarVisibility);

    /// <summary>Identifies the attached preference for content that scrolls itself.</summary>
    public static readonly DependencyProperty CanContentScrollProperty = DependencyProperty.RegisterAttached(
        nameof(CanContentScroll),
        typeof(bool),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the read-only ComputedHorizontalScrollBarVisibility property.</summary>
    public static readonly DependencyProperty ComputedHorizontalScrollBarVisibilityProperty;

    /// <summary>Identifies the read-only ComputedVerticalScrollBarVisibility property.</summary>
    public static readonly DependencyProperty ComputedVerticalScrollBarVisibilityProperty;

    /// <summary>Identifies the read-only VerticalOffset property.</summary>
    public static readonly DependencyProperty VerticalOffsetProperty;

    /// <summary>Identifies the read-only HorizontalOffset property.</summary>
    public static readonly DependencyProperty HorizontalOffsetProperty;

    /// <summary>Identifies the read-only ExtentWidth property.</summary>
    public static readonly DependencyProperty ExtentWidthProperty;

    /// <summary>Identifies the read-only ExtentHeight property.</summary>
    public static readonly DependencyProperty ExtentHeightProperty;

    /// <summary>Identifies the read-only ScrollableWidth property.</summary>
    public static readonly DependencyProperty ScrollableWidthProperty;

    /// <summary>Identifies the read-only ScrollableHeight property.</summary>
    public static readonly DependencyProperty ScrollableHeightProperty;

    /// <summary>Identifies the read-only ViewportWidth property.</summary>
    public static readonly DependencyProperty ViewportWidthProperty;

    /// <summary>Identifies the read-only ViewportHeight property.</summary>
    public static readonly DependencyProperty ViewportHeightProperty;

    /// <summary>The distance one line command scrolls a scroll content presenter.</summary>
    internal const double ScrollLineDelta = 16.0;

    /// <summary>The distance one mouse wheel step scrolls a scroll content presenter.</summary>
    internal const double MouseWheelDelta = 48.0;

    /// <summary>The name of the scroll content presenter part of the template.</summary>
    internal const string ScrollContentPresenterTemplateName = "PART_ScrollContentPresenter";

    /// <summary>The name of the horizontal scroll bar part of the template.</summary>
    private const string HorizontalScrollBarTemplateName = "PART_HorizontalScrollBar";

    /// <summary>The name of the vertical scroll bar part of the template.</summary>
    private const string VerticalScrollBarTemplateName = "PART_VerticalScrollBar";

    /// <summary>Authorizes updates to ComputedHorizontalScrollBarVisibility.</summary>
    private static readonly DependencyPropertyKey ComputedHorizontalScrollBarVisibilityPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ComputedHorizontalScrollBarVisibility),
        typeof(Visibility),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(Visibility.Visible));

    /// <summary>Authorizes updates to ComputedVerticalScrollBarVisibility.</summary>
    private static readonly DependencyPropertyKey ComputedVerticalScrollBarVisibilityPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ComputedVerticalScrollBarVisibility),
        typeof(Visibility),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(Visibility.Visible));

    /// <summary>Authorizes updates to VerticalOffset.</summary>
    private static readonly DependencyPropertyKey VerticalOffsetPropertyKey = RegisterReadOnlyDouble(nameof(VerticalOffset));

    /// <summary>Authorizes updates to HorizontalOffset.</summary>
    private static readonly DependencyPropertyKey HorizontalOffsetPropertyKey = RegisterReadOnlyDouble(nameof(HorizontalOffset));

    /// <summary>Authorizes updates to ExtentWidth.</summary>
    private static readonly DependencyPropertyKey ExtentWidthPropertyKey = RegisterReadOnlyDouble(nameof(ExtentWidth));

    /// <summary>Authorizes updates to ExtentHeight.</summary>
    private static readonly DependencyPropertyKey ExtentHeightPropertyKey = RegisterReadOnlyDouble(nameof(ExtentHeight));

    /// <summary>Authorizes updates to ScrollableWidth.</summary>
    private static readonly DependencyPropertyKey ScrollableWidthPropertyKey = RegisterReadOnlyDouble(nameof(ScrollableWidth));

    /// <summary>Authorizes updates to ScrollableHeight.</summary>
    private static readonly DependencyPropertyKey ScrollableHeightPropertyKey = RegisterReadOnlyDouble(nameof(ScrollableHeight));

    /// <summary>Authorizes updates to ViewportWidth.</summary>
    private static readonly DependencyPropertyKey ViewportWidthPropertyKey = RegisterReadOnlyDouble(nameof(ViewportWidth));

    /// <summary>Authorizes updates to ViewportHeight.</summary>
    private static readonly DependencyPropertyKey ViewportHeightPropertyKey = RegisterReadOnlyDouble(nameof(ViewportHeight));

    /// <summary>The computed visibility of the horizontal scroll bar.</summary>
    private Visibility _scrollVisibilityX;

    /// <summary>The computed visibility of the vertical scroll bar.</summary>
    private Visibility _scrollVisibilityY;

    /// <summary>The horizontal offset the scrolling component reported last.</summary>
    private double _horizontalOffset;

    /// <summary>The vertical offset the scrolling component reported last.</summary>
    private double _verticalOffset;

    /// <summary>The extent width the scrolling component reported last.</summary>
    private double _extentWidth;

    /// <summary>The extent height the scrolling component reported last.</summary>
    private double _extentHeight;

    /// <summary>The viewport width the scrolling component reported last.</summary>
    private double _viewportWidth;

    /// <summary>The viewport height the scrolling component reported last.</summary>
    private double _viewportHeight;

    /// <summary>The scrolling component: the scroll content presenter of the template, or content that scrolls itself.</summary>
    private IScrollInfo? _scrollInfo;

    /// <summary>Initializes static members of the <see cref="ScrollViewer"/> class: the read-only properties, the default template and the class handlers.</summary>
    static ScrollViewer()
    {
        ComputedHorizontalScrollBarVisibilityProperty = ComputedHorizontalScrollBarVisibilityPropertyKey.DependencyProperty;
        ComputedVerticalScrollBarVisibilityProperty = ComputedVerticalScrollBarVisibilityPropertyKey.DependencyProperty;
        VerticalOffsetProperty = VerticalOffsetPropertyKey.DependencyProperty;
        HorizontalOffsetProperty = HorizontalOffsetPropertyKey.DependencyProperty;
        ExtentWidthProperty = ExtentWidthPropertyKey.DependencyProperty;
        ExtentHeightProperty = ExtentHeightPropertyKey.DependencyProperty;
        ScrollableWidthProperty = ScrollableWidthPropertyKey.DependencyProperty;
        ScrollableHeightProperty = ScrollableHeightPropertyKey.DependencyProperty;
        ViewportWidthProperty = ViewportWidthPropertyKey.DependencyProperty;
        ViewportHeightProperty = ViewportHeightPropertyKey.DependencyProperty;
        ContentVerticalOffsetProperty = ContentVerticalOffsetPropertyKey.DependencyProperty;
        ContentHorizontalOffsetProperty = ContentHorizontalOffsetPropertyKey.DependencyProperty;
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ScrollViewer), new FrameworkPropertyMetadata(typeof(ScrollViewer)));
        InitializeCommands();
        TemplateProperty.OverrideMetadata(typeof(ScrollViewer), new FrameworkPropertyMetadata(CreateDefaultControlTemplate()));
        IsTabStopProperty.OverrideMetadata(typeof(ScrollViewer), new FrameworkPropertyMetadata(false));
        Input.KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(typeof(ScrollViewer), new FrameworkPropertyMetadata(Input.KeyboardNavigationMode.Local));
        EventManager.RegisterClassHandler(typeof(ScrollViewer), RequestBringIntoViewEvent, new RequestBringIntoViewEventHandler(OnRequestBringIntoView));
    }

    /// <summary>Gets or sets a value indicating whether content that implements <see cref="IScrollInfo"/> scrolls itself.</summary>
    public bool CanContentScroll { get => (bool)GetValue(CanContentScrollProperty)!; set => SetValue(CanContentScrollProperty, value); }

    /// <summary>Gets or sets the visibility of the horizontal scroll bar.</summary>
    public ScrollBarVisibility HorizontalScrollBarVisibility
    {
        get => (ScrollBarVisibility)GetValue(HorizontalScrollBarVisibilityProperty)!;
        set => SetValue(HorizontalScrollBarVisibilityProperty, value);
    }

    /// <summary>Gets or sets the visibility of the vertical scroll bar.</summary>
    public ScrollBarVisibility VerticalScrollBarVisibility
    {
        get => (ScrollBarVisibility)GetValue(VerticalScrollBarVisibilityProperty)!;
        set => SetValue(VerticalScrollBarVisibilityProperty, value);
    }

    /// <summary>Gets the visibility of the horizontal scroll bar the last measure computed.</summary>
    public Visibility ComputedHorizontalScrollBarVisibility => _scrollVisibilityX;

    /// <summary>Gets the visibility of the vertical scroll bar the last measure computed.</summary>
    public Visibility ComputedVerticalScrollBarVisibility => _scrollVisibilityY;

    /// <summary>Gets the horizontal offset of the content, as the scrolling component reported it after the last layout.</summary>
    public double HorizontalOffset
    {
        get => _horizontalOffset;
        private set => SetValue(HorizontalOffsetPropertyKey, value);
    }

    /// <summary>Gets the vertical offset of the content, as the scrolling component reported it after the last layout.</summary>
    public double VerticalOffset
    {
        get => _verticalOffset;
        private set => SetValue(VerticalOffsetPropertyKey, value);
    }

    /// <summary>Gets the width of the content.</summary>
    public double ExtentWidth => _extentWidth;

    /// <summary>Gets the height of the content.</summary>
    public double ExtentHeight => _extentHeight;

    /// <summary>Gets how far the content can scroll horizontally.</summary>
    public double ScrollableWidth => Math.Max(0, ExtentWidth - ViewportWidth);

    /// <summary>Gets how far the content can scroll vertically.</summary>
    public double ScrollableHeight => Math.Max(0, ExtentHeight - ViewportHeight);

    /// <summary>Gets the width of the viewport.</summary>
    public double ViewportWidth => _viewportWidth;

    /// <summary>Gets the height of the viewport.</summary>
    public double ViewportHeight => _viewportHeight;

    /// <summary>Gets a value indicating whether the viewer handles the scrolling keys, which it does.</summary>
    protected internal override bool HandlesScrolling => true;

    /// <summary>Gets or sets the scrolling component, which the scroll content presenter of the template sets.</summary>
    protected internal IScrollInfo? ScrollInfo
    {
        get => _scrollInfo;
        set
        {
            _scrollInfo = value;
            if (_scrollInfo is null)
            {
                return;
            }

            _scrollInfo.CanHorizontallyScroll = HorizontalScrollBarVisibility != ScrollBarVisibility.Disabled;
            _scrollInfo.CanVerticallyScroll = VerticalScrollBarVisibility != ScrollBarVisibility.Disabled;
            EnsureQueueProcessing();
        }
    }

    /// <summary>Gets the attached horizontal scroll bar visibility.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The visibility.</returns>
    public static ScrollBarVisibility GetHorizontalScrollBarVisibility(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (ScrollBarVisibility)element.GetValue(HorizontalScrollBarVisibilityProperty)!;
    }

    /// <summary>Sets the attached horizontal scroll bar visibility.</summary>
    /// <param name="element">The element.</param>
    /// <param name="horizontalScrollBarVisibility">The visibility.</param>
    public static void SetHorizontalScrollBarVisibility(DependencyObject element, ScrollBarVisibility horizontalScrollBarVisibility)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(HorizontalScrollBarVisibilityProperty, horizontalScrollBarVisibility);
    }

    /// <summary>Gets the attached vertical scroll bar visibility.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The visibility.</returns>
    public static ScrollBarVisibility GetVerticalScrollBarVisibility(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (ScrollBarVisibility)element.GetValue(VerticalScrollBarVisibilityProperty)!;
    }

    /// <summary>Sets the attached vertical scroll bar visibility.</summary>
    /// <param name="element">The element.</param>
    /// <param name="verticalScrollBarVisibility">The visibility.</param>
    public static void SetVerticalScrollBarVisibility(DependencyObject element, ScrollBarVisibility verticalScrollBarVisibility)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(VerticalScrollBarVisibilityProperty, verticalScrollBarVisibility);
    }

    /// <summary>Gets the attached preference for content that scrolls itself.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The preference.</returns>
    public static bool GetCanContentScroll(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(CanContentScrollProperty)!;
    }

    /// <summary>Sets the attached preference for content that scrolls itself.</summary>
    /// <param name="element">The element.</param>
    /// <param name="canContentScroll">The preference.</param>
    public static void SetCanContentScroll(DependencyObject element, bool canContentScroll)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(CanContentScrollProperty, canContentScroll);
    }

    /// <summary>Marks the scroll bars of the template as parts of the viewer, which send it their scroll commands, and applies the panning mode.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (GetTemplateChild(HorizontalScrollBarTemplateName) is ScrollBar horizontal)
        {
            horizontal.IsStandalone = false;
        }

        if (GetTemplateChild(VerticalScrollBarTemplateName) is ScrollBar vertical)
        {
            vertical.IsStandalone = false;
        }

        OnPanningModeChanged();
    }

    /// <summary>Creates the automation peer for this scroll viewer.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.ScrollViewerAutomationPeer(this);

    /// <summary>Hit tests the whole area of the viewer, also where nothing is drawn.</summary>
    /// <param name="hitTestParameters">The hit test parameters.</param>
    /// <returns>The hit test result, or null outside of the viewer.</returns>
    protected override HitTestResult? HitTestCore(PointHitTestParameters hitTestParameters)
    {
        ArgumentNullException.ThrowIfNull(hitTestParameters);
        return new Rect(0, 0, ActualWidth, ActualHeight).Contains(hitTestParameters.HitPoint)
            ? new PointHitTestResult(this, hitTestParameters.HitPoint)
            : null;
    }

    /// <summary>Registers a read-only double property of the viewer with a zero default.</summary>
    /// <param name="name">The name of the property.</param>
    /// <returns>The key of the property.</returns>
    private static DependencyPropertyKey RegisterReadOnlyDouble(string name) =>
        DependencyProperty.RegisterReadOnly(name, typeof(double), typeof(ScrollViewer), new FrameworkPropertyMetadata(0D));

    /// <summary>Tells whether a value is a scroll bar visibility.</summary>
    /// <param name="o">The value.</param>
    /// <returns>Whether the value is disabled, auto, hidden or visible.</returns>
    private static bool IsValidScrollBarVisibility(object? o) =>
        o is ScrollBarVisibility.Disabled or ScrollBarVisibility.Auto or ScrollBarVisibility.Hidden or ScrollBarVisibility.Visible;

    /// <summary>
    /// Creates the template a scroll viewer has without a style: a grid with the scroll content presenter, the vertical scroll bar to its
    /// right, the horizontal scroll bar below it and a corner rectangle between the scroll bars.
    /// </summary>
    /// <returns>The sealed template.</returns>
    private static ControlTemplate CreateDefaultControlTemplate()
    {
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Grid));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ColumnDefinition));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(RowDefinition));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ScrollBar));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ScrollContentPresenter));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Rectangle));
        var grid = new FrameworkElementFactory(typeof(Grid), nameof(Grid));
        var gridColumn1 = new FrameworkElementFactory(typeof(ColumnDefinition), "ColumnDefinitionOne");
        var gridColumn2 = new FrameworkElementFactory(typeof(ColumnDefinition), "ColumnDefinitionTwo");
        var gridRow1 = new FrameworkElementFactory(typeof(RowDefinition), "RowDefinitionOne");
        var gridRow2 = new FrameworkElementFactory(typeof(RowDefinition), "RowDefinitionTwo");
        var corner = new FrameworkElementFactory(typeof(Rectangle), "Corner");
        grid.SetValue(Panel.BackgroundProperty, new TemplateBindingExtension(BackgroundProperty));
        grid.AppendChild(gridColumn1);
        grid.AppendChild(gridColumn2);
        grid.AppendChild(gridRow1);
        grid.AppendChild(gridRow2);
        grid.AppendChild(corner);
        grid.AppendChild(CreateDefaultContentPresenter());
        grid.AppendChild(CreateDefaultScrollBar(Orientation.Vertical));
        grid.AppendChild(CreateDefaultScrollBar(Orientation.Horizontal));
        gridColumn1.SetValue(ColumnDefinition.WidthProperty, new GridLength(1.0, GridUnitType.Star));
        gridColumn2.SetValue(ColumnDefinition.WidthProperty, new GridLength(1.0, GridUnitType.Auto));
        gridRow1.SetValue(RowDefinition.HeightProperty, new GridLength(1.0, GridUnitType.Star));
        gridRow2.SetValue(RowDefinition.HeightProperty, new GridLength(1.0, GridUnitType.Auto));
        corner.SetValue(Grid.ColumnProperty, 1);
        corner.SetValue(Grid.RowProperty, 1);
        corner.SetResourceReference(Shape.FillProperty, SystemColors.ControlBrushKey);
        var template = new ControlTemplate(typeof(ScrollViewer)) { VisualTree = grid };
        template.Seal();
        return template;
    }

    /// <summary>Creates the scroll content presenter of the default template, which shows the content with the padding as its margin.</summary>
    /// <returns>The factory of the presenter.</returns>
    private static FrameworkElementFactory CreateDefaultContentPresenter()
    {
        var content = new FrameworkElementFactory(typeof(ScrollContentPresenter), ScrollContentPresenterTemplateName);
        content.SetValue(Grid.ColumnProperty, 0);
        content.SetValue(Grid.RowProperty, 0);
        content.SetValue(MarginProperty, new TemplateBindingExtension(PaddingProperty));
        content.SetValue(ContentProperty, new TemplateBindingExtension(ContentProperty));
        content.SetValue(ContentTemplateProperty, new TemplateBindingExtension(ContentTemplateProperty));
        content.SetValue(CanContentScrollProperty, new TemplateBindingExtension(CanContentScrollProperty));
        return content;
    }

    /// <summary>Creates a scroll bar of the default template, whose range, viewport, value and visibility follow the viewer.</summary>
    /// <param name="orientation">The orientation of the scroll bar.</param>
    /// <returns>The factory of the scroll bar.</returns>
    private static FrameworkElementFactory CreateDefaultScrollBar(Orientation orientation)
    {
        var horizontal = orientation == Orientation.Horizontal;
        var scrollBar = new FrameworkElementFactory(typeof(ScrollBar), horizontal ? HorizontalScrollBarTemplateName : VerticalScrollBarTemplateName);
        if (horizontal)
        {
            scrollBar.SetValue(ScrollBar.OrientationProperty, Orientation.Horizontal);
        }

        scrollBar.SetValue(Grid.ColumnProperty, horizontal ? 0 : 1);
        scrollBar.SetValue(Grid.RowProperty, horizontal ? 1 : 0);
        scrollBar.SetValue(RangeBase.MinimumProperty, 0.0);
        scrollBar.SetValue(RangeBase.MaximumProperty, new TemplateBindingExtension(horizontal ? ScrollableWidthProperty : ScrollableHeightProperty));
        scrollBar.SetValue(ScrollBar.ViewportSizeProperty, new TemplateBindingExtension(horizontal ? ViewportWidthProperty : ViewportHeightProperty));
        scrollBar.SetBinding(
            RangeBase.ValueProperty,
            new Binding
            {
                Path = new(horizontal ? HorizontalOffsetProperty : VerticalOffsetProperty),
                Mode = BindingMode.OneWay,
                RelativeSource = RelativeSource.TemplatedParent,
            });
        scrollBar.SetValue(
            VisibilityProperty,
            new TemplateBindingExtension(horizontal ? ComputedHorizontalScrollBarVisibilityProperty : ComputedVerticalScrollBarVisibilityProperty));
        scrollBar.SetValue(CursorProperty, Input.Cursors.Arrow);
        scrollBar.SetValue(AutomationProperties.AutomationIdProperty, horizontal ? "HorizontalScrollBar" : "VerticalScrollBar");
        return scrollBar;
    }
}

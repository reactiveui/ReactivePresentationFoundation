// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Displays content in a physically scrolled, clipped viewport.</summary>
public partial class ScrollViewer : ContentControl
{
    /// <summary>Identifies the horizontal scrolling policy.</summary>
    public static readonly DependencyProperty HorizontalScrollBarVisibilityProperty = DependencyProperty.RegisterAttached(
        nameof(HorizontalScrollBarVisibility),
        typeof(ScrollBarVisibility),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(ScrollBarVisibility.Disabled, FrameworkPropertyMetadataOptions.AffectsMeasure),
        static value => value is ScrollBarVisibility.Disabled or ScrollBarVisibility.Auto or ScrollBarVisibility.Hidden or ScrollBarVisibility.Visible);

    /// <summary>Identifies the vertical scrolling policy.</summary>
    public static readonly DependencyProperty VerticalScrollBarVisibilityProperty = DependencyProperty.RegisterAttached(
        nameof(VerticalScrollBarVisibility),
        typeof(ScrollBarVisibility),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(ScrollBarVisibility.Visible, FrameworkPropertyMetadataOptions.AffectsMeasure),
        static value => value is ScrollBarVisibility.Disabled or ScrollBarVisibility.Auto or ScrollBarVisibility.Hidden or ScrollBarVisibility.Visible);

    /// <summary>Identifies the logical scrolling preference; this viewer currently scrolls physical units.</summary>
    public static readonly DependencyProperty CanContentScrollProperty = DependencyProperty.RegisterAttached(
        nameof(CanContentScroll),
        typeof(bool),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the computed HorizontalOffset.</summary>
    public static readonly DependencyProperty HorizontalOffsetProperty;

    /// <summary>Identifies the computed VerticalOffset.</summary>
    public static readonly DependencyProperty VerticalOffsetProperty;

    /// <summary>Identifies the computed ExtentWidth.</summary>
    public static readonly DependencyProperty ExtentWidthProperty;

    /// <summary>Identifies the computed ExtentHeight.</summary>
    public static readonly DependencyProperty ExtentHeightProperty;

    /// <summary>Identifies the computed ViewportWidth.</summary>
    public static readonly DependencyProperty ViewportWidthProperty;

    /// <summary>Identifies the computed ViewportHeight.</summary>
    public static readonly DependencyProperty ViewportHeightProperty;

    /// <summary>Identifies the computed ScrollableWidth.</summary>
    public static readonly DependencyProperty ScrollableWidthProperty;

    /// <summary>Identifies the computed ScrollableHeight.</summary>
    public static readonly DependencyProperty ScrollableHeightProperty;

    /// <summary>Identifies the computed ComputedHorizontalScrollBarVisibility.</summary>
    public static readonly DependencyProperty ComputedHorizontalScrollBarVisibilityProperty;

    /// <summary>Identifies the computed ComputedVerticalScrollBarVisibility.</summary>
    public static readonly DependencyProperty ComputedVerticalScrollBarVisibilityProperty;

    /// <summary>Authorizes updates to HorizontalOffset.</summary>
    private static readonly DependencyPropertyKey HorizontalOffsetPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(HorizontalOffset),
        typeof(double),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Authorizes updates to VerticalOffset.</summary>
    private static readonly DependencyPropertyKey VerticalOffsetPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(VerticalOffset),
        typeof(double),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Authorizes updates to ExtentWidth.</summary>
    private static readonly DependencyPropertyKey ExtentWidthPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ExtentWidth),
        typeof(double),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Authorizes updates to ExtentHeight.</summary>
    private static readonly DependencyPropertyKey ExtentHeightPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ExtentHeight),
        typeof(double),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Authorizes updates to ViewportWidth.</summary>
    private static readonly DependencyPropertyKey ViewportWidthPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ViewportWidth),
        typeof(double),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Authorizes updates to ViewportHeight.</summary>
    private static readonly DependencyPropertyKey ViewportHeightPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ViewportHeight),
        typeof(double),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Authorizes updates to ScrollableWidth.</summary>
    private static readonly DependencyPropertyKey ScrollableWidthPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ScrollableWidth),
        typeof(double),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Authorizes updates to ScrollableHeight.</summary>
    private static readonly DependencyPropertyKey ScrollableHeightPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ScrollableHeight),
        typeof(double),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Authorizes updates to ComputedHorizontalScrollBarVisibility.</summary>
    private static readonly DependencyPropertyKey ComputedHorizontalScrollBarVisibilityPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ComputedHorizontalScrollBarVisibility),
        typeof(Visibility),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(Visibility.Collapsed, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Authorizes updates to ComputedVerticalScrollBarVisibility.</summary>
    private static readonly DependencyPropertyKey ComputedVerticalScrollBarVisibilityPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ComputedVerticalScrollBarVisibility),
        typeof(Visibility),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(Visibility.Collapsed, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Hosts templated, visual, or textual content.</summary>
    private readonly ContentPresenter _presentation = new();

    /// <summary>Bounds the content subtree for hit testing.</summary>
    private readonly ViewportHost _viewport = new() { ClipToBounds = true };

    /// <summary>Initializes static members of the <see cref="ScrollViewer"/> class.</summary>
    static ScrollViewer()
    {
        HorizontalOffsetProperty = HorizontalOffsetPropertyKey.DependencyProperty;
        VerticalOffsetProperty = VerticalOffsetPropertyKey.DependencyProperty;
        ExtentWidthProperty = ExtentWidthPropertyKey.DependencyProperty;
        ExtentHeightProperty = ExtentHeightPropertyKey.DependencyProperty;
        ViewportWidthProperty = ViewportWidthPropertyKey.DependencyProperty;
        ViewportHeightProperty = ViewportHeightPropertyKey.DependencyProperty;
        ScrollableWidthProperty = ScrollableWidthPropertyKey.DependencyProperty;
        ScrollableHeightProperty = ScrollableHeightPropertyKey.DependencyProperty;
        ComputedHorizontalScrollBarVisibilityProperty = ComputedHorizontalScrollBarVisibilityPropertyKey.DependencyProperty;
        ComputedVerticalScrollBarVisibilityProperty = ComputedVerticalScrollBarVisibilityPropertyKey.DependencyProperty;
        ContentHorizontalOffsetProperty = ContentHorizontalOffsetPropertyKey.DependencyProperty;
        ContentVerticalOffsetProperty = ContentVerticalOffsetPropertyKey.DependencyProperty;

        // As in WPF, a scroll viewer is no tab stop, so moving the focus into it reaches its content, and directional navigation inside it is local.
        IsTabStopProperty.OverrideMetadata(typeof(ScrollViewer), new FrameworkPropertyMetadata(false));
        Input.KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(typeof(ScrollViewer), new FrameworkPropertyMetadata(Input.KeyboardNavigationMode.Local));
        RegisterScrollCommands();
    }

    /// <summary>Initializes a new instance of the <see cref="ScrollViewer"/> class.</summary>
    public ScrollViewer()
    {
        UsesComposedContent = true;
        _viewport.SetContent(_presentation);
        AddChildVisual(_viewport);
        AddHandler(FrameworkElement.RequestBringIntoViewEvent, new RequestBringIntoViewEventHandler(OnRequestBringIntoView));
    }

    /// <summary>Gets or sets the horizontal scrolling policy.</summary>
    public ScrollBarVisibility HorizontalScrollBarVisibility { get => GetHorizontalScrollBarVisibility(this); set => SetHorizontalScrollBarVisibility(this, value); }

    /// <summary>Gets or sets the vertical scrolling policy.</summary>
    public ScrollBarVisibility VerticalScrollBarVisibility { get => GetVerticalScrollBarVisibility(this); set => SetVerticalScrollBarVisibility(this, value); }

    /// <summary>Gets or sets the logical scrolling preference; physical scrolling remains in use.</summary>
    public bool CanContentScroll { get => GetCanContentScroll(this); set => SetCanContentScroll(this, value); }

    /// <summary>Gets the computed HorizontalOffset.</summary>
    public double HorizontalOffset => (double)GetValue(HorizontalOffsetProperty)!;

    /// <summary>Gets the computed VerticalOffset.</summary>
    public double VerticalOffset => (double)GetValue(VerticalOffsetProperty)!;

    /// <summary>Gets the computed ExtentWidth.</summary>
    public double ExtentWidth => (double)GetValue(ExtentWidthProperty)!;

    /// <summary>Gets the computed ExtentHeight.</summary>
    public double ExtentHeight => (double)GetValue(ExtentHeightProperty)!;

    /// <summary>Gets the computed ViewportWidth.</summary>
    public double ViewportWidth => (double)GetValue(ViewportWidthProperty)!;

    /// <summary>Gets the computed ViewportHeight.</summary>
    public double ViewportHeight => (double)GetValue(ViewportHeightProperty)!;

    /// <summary>Gets the computed ScrollableWidth.</summary>
    public double ScrollableWidth => (double)GetValue(ScrollableWidthProperty)!;

    /// <summary>Gets the computed ScrollableHeight.</summary>
    public double ScrollableHeight => (double)GetValue(ScrollableHeightProperty)!;

    /// <summary>Gets the computed ComputedHorizontalScrollBarVisibility.</summary>
    public Visibility ComputedHorizontalScrollBarVisibility => (Visibility)GetValue(ComputedHorizontalScrollBarVisibilityProperty)!;

    /// <summary>Gets the computed ComputedVerticalScrollBarVisibility.</summary>
    public Visibility ComputedVerticalScrollBarVisibility => (Visibility)GetValue(ComputedVerticalScrollBarVisibilityProperty)!;

    /// <summary>Gets the attached horizontal scrolling policy.</summary>
    /// <param name="element">The property owner.</param>
    /// <returns>The scrolling policy.</returns>
    public static ScrollBarVisibility GetHorizontalScrollBarVisibility(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (ScrollBarVisibility)element.GetValue(HorizontalScrollBarVisibilityProperty)!;
    }

    /// <summary>Sets the attached horizontal scrolling policy.</summary>
    /// <param name="element">The property owner.</param>
    /// <param name="value">The scrolling policy.</param>
    public static void SetHorizontalScrollBarVisibility(DependencyObject element, ScrollBarVisibility value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(HorizontalScrollBarVisibilityProperty, value);
    }

    /// <summary>Gets the attached vertical scrolling policy.</summary>
    /// <param name="element">The property owner.</param>
    /// <returns>The scrolling policy.</returns>
    public static ScrollBarVisibility GetVerticalScrollBarVisibility(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (ScrollBarVisibility)element.GetValue(VerticalScrollBarVisibilityProperty)!;
    }

    /// <summary>Sets the attached vertical scrolling policy.</summary>
    /// <param name="element">The property owner.</param>
    /// <param name="value">The scrolling policy.</param>
    public static void SetVerticalScrollBarVisibility(DependencyObject element, ScrollBarVisibility value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(VerticalScrollBarVisibilityProperty, value);
    }

    /// <summary>Gets the attached logical scrolling preference.</summary>
    /// <param name="element">The property owner.</param>
    /// <returns>The logical scrolling preference.</returns>
    public static bool GetCanContentScroll(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(CanContentScrollProperty)!;
    }

    /// <summary>Sets the attached logical scrolling preference.</summary>
    /// <param name="element">The property owner.</param>
    /// <param name="value">The preference.</param>
    public static void SetCanContentScroll(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(CanContentScrollProperty, value);
    }

    /// <summary>Creates the automation peer for this scroll viewer.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.ScrollViewerAutomationPeer(this);

    /// <summary>Updates the composed content presenter.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == ContentProperty || e.Property == ContentTemplateProperty)
        {
            // With a control template, the presenter in the template shows the content, not the built-in one.
            if (Template is null)
            {
                _presentation.ContentTemplate = ContentTemplate;
                _presentation.Content = Content;
            }
        }
        else if (e.Property == TemplateProperty)
        {
            if (Template is null)
            {
                AddChildVisual(_viewport);
                _presentation.ContentTemplate = ContentTemplate;
                _presentation.Content = Content;
            }
            else
            {
                RemoveChildVisual(_viewport);
                _presentation.Content = null;
            }
        }
    }
}

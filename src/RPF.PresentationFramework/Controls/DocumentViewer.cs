// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using MS.Internal.Documents;

namespace System.Windows.Controls;

/// <summary>Displays paginated documents with zoom, scrolling and page navigation.</summary>
/// <remarks>
/// The style of the theme gives the viewer a scroll viewer named PART_ContentHost, which shows a grid of the pages scaled by <see cref="Zoom"/> and scrolled by the offsets.
/// Thumbnail layout and printing are not available on this platform.
/// For a fixed document and for a flow document, the viewer selects text with the mouse and the keyboard, copies it, and finds it with the find tool bar.
/// </remarks>
public partial class DocumentViewer : DocumentViewerBase
{
    /// <summary>Identifies the <see cref="Zoom"/> property.</summary>
    public static readonly DependencyProperty ZoomProperty = DependencyProperty.Register(
        nameof(Zoom),
        typeof(double),
        typeof(DocumentViewer),
        new FrameworkPropertyMetadata(DefaultZoom, static (d, _) => ((DocumentViewer)d).OnZoomChanged(), static (_, v) => CoerceZoom((double)v!)),
        IsFinite);

    /// <summary>Identifies the <see cref="HorizontalOffset"/> property.</summary>
    public static readonly DependencyProperty HorizontalOffsetProperty = DependencyProperty.Register(
        nameof(HorizontalOffset),
        typeof(double),
        typeof(DocumentViewer),
        new FrameworkPropertyMetadata(0.0, static (d, _) => ((DocumentViewer)d).OnOffsetChanged(), static (d, v) => ((DocumentViewer)d).CoerceOffset((double)v!, true)),
        IsNonNegative);

    /// <summary>Identifies the <see cref="VerticalOffset"/> property.</summary>
    public static readonly DependencyProperty VerticalOffsetProperty = DependencyProperty.Register(
        nameof(VerticalOffset),
        typeof(double),
        typeof(DocumentViewer),
        new FrameworkPropertyMetadata(0.0, static (d, _) => ((DocumentViewer)d).OnOffsetChanged(), static (d, v) => ((DocumentViewer)d).CoerceOffset((double)v!, false)),
        IsNonNegative);

    /// <summary>Identifies the <see cref="MaxPagesAcross"/> property.</summary>
    public static readonly DependencyProperty MaxPagesAcrossProperty = DependencyProperty.Register(
        nameof(MaxPagesAcross),
        typeof(int),
        typeof(DocumentViewer),
        new FrameworkPropertyMetadata(1, static (d, _) => ((DocumentViewer)d).InvalidatePageLayout()),
        static v => v is int count && count > 0 && count <= MaximumPagesAcross);

    /// <summary>Identifies the <see cref="HorizontalPageSpacing"/> property.</summary>
    public static readonly DependencyProperty HorizontalPageSpacingProperty = DependencyProperty.Register(
        nameof(HorizontalPageSpacing),
        typeof(double),
        typeof(DocumentViewer),
        new FrameworkPropertyMetadata(DefaultSpacing, static (d, _) => ((DocumentViewer)d).InvalidatePageLayout()),
        IsNonNegative);

    /// <summary>Identifies the <see cref="VerticalPageSpacing"/> property.</summary>
    public static readonly DependencyProperty VerticalPageSpacingProperty = DependencyProperty.Register(
        nameof(VerticalPageSpacing),
        typeof(double),
        typeof(DocumentViewer),
        new FrameworkPropertyMetadata(DefaultSpacing, static (d, _) => ((DocumentViewer)d).InvalidatePageLayout()),
        IsNonNegative);

    /// <summary>Identifies the <see cref="ShowPageBorders"/> property.</summary>
    public static readonly DependencyProperty ShowPageBordersProperty = DependencyProperty.Register(
        nameof(ShowPageBorders),
        typeof(bool),
        typeof(DocumentViewer),
        new FrameworkPropertyMetadata(true, static (d, _) => ((DocumentViewer)d).OnShowPageBordersChanged()));

    /// <summary>Identifies the <see cref="ExtentWidth"/> property.</summary>
    public static readonly DependencyProperty ExtentWidthProperty;

    /// <summary>Identifies the <see cref="ExtentHeight"/> property.</summary>
    public static readonly DependencyProperty ExtentHeightProperty;

    /// <summary>Identifies the <see cref="ViewportWidth"/> property.</summary>
    public static readonly DependencyProperty ViewportWidthProperty;

    /// <summary>Identifies the <see cref="ViewportHeight"/> property.</summary>
    public static readonly DependencyProperty ViewportHeightProperty;

    /// <summary>Identifies the <see cref="CanMoveUp"/> property.</summary>
    public static readonly DependencyProperty CanMoveUpProperty;

    /// <summary>Identifies the <see cref="CanMoveDown"/> property.</summary>
    public static readonly DependencyProperty CanMoveDownProperty;

    /// <summary>Identifies the <see cref="CanMoveLeft"/> property.</summary>
    public static readonly DependencyProperty CanMoveLeftProperty;

    /// <summary>Identifies the <see cref="CanMoveRight"/> property.</summary>
    public static readonly DependencyProperty CanMoveRightProperty;

    /// <summary>Identifies the <see cref="CanIncreaseZoom"/> property.</summary>
    public static readonly DependencyProperty CanIncreaseZoomProperty;

    /// <summary>Identifies the <see cref="CanDecreaseZoom"/> property.</summary>
    public static readonly DependencyProperty CanDecreaseZoomProperty;

    /// <summary>Stores the name of the scroll viewer of the template that shows the pages.</summary>
    private const string ContentHostName = "PART_ContentHost";

    /// <summary>Stores the smallest permitted zoom percentage.</summary>
    private const double MinimumZoom = 5.0;

    /// <summary>Stores the largest permitted zoom percentage.</summary>
    private const double MaximumZoom = 5000.0;

    /// <summary>Stores the default zoom percentage.</summary>
    private const double DefaultZoom = 100.0;

    /// <summary>Stores the default spacing between pages.</summary>
    private const double DefaultSpacing = 10.0;

    /// <summary>Stores the largest permitted number of pages across.</summary>
    private const int MaximumPagesAcross = 32;

    /// <summary>Stores the distance of one line step.</summary>
    private const double LineStep = 16.0;

    /// <summary>Stores the number of pages across used by the thumbnail view.</summary>
    private const int ThumbnailColumns = 4;

    /// <summary>Stores the key of <see cref="ExtentWidth"/>.</summary>
    private static readonly DependencyPropertyKey ExtentWidthKey;

    /// <summary>Stores the key of <see cref="ExtentHeight"/>.</summary>
    private static readonly DependencyPropertyKey ExtentHeightKey;

    /// <summary>Stores the key of <see cref="ViewportWidth"/>.</summary>
    private static readonly DependencyPropertyKey ViewportWidthKey;

    /// <summary>Stores the key of <see cref="ViewportHeight"/>.</summary>
    private static readonly DependencyPropertyKey ViewportHeightKey;

    /// <summary>Stores the key of <see cref="CanMoveUp"/>.</summary>
    private static readonly DependencyPropertyKey CanMoveUpKey;

    /// <summary>Stores the key of <see cref="CanMoveDown"/>.</summary>
    private static readonly DependencyPropertyKey CanMoveDownKey;

    /// <summary>Stores the key of <see cref="CanMoveLeft"/>.</summary>
    private static readonly DependencyPropertyKey CanMoveLeftKey;

    /// <summary>Stores the key of <see cref="CanMoveRight"/>.</summary>
    private static readonly DependencyPropertyKey CanMoveRightKey;

    /// <summary>Stores the key of <see cref="CanIncreaseZoom"/>.</summary>
    private static readonly DependencyPropertyKey CanIncreaseZoomKey;

    /// <summary>Stores the key of <see cref="CanDecreaseZoom"/>.</summary>
    private static readonly DependencyPropertyKey CanDecreaseZoomKey;

    /// <summary>Stores the content of the scroll viewer of the template: the pages.</summary>
    private DocumentGrid? _grid;

    /// <summary>Stores the page view collection that was last given to the base class.</summary>
    private ReadOnlyCollection<DocumentPageView>? _publishedViews;

    /// <summary>Initializes static members of the <see cref="DocumentViewer"/> class.</summary>
    static DocumentViewer()
    {
        ExtentWidthKey = RegisterKey(nameof(ExtentWidth), 0.0);
        ExtentWidthProperty = ExtentWidthKey.DependencyProperty;
        ExtentHeightKey = RegisterKey(nameof(ExtentHeight), 0.0);
        ExtentHeightProperty = ExtentHeightKey.DependencyProperty;
        ViewportWidthKey = RegisterKey(nameof(ViewportWidth), 0.0);
        ViewportWidthProperty = ViewportWidthKey.DependencyProperty;
        ViewportHeightKey = RegisterKey(nameof(ViewportHeight), 0.0);
        ViewportHeightProperty = ViewportHeightKey.DependencyProperty;
        CanMoveUpKey = RegisterKey(nameof(CanMoveUp), false);
        CanMoveUpProperty = CanMoveUpKey.DependencyProperty;
        CanMoveDownKey = RegisterKey(nameof(CanMoveDown), false);
        CanMoveDownProperty = CanMoveDownKey.DependencyProperty;
        CanMoveLeftKey = RegisterKey(nameof(CanMoveLeft), false);
        CanMoveLeftProperty = CanMoveLeftKey.DependencyProperty;
        CanMoveRightKey = RegisterKey(nameof(CanMoveRight), false);
        CanMoveRightProperty = CanMoveRightKey.DependencyProperty;
        CanIncreaseZoomKey = RegisterKey(nameof(CanIncreaseZoom), true);
        CanIncreaseZoomProperty = CanIncreaseZoomKey.DependencyProperty;
        CanDecreaseZoomKey = RegisterKey(nameof(CanDecreaseZoom), true);
        CanDecreaseZoomProperty = CanDecreaseZoomKey.DependencyProperty;
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DocumentViewer), new FrameworkPropertyMetadata(typeof(DocumentViewer)));
        RegisterCommands();
    }

    /// <summary>Gets the command that fits the page height to the viewport.</summary>
    public static RoutedUICommand FitToHeightCommand { get; } = new("Fit To Height", nameof(FitToHeight), typeof(DocumentViewer));

    /// <summary>Gets the command that fits several pages across the viewport.</summary>
    public static RoutedUICommand FitToMaxPagesAcrossCommand { get; } = new("Fit To Max Pages Across", nameof(FitToMaxPagesAcross), typeof(DocumentViewer));

    /// <summary>Gets the command that fits the page width to the viewport.</summary>
    public static RoutedUICommand FitToWidthCommand { get; } = new("Fit To Width", nameof(FitToWidth), typeof(DocumentViewer));

    /// <summary>Gets the command that shows page thumbnails.</summary>
    public static RoutedUICommand ViewThumbnailsCommand { get; } = new("View Thumbnails", nameof(ViewThumbnails), typeof(DocumentViewer));

    /// <summary>Gets or sets the zoom percentage.</summary>
    public double Zoom { get => (double)GetValue(ZoomProperty)!; set => SetValue(ZoomProperty, value); }

    /// <summary>Gets or sets the horizontal scroll offset.</summary>
    public double HorizontalOffset { get => (double)GetValue(HorizontalOffsetProperty)!; set => SetValue(HorizontalOffsetProperty, value); }

    /// <summary>Gets or sets the vertical scroll offset.</summary>
    public double VerticalOffset { get => (double)GetValue(VerticalOffsetProperty)!; set => SetValue(VerticalOffsetProperty, value); }

    /// <summary>Gets or sets the maximum number of pages laid out across the viewport.</summary>
    public int MaxPagesAcross { get => (int)GetValue(MaxPagesAcrossProperty)!; set => SetValue(MaxPagesAcrossProperty, value); }

    /// <summary>Gets or sets the horizontal space between pages.</summary>
    public double HorizontalPageSpacing { get => (double)GetValue(HorizontalPageSpacingProperty)!; set => SetValue(HorizontalPageSpacingProperty, value); }

    /// <summary>Gets or sets the vertical space between pages.</summary>
    public double VerticalPageSpacing { get => (double)GetValue(VerticalPageSpacingProperty)!; set => SetValue(VerticalPageSpacingProperty, value); }

    /// <summary>Gets or sets a value indicating whether pages show borders.</summary>
    public bool ShowPageBorders { get => (bool)GetValue(ShowPageBordersProperty)!; set => SetValue(ShowPageBordersProperty, value); }

    /// <summary>Gets the width of the scrollable content.</summary>
    public double ExtentWidth => (double)GetValue(ExtentWidthProperty)!;

    /// <summary>Gets the height of the scrollable content.</summary>
    public double ExtentHeight => (double)GetValue(ExtentHeightProperty)!;

    /// <summary>Gets the width of the visible region.</summary>
    public double ViewportWidth => (double)GetValue(ViewportWidthProperty)!;

    /// <summary>Gets the height of the visible region.</summary>
    public double ViewportHeight => (double)GetValue(ViewportHeightProperty)!;

    /// <summary>Gets a value indicating whether the content can scroll up.</summary>
    public bool CanMoveUp => (bool)GetValue(CanMoveUpProperty)!;

    /// <summary>Gets a value indicating whether the content can scroll down.</summary>
    public bool CanMoveDown => (bool)GetValue(CanMoveDownProperty)!;

    /// <summary>Gets a value indicating whether the content can scroll left.</summary>
    public bool CanMoveLeft => (bool)GetValue(CanMoveLeftProperty)!;

    /// <summary>Gets a value indicating whether the content can scroll right.</summary>
    public bool CanMoveRight => (bool)GetValue(CanMoveRightProperty)!;

    /// <summary>Gets a value indicating whether the zoom can increase.</summary>
    public bool CanIncreaseZoom => (bool)GetValue(CanIncreaseZoomProperty)!;

    /// <summary>Gets a value indicating whether the zoom can decrease.</summary>
    public bool CanDecreaseZoom => (bool)GetValue(CanDecreaseZoomProperty)!;

    /// <summary>Gets the scroll viewer of the template that holds the pages, or null before the template is applied; the automation peer takes its scroll pattern from it.</summary>
    internal ScrollViewer? ScrollViewer { get; private set; }

    /// <summary>Gets the content of the scroll viewer of the template, which holds the pages.</summary>
    private DocumentGrid Grid => _grid ??= new(this);

    /// <summary>Scrolls up by one line.</summary>
    public void MoveUp() => OnMoveUpCommand();

    /// <summary>Scrolls down by one line.</summary>
    public void MoveDown() => OnMoveDownCommand();

    /// <summary>Scrolls left by one line.</summary>
    public void MoveLeft() => OnMoveLeftCommand();

    /// <summary>Scrolls right by one line.</summary>
    public void MoveRight() => OnMoveRightCommand();

    /// <summary>Scrolls up by one viewport.</summary>
    public void ScrollPageUp() => OnScrollPageUpCommand();

    /// <summary>Scrolls down by one viewport.</summary>
    public void ScrollPageDown() => OnScrollPageDownCommand();

    /// <summary>Scrolls left by one viewport.</summary>
    public void ScrollPageLeft() => OnScrollPageLeftCommand();

    /// <summary>Scrolls right by one viewport.</summary>
    public void ScrollPageRight() => OnScrollPageRightCommand();

    /// <summary>Moves to the next larger zoom level.</summary>
    public void IncreaseZoom() => OnIncreaseZoomCommand();

    /// <summary>Moves to the next smaller zoom level.</summary>
    public void DecreaseZoom() => OnDecreaseZoomCommand();

    /// <summary>Zooms so that the page width fills the viewport.</summary>
    public void FitToWidth() => OnFitToWidthCommand();

    /// <summary>Zooms so that the page height fills the viewport.</summary>
    public void FitToHeight() => OnFitToHeightCommand();

    /// <summary>Zooms so that <see cref="MaxPagesAcross"/> pages fill the viewport width.</summary>
    public void FitToMaxPagesAcross() => OnFitToMaxPagesAcrossCommand();

    /// <summary>Zooms so that a number of pages fill the viewport width.</summary>
    /// <param name="pagesAcross">The number of pages.</param>
    public void FitToMaxPagesAcross(int pagesAcross) => OnFitToMaxPagesAcrossCommand(pagesAcross);

    /// <summary>Shows the pages as thumbnails.</summary>
    public void ViewThumbnails() => OnViewThumbnailsCommand();

    /// <summary>Shows the find tool bar, or hides it.</summary>
    public void Find() => OnFindCommand();

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        FindContentHost();
        FindController.SetHost(GetTemplateChild(FindToolBarHostName) as FrameworkElement);
        InvalidateMeasure();
    }

    /// <inheritdoc/>
    protected override AutomationPeer? OnCreateAutomationPeer() => new DocumentViewerAutomationPeer(this);

    /// <inheritdoc/>
    protected override ReadOnlyCollection<DocumentPageView> GetPageViewsCollection(out bool changed)
    {
        var views = Grid.PageViews;
        changed = !ReferenceEquals(_publishedViews, views);
        _publishedViews = views;
        ApplyZoom(views);
        return views;
    }

    /// <inheritdoc/>
    protected override void OnDocumentChanged()
    {
        base.OnDocumentChanged();
        ResetOffsets();
        _selectionAnchor = null;
        EndRubberbandMode();
        FindController.CloseIfUnavailable();
    }

    /// <inheritdoc/>
    protected override void OnBringIntoView(DependencyObject element, Rect rect, int pageNumber)
    {
        base.OnBringIntoView(element, rect, pageNumber);
        VerticalOffset = Math.Max(0, (rect.Top * Zoom / DefaultZoom) - VerticalPageSpacing);
    }
}

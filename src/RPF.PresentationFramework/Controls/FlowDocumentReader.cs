// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Displays a flow document in a page, two-page or scrolling viewing mode.</summary>
/// <remarks>
/// The two-page mode shows one page at a time, and the find toolbar, text selection highlighting options and printing are not available on this platform.
/// </remarks>
public partial class FlowDocumentReader : Control
{
    /// <summary>Identifies the <see cref="Document"/> property.</summary>
    public static readonly DependencyProperty DocumentProperty = DependencyProperty.Register(
        nameof(Document),
        typeof(FlowDocument),
        typeof(FlowDocumentReader),
        new FrameworkPropertyMetadata(null, OnDocumentPropertyChanged));

    /// <summary>Identifies the <see cref="ViewingMode"/> property.</summary>
    public static readonly DependencyProperty ViewingModeProperty = DependencyProperty.Register(
        nameof(ViewingMode),
        typeof(FlowDocumentReaderViewingMode),
        typeof(FlowDocumentReader),
        new FrameworkPropertyMetadata(FlowDocumentReaderViewingMode.Page, OnViewingModeChanged, CoerceViewingMode),
        IsViewingMode);

    /// <summary>Identifies the <see cref="IsPageViewEnabled"/> property.</summary>
    public static readonly DependencyProperty IsPageViewEnabledProperty = RegisterEnabled(nameof(IsPageViewEnabled), FlowDocumentReaderViewingMode.Page);

    /// <summary>Identifies the <see cref="IsTwoPageViewEnabled"/> property.</summary>
    public static readonly DependencyProperty IsTwoPageViewEnabledProperty = RegisterEnabled(nameof(IsTwoPageViewEnabled), FlowDocumentReaderViewingMode.TwoPage);

    /// <summary>Identifies the <see cref="IsScrollViewEnabled"/> property.</summary>
    public static readonly DependencyProperty IsScrollViewEnabledProperty = RegisterEnabled(nameof(IsScrollViewEnabled), FlowDocumentReaderViewingMode.Scroll);

    /// <summary>Identifies the <see cref="IsFindEnabled"/> property.</summary>
    public static readonly DependencyProperty IsFindEnabledProperty = DependencyProperty.Register(
        nameof(IsFindEnabled),
        typeof(bool),
        typeof(FlowDocumentReader),
        new FrameworkPropertyMetadata(true, OnIsFindEnabledChanged));

    /// <summary>Identifies the <see cref="IsPrintEnabled"/> property.</summary>
    public static readonly DependencyProperty IsPrintEnabledProperty = DependencyProperty.Register(
        nameof(IsPrintEnabled),
        typeof(bool),
        typeof(FlowDocumentReader),
        new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="Zoom"/> property.</summary>
    public static readonly DependencyProperty ZoomProperty = DependencyProperty.Register(
        nameof(Zoom),
        typeof(double),
        typeof(FlowDocumentReader),
        new FrameworkPropertyMetadata(DefaultZoom, OnZoomPropertyChanged, static (d, v) => ((FlowDocumentReader)d).CoerceZoom((double)v!)),
        IsPositive);

    /// <summary>Identifies the <see cref="MaxZoom"/> property.</summary>
    public static readonly DependencyProperty MaxZoomProperty = DependencyProperty.Register(
        nameof(MaxZoom),
        typeof(double),
        typeof(FlowDocumentReader),
        new FrameworkPropertyMetadata(DefaultMaxZoom, OnZoomRangePropertyChanged, static (d, v) => Math.Max((double)v!, ((FlowDocumentReader)d).MinZoom)),
        IsPositive);

    /// <summary>Identifies the <see cref="MinZoom"/> property.</summary>
    public static readonly DependencyProperty MinZoomProperty = DependencyProperty.Register(
        nameof(MinZoom),
        typeof(double),
        typeof(FlowDocumentReader),
        new FrameworkPropertyMetadata(DefaultMinZoom, OnZoomRangePropertyChanged),
        IsPositive);

    /// <summary>Identifies the <see cref="ZoomIncrement"/> property.</summary>
    public static readonly DependencyProperty ZoomIncrementProperty = DependencyProperty.Register(
        nameof(ZoomIncrement),
        typeof(double),
        typeof(FlowDocumentReader),
        new FrameworkPropertyMetadata(DefaultZoomIncrement, OnZoomRangePropertyChanged),
        IsPositive);

    /// <summary>Identifies the <see cref="SelectionBrush"/> property.</summary>
    public static readonly DependencyProperty SelectionBrushProperty = DependencyProperty.Register(
        nameof(SelectionBrush),
        typeof(Brush),
        typeof(FlowDocumentReader),
        new FrameworkPropertyMetadata(SystemColors.HighlightBrush, static (d, _) => ((FlowDocumentReader)d).SyncSelectionAppearance()));

    /// <summary>Identifies the <see cref="SelectionOpacity"/> property.</summary>
    public static readonly DependencyProperty SelectionOpacityProperty = DependencyProperty.Register(
        nameof(SelectionOpacity),
        typeof(double),
        typeof(FlowDocumentReader),
        new FrameworkPropertyMetadata(DefaultSelectionOpacity, static (d, _) => ((FlowDocumentReader)d).SyncSelectionAppearance()),
        IsOpacity);

    /// <summary>Identifies the <see cref="IsSelectionActive"/> property.</summary>
    public static readonly DependencyProperty IsSelectionActiveProperty = DependencyProperty.Register(
        nameof(IsSelectionActive),
        typeof(bool),
        typeof(FlowDocumentReader),
        new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="IsInactiveSelectionHighlightEnabled"/> property.</summary>
    public static readonly DependencyProperty IsInactiveSelectionHighlightEnabledProperty = DependencyProperty.Register(
        nameof(IsInactiveSelectionHighlightEnabled),
        typeof(bool),
        typeof(FlowDocumentReader),
        new FrameworkPropertyMetadata(false, static (d, _) => ((FlowDocumentReader)d).SyncSelectionAppearance()));

    /// <summary>Identifies the <see cref="PageNumber"/> property.</summary>
    public static readonly DependencyProperty PageNumberProperty;

    /// <summary>Identifies the <see cref="PageCount"/> property.</summary>
    public static readonly DependencyProperty PageCountProperty;

    /// <summary>Identifies the <see cref="CanGoToPreviousPage"/> property.</summary>
    public static readonly DependencyProperty CanGoToPreviousPageProperty;

    /// <summary>Identifies the <see cref="CanGoToNextPage"/> property.</summary>
    public static readonly DependencyProperty CanGoToNextPageProperty;

    /// <summary>The command that switches the viewing mode.</summary>
    public static readonly RoutedUICommand SwitchViewingModeCommand;

    /// <summary>Identifies the <see cref="CanIncreaseZoom"/> property.</summary>
    public static readonly DependencyProperty CanIncreaseZoomProperty;

    /// <summary>Identifies the <see cref="CanDecreaseZoom"/> property.</summary>
    public static readonly DependencyProperty CanDecreaseZoomProperty;

    /// <summary>The name of the template part that holds the visible viewer.</summary>
    private const string ContentHostName = "PART_ContentHost";

    /// <summary>Stores the default zoom percentage.</summary>
    private const double DefaultZoom = 100.0;

    /// <summary>Stores the default largest zoom percentage.</summary>
    private const double DefaultMaxZoom = 200.0;

    /// <summary>Stores the default smallest zoom percentage.</summary>
    private const double DefaultMinZoom = 80.0;

    /// <summary>Stores the default zoom step.</summary>
    private const double DefaultZoomIncrement = 10.0;

    /// <summary>Stores the default selection opacity.</summary>
    private const double DefaultSelectionOpacity = 0.4;

    /// <summary>The key of the style of the page viewer that shows one page.</summary>
    private static readonly ComponentResourceKey PageViewStyleKey = new(typeof(PresentationUIStyleResources), "PUIPageViewStyleKey");

    /// <summary>The key of the style of the page viewer that shows two pages.</summary>
    private static readonly ComponentResourceKey TwoPageViewStyleKey = new(typeof(PresentationUIStyleResources), "PUITwoPageViewStyleKey");

    /// <summary>The key of the style of the scroll viewer that shows the document in scroll mode.</summary>
    private static readonly ComponentResourceKey ScrollViewStyleKey = new(typeof(PresentationUIStyleResources), "PUIScrollViewStyleKey");

    /// <summary>Identifies the read-only <see cref="PageNumber"/> property.</summary>
    private static readonly DependencyPropertyKey PageNumberPropertyKey;

    /// <summary>Identifies the read-only <see cref="PageCount"/> property.</summary>
    private static readonly DependencyPropertyKey PageCountPropertyKey;

    /// <summary>Identifies the read-only <see cref="CanGoToPreviousPage"/> property.</summary>
    private static readonly DependencyPropertyKey CanGoToPreviousPagePropertyKey;

    /// <summary>Identifies the read-only <see cref="CanGoToNextPage"/> property.</summary>
    private static readonly DependencyPropertyKey CanGoToNextPagePropertyKey;

    /// <summary>Identifies the read-only <see cref="CanIncreaseZoom"/> property.</summary>
    private static readonly DependencyPropertyKey CanIncreaseZoomPropertyKey;

    /// <summary>Identifies the read-only <see cref="CanDecreaseZoom"/> property.</summary>
    private static readonly DependencyPropertyKey CanDecreaseZoomPropertyKey;

    /// <summary>Stores the composed page viewer.</summary>
    private ReaderPageViewer? _pageViewer;

    /// <summary>Stores the composed scroll viewer.</summary>
    private ReaderScrollViewer? _scrollViewer;

    /// <summary>Stores the visible composed viewer.</summary>
    private FrameworkElement? _active;

    /// <summary>Stores the template part that holds the visible viewer.</summary>
    private Decorator? _contentHost;

    /// <summary>Stores whether the visible viewer is a visual child of the reader, which it is while no template shows it.</summary>
    private bool _activeIsVisualChild;

    /// <summary>Initializes static members of the <see cref="FlowDocumentReader"/> class.</summary>
    static FlowDocumentReader()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(FlowDocumentReader),
            new FrameworkPropertyMetadata(new ComponentResourceKey(typeof(PresentationUIStyleResources), "PUIFlowDocumentReader")));
        PageNumberPropertyKey = RegisterKey(nameof(PageNumber), 0);
        PageNumberProperty = PageNumberPropertyKey.DependencyProperty;
        PageCountPropertyKey = RegisterKey(nameof(PageCount), 0);
        PageCountProperty = PageCountPropertyKey.DependencyProperty;
        CanGoToPreviousPagePropertyKey = RegisterKey(nameof(CanGoToPreviousPage), false);
        CanGoToPreviousPageProperty = CanGoToPreviousPagePropertyKey.DependencyProperty;
        CanGoToNextPagePropertyKey = RegisterKey(nameof(CanGoToNextPage), false);
        CanGoToNextPageProperty = CanGoToNextPagePropertyKey.DependencyProperty;
        CanIncreaseZoomPropertyKey = RegisterKey(nameof(CanIncreaseZoom), true);
        CanIncreaseZoomProperty = CanIncreaseZoomPropertyKey.DependencyProperty;
        CanDecreaseZoomPropertyKey = RegisterKey(nameof(CanDecreaseZoom), true);
        CanDecreaseZoomProperty = CanDecreaseZoomPropertyKey.DependencyProperty;
        SwitchViewingModeCommand = new("Switch Viewing Mode", nameof(SwitchViewingMode), typeof(FlowDocumentReader));
        RegisterCommands();
    }

    /// <summary>Initializes a new instance of the <see cref="FlowDocumentReader"/> class.</summary>
    public FlowDocumentReader() => UpdateActiveViewer();

    /// <summary>Gets or sets the displayed document.</summary>
    public FlowDocument? Document { get => (FlowDocument?)GetValue(DocumentProperty); set => SetValue(DocumentProperty, value); }

    /// <summary>Gets or sets the viewing mode.</summary>
    public FlowDocumentReaderViewingMode ViewingMode
    {
        get => (FlowDocumentReaderViewingMode)GetValue(ViewingModeProperty)!;
        set => SetValue(ViewingModeProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the page viewing mode is available.</summary>
    public bool IsPageViewEnabled { get => (bool)GetValue(IsPageViewEnabledProperty)!; set => SetValue(IsPageViewEnabledProperty, value); }

    /// <summary>Gets or sets a value indicating whether the two-page viewing mode is available.</summary>
    public bool IsTwoPageViewEnabled { get => (bool)GetValue(IsTwoPageViewEnabledProperty)!; set => SetValue(IsTwoPageViewEnabledProperty, value); }

    /// <summary>Gets or sets a value indicating whether the scroll viewing mode is available.</summary>
    public bool IsScrollViewEnabled { get => (bool)GetValue(IsScrollViewEnabledProperty)!; set => SetValue(IsScrollViewEnabledProperty, value); }

    /// <summary>Gets or sets a value indicating whether finding is available.</summary>
    public bool IsFindEnabled { get => (bool)GetValue(IsFindEnabledProperty)!; set => SetValue(IsFindEnabledProperty, value); }

    /// <summary>Gets or sets a value indicating whether printing is available.</summary>
    public bool IsPrintEnabled { get => (bool)GetValue(IsPrintEnabledProperty)!; set => SetValue(IsPrintEnabledProperty, value); }

    /// <summary>Gets the current page number.</summary>
    public int PageNumber => (int)GetValue(PageNumberProperty)!;

    /// <summary>Gets the page count.</summary>
    public int PageCount => (int)GetValue(PageCountProperty)!;

    /// <summary>Gets a value indicating whether a previous page exists.</summary>
    public bool CanGoToPreviousPage => (bool)GetValue(CanGoToPreviousPageProperty)!;

    /// <summary>Gets a value indicating whether a next page exists.</summary>
    public bool CanGoToNextPage => (bool)GetValue(CanGoToNextPageProperty)!;

    /// <summary>Gets or sets the zoom percentage.</summary>
    public double Zoom { get => (double)GetValue(ZoomProperty)!; set => SetValue(ZoomProperty, value); }

    /// <summary>Gets or sets the largest permitted zoom percentage.</summary>
    public double MaxZoom { get => (double)GetValue(MaxZoomProperty)!; set => SetValue(MaxZoomProperty, value); }

    /// <summary>Gets or sets the smallest permitted zoom percentage.</summary>
    public double MinZoom { get => (double)GetValue(MinZoomProperty)!; set => SetValue(MinZoomProperty, value); }

    /// <summary>Gets or sets the amount by which one zoom step changes the zoom.</summary>
    public double ZoomIncrement { get => (double)GetValue(ZoomIncrementProperty)!; set => SetValue(ZoomIncrementProperty, value); }

    /// <summary>Gets a value indicating whether the zoom can increase.</summary>
    public bool CanIncreaseZoom => (bool)GetValue(CanIncreaseZoomProperty)!;

    /// <summary>Gets a value indicating whether the zoom can decrease.</summary>
    public bool CanDecreaseZoom => (bool)GetValue(CanDecreaseZoomProperty)!;

    /// <summary>Gets or sets the brush of the selection.</summary>
    public Brush? SelectionBrush { get => (Brush?)GetValue(SelectionBrushProperty); set => SetValue(SelectionBrushProperty, value); }

    /// <summary>Gets or sets the opacity of the selection.</summary>
    public double SelectionOpacity { get => (double)GetValue(SelectionOpacityProperty)!; set => SetValue(SelectionOpacityProperty, value); }

    /// <summary>Gets a value indicating whether the selection is active.</summary>
    public bool IsSelectionActive => (bool)GetValue(IsSelectionActiveProperty)!;

    /// <summary>Gets or sets a value indicating whether an inactive selection stays highlighted.</summary>
    public bool IsInactiveSelectionHighlightEnabled
    {
        get => (bool)GetValue(IsInactiveSelectionHighlightEnabledProperty)!;
        set => SetValue(IsInactiveSelectionHighlightEnabledProperty, value);
    }

    /// <summary>Gets the text selection of the displayed document in the viewing mode, or <see langword="null"/> without a document.</summary>
    public TextSelection? Selection => ViewingMode == FlowDocumentReaderViewingMode.Scroll ? ScrollViewer.Selection : PageViewer.Selection;

    /// <summary>Gets the visible composed viewer.</summary>
    internal FrameworkElement? ActiveViewer => _active;

    /// <summary>Gets the logical children.</summary>
    protected internal override IEnumerator LogicalChildren => Document is null ? Panel.EmptyLogicalChildren : new object[] { Document }.GetEnumerator();

    /// <summary>Gets a value indicating whether the visible viewer is printing; only CancelPrint is available then.</summary>
    private bool IsPrintInProgress => _active is FlowDocumentPageViewer { IsPrintInProgress: true } or FlowDocumentScrollViewer { IsPrinting: true };

    /// <summary>Gets the composed page viewer, creating it on first use.</summary>
    private ReaderPageViewer PageViewer => _pageViewer ??= new(this);

    /// <summary>Gets the composed scroll viewer, creating it on first use.</summary>
    private ReaderScrollViewer ScrollViewer => _scrollViewer ??= new(this);

    /// <summary>Gets whether a page can be shown.</summary>
    /// <param name="pageNumber">The one-based page number.</param>
    /// <returns>True when the page exists.</returns>
    public bool CanGoToPage(int pageNumber) => ViewingMode != FlowDocumentReaderViewingMode.Scroll && PageViewer.CanGoToPage(pageNumber);

    /// <summary>Switches the viewing mode when it is enabled.</summary>
    /// <param name="viewingMode">The viewing mode.</param>
    public void SwitchViewingMode(FlowDocumentReaderViewingMode viewingMode)
    {
        if (!IsViewingMode(viewingMode))
        {
            throw new InvalidEnumArgumentException(nameof(viewingMode), (int)viewingMode, typeof(FlowDocumentReaderViewingMode));
        }

        if (!IsModeEnabled(this, viewingMode) || viewingMode == ViewingMode)
        {
            return;
        }

        SwitchViewingModeCore(viewingMode);
    }

    /// <summary>Increases the zoom by <see cref="ZoomIncrement"/>.</summary>
    public void IncreaseZoom() => OnIncreaseZoomCommand();

    /// <summary>Decreases the zoom by <see cref="ZoomIncrement"/>.</summary>
    public void DecreaseZoom() => OnDecreaseZoomCommand();

    /// <summary>Opens the find toolbar; it is not available on this platform.</summary>
    public void Find() => OnFindCommand();

    /// <summary>Shows the print dialog and prints the document; this is the Print command.</summary>
    public void Print() => OnPrintCommand();

    /// <summary>Cancels printing; printing is not available on this platform.</summary>
    public void CancelPrint() => OnCancelPrintCommand();

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        DetachActive();
        FindController.SetHost(GetTemplateChild(FindToolBarHostName) as Decorator);
        _contentHost = GetTemplateChild(ContentHostName) as Decorator;
        AttachActive();
    }

    /// <inheritdoc/>
    internal override Size MeasureControlContent(Size availableSize)
    {
        if (Template is not null || _active is null)
        {
            return base.MeasureControlContent(availableSize);
        }

        _active.Measure(availableSize);
        return _active.DesiredSize;
    }

    /// <inheritdoc/>
    internal override Size ArrangeControlContent(Size finalSize)
    {
        if (Template is not null || _active is null)
        {
            return base.ArrangeControlContent(finalSize);
        }

        _active.Arrange(new(0, 0, finalSize.Width, finalSize.Height));
        return finalSize;
    }

    /// <summary>Refreshes the page state from the visible page viewer.</summary>
    internal void UpdatePageState()
    {
        if (_active is ReaderScrollViewer)
        {
            var pages = Document is null ? 0 : 1;
            SetPageState(pages, pages, false, false);
            return;
        }

        var viewer = PageViewer;
        SetPageState(viewer.MasterPageNumber, viewer.PageCount, viewer.CanGoToPreviousPage, viewer.CanGoToNextPage);
    }

    /// <inheritdoc/>
    protected override AutomationPeer? OnCreateAutomationPeer() => new FlowDocumentReaderAutomationPeer(this);

    /// <inheritdoc/>
    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        UpdateActiveViewer();
    }

    /// <inheritdoc/>
    protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsKeyboardFocusWithinChanged(e);
        SetValue(IsSelectionActiveProperty, IsKeyboardFocusWithin);
    }

    /// <summary>Called when the display resolution changes.</summary>
    /// <param name="oldDpi">The previous scale.</param>
    /// <param name="newDpi">The new scale.</param>
    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi) => Document?.SetDpi(newDpi);

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnKeyDown(e);
        if (!e.Handled && HandleFindKey(e))
        {
            e.Handled = true;
            return;
        }

        if (e.Handled || (Keyboard.Modifiers & ModifierKeys.Control) == 0)
        {
            return;
        }

        var mode = e.Key switch
        {
            Key.D1 => FlowDocumentReaderViewingMode.Page,
            Key.D2 => FlowDocumentReaderViewingMode.TwoPage,
            Key.D3 => FlowDocumentReaderViewingMode.Scroll,
            _ => (FlowDocumentReaderViewingMode?)null,
        };

        if (mode is null)
        {
            return;
        }

        OnSwitchViewingModeCommand(mode.Value);
        e.Handled = true;
    }

    /// <summary>Switches the viewing mode.</summary>
    /// <param name="viewingMode">The viewing mode.</param>
    protected virtual void SwitchViewingModeCore(FlowDocumentReaderViewingMode viewingMode) => SetCurrentValue(ViewingModeProperty, viewingMode);

    /// <summary>Handles the SwitchViewingMode command.</summary>
    /// <param name="viewingMode">The viewing mode.</param>
    protected virtual void OnSwitchViewingModeCommand(FlowDocumentReaderViewingMode viewingMode) => SwitchViewingMode(viewingMode);

    /// <summary>Handles the IncreaseZoom command.</summary>
    protected virtual void OnIncreaseZoomCommand()
    {
        if (!CanIncreaseZoom)
        {
            return;
        }

        Zoom += ZoomIncrement;
    }

    /// <summary>Handles the DecreaseZoom command.</summary>
    protected virtual void OnDecreaseZoomCommand()
    {
        if (!CanDecreaseZoom)
        {
            return;
        }

        Zoom -= ZoomIncrement;
    }

    /// <summary>Handles the Print command: prints the document through the viewer of the current viewing mode.</summary>
    protected virtual void OnPrintCommand()
    {
        if (_active is FlowDocumentPageViewer pageViewer)
        {
            pageViewer.Print();
        }
        else if (_active is FlowDocumentScrollViewer scrollViewer)
        {
            scrollViewer.Print();
        }
    }

    /// <summary>Handles the CancelPrint command: cancels the print job that is under way.</summary>
    protected virtual void OnCancelPrintCommand()
    {
        if (_active is FlowDocumentPageViewer pageViewer)
        {
            pageViewer.CancelPrint();
        }
        else if (_active is FlowDocumentScrollViewer scrollViewer)
        {
            scrollViewer.CancelPrint();
        }
    }

    /// <summary>Called when a print job completed.</summary>
    protected virtual void OnPrintCompleted() => CommandManager.InvalidateRequerySuggested();

    /// <summary>Gets whether a value is a viewing mode.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True when valid.</returns>
    private static bool IsViewingMode(object? value) => value is FlowDocumentReaderViewingMode and >= FlowDocumentReaderViewingMode.Page and <= FlowDocumentReaderViewingMode.Scroll;

    /// <summary>Gets whether a value is a finite positive double.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True when valid.</returns>
    private static bool IsPositive(object? value) => value is double number && double.IsFinite(number) && number > 0;

    /// <summary>Gets whether a value is an opacity.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True when valid.</returns>
    private static bool IsOpacity(object? value) => value is double opacity && double.IsFinite(opacity) && opacity is >= 0 and <= 1;

    /// <summary>Gets whether a viewing mode is enabled.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="mode">The mode.</param>
    /// <returns>True when enabled.</returns>
    private static bool IsModeEnabled(FlowDocumentReader reader, FlowDocumentReaderViewingMode mode) => mode switch
    {
        FlowDocumentReaderViewingMode.Page => reader.IsPageViewEnabled,
        FlowDocumentReaderViewingMode.TwoPage => reader.IsTwoPageViewEnabled,
        _ => reader.IsScrollViewEnabled,
    };

    /// <summary>Registers a viewing mode availability property.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="mode">The mode it controls.</param>
    /// <returns>The property.</returns>
    private static DependencyProperty RegisterEnabled(string name, FlowDocumentReaderViewingMode mode) =>
        DependencyProperty.Register(
            name,
            typeof(bool),
            typeof(FlowDocumentReader),
            new FrameworkPropertyMetadata(true, null, (d, v) => CoerceEnabled((FlowDocumentReader)d, mode, (bool)v!)));

    /// <summary>Registers a read-only integer property.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="defaultValue">The default value.</param>
    /// <returns>The property key.</returns>
    private static DependencyPropertyKey RegisterKey(string name, int defaultValue) =>
        DependencyProperty.RegisterReadOnly(name, typeof(int), typeof(FlowDocumentReader), new FrameworkPropertyMetadata(defaultValue));

    /// <summary>Registers a read-only Boolean property.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="defaultValue">The default value.</param>
    /// <returns>The property key.</returns>
    private static DependencyPropertyKey RegisterKey(string name, bool defaultValue) =>
        DependencyProperty.RegisterReadOnly(name, typeof(bool), typeof(FlowDocumentReader), new FrameworkPropertyMetadata(defaultValue));

    /// <summary>Keeps at least one viewing mode enabled and the current one available.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="mode">The controlled mode.</param>
    /// <param name="requested">The requested value.</param>
    /// <returns>The permitted value.</returns>
    private static bool CoerceEnabled(FlowDocumentReader reader, FlowDocumentReaderViewingMode mode, bool requested)
    {
        if (requested || reader.ViewingMode == mode)
        {
            return true;
        }

        return !reader.AnyOtherEnabled(mode);
    }

    /// <summary>Disables Print for the viewers inside a reader while printing is disabled on the reader.</summary>
    /// <param name="target">The reader.</param>
    /// <param name="args">The event data.</param>
    private static void HandlePreviewCanExecute(object target, CanExecuteRoutedEventArgs args)
    {
        if (args.Command != ApplicationCommands.Print || ((FlowDocumentReader)target).IsPrintEnabled)
        {
            return;
        }

        args.CanExecute = false;
        args.Handled = true;
    }

    /// <summary>Registers the class command bindings.</summary>
    private static void RegisterCommands()
    {
        EventManager.RegisterClassHandler(typeof(FlowDocumentReader), CommandManager.PreviewCanExecuteEvent, new CanExecuteRoutedEventHandler(HandlePreviewCanExecute));
        Bind(NavigationCommands.NextPage, static (v, _) => v.PageViewer.NextPage(), static (v, _) => v.CanGoToNextPage);
        Bind(NavigationCommands.PreviousPage, static (v, _) => v.PageViewer.PreviousPage(), static (v, _) => v.CanGoToPreviousPage);
        Bind(NavigationCommands.FirstPage, static (v, _) => v.PageViewer.FirstPage(), static (v, _) => v.CanGoToPreviousPage);
        Bind(NavigationCommands.LastPage, static (v, _) => v.PageViewer.LastPage(), static (v, _) => v.CanGoToNextPage);
        Bind(NavigationCommands.IncreaseZoom, static (v, _) => v.OnIncreaseZoomCommand(), static (v, _) => v.CanIncreaseZoom);
        Bind(NavigationCommands.DecreaseZoom, static (v, _) => v.OnDecreaseZoomCommand(), static (v, _) => v.CanDecreaseZoom);
        Bind(ApplicationCommands.Find, static (v, _) => v.OnFindCommand(), static (v, _) => v.FindController.CanShow);
        Bind(ApplicationCommands.Print, static (v, _) => v.OnPrintCommand(), static (v, _) => v.Document is not null && v.IsPrintEnabled && !v.IsPrintInProgress);
        Bind(ApplicationCommands.CancelPrint, static (v, _) => v.OnCancelPrintCommand(), static (v, _) => v.IsPrintInProgress);
        Bind(SwitchViewingModeCommand, static (v, p) => v.ExecuteSwitch(p), static (v, p) => v.CanExecuteSwitch(p));
    }

    /// <summary>Registers one class command binding.</summary>
    /// <param name="command">The command.</param>
    /// <param name="execute">The action.</param>
    /// <param name="canExecute">The enabled test.</param>
    private static void Bind(RoutedCommand command, Action<FlowDocumentReader, object?> execute, Func<FlowDocumentReader, object?, bool> canExecute) =>
        CommandManager.RegisterClassCommandBinding(
            typeof(FlowDocumentReader),
            new(command, (s, e) => execute((FlowDocumentReader)s, e.Parameter), (s, e) => e.CanExecute = canExecute((FlowDocumentReader)s, e.Parameter)));

    /// <summary>Handles a document change.</summary>
    /// <param name="d">The reader.</param>
    /// <param name="e">The change.</param>
    private static void OnDocumentPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((FlowDocumentReader)d).AttachDocument();

    /// <summary>Handles a viewing mode change.</summary>
    /// <param name="d">The reader.</param>
    /// <param name="e">The change.</param>
    private static void OnViewingModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((FlowDocumentReader)d).UpdateActiveViewer();

    /// <summary>Handles a zoom change.</summary>
    /// <param name="d">The reader.</param>
    /// <param name="e">The change.</param>
    private static void OnZoomPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((FlowDocumentReader)d).SyncZoom();

    /// <summary>Handles a zoom range change.</summary>
    /// <param name="d">The reader.</param>
    /// <param name="e">The change.</param>
    private static void OnZoomRangePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var reader = (FlowDocumentReader)d;
        reader.CoerceValue(MaxZoomProperty);
        reader.CoerceValue(ZoomProperty);
        reader.SyncZoom();
    }

    /// <summary>Keeps the requested viewing mode enabled.</summary>
    /// <param name="d">The reader.</param>
    /// <param name="value">The requested mode.</param>
    /// <returns>The permitted mode.</returns>
    private static object? CoerceViewingMode(DependencyObject d, object? value)
    {
        var reader = (FlowDocumentReader)d;
        var mode = (FlowDocumentReaderViewingMode)value!;
        return IsModeEnabled(reader, mode) ? mode : reader.ViewingMode;
    }

    /// <summary>Converts a command parameter to a viewing mode.</summary>
    /// <param name="parameter">A viewing mode or its name.</param>
    /// <param name="mode">The viewing mode.</param>
    /// <returns>Whether the parameter names a viewing mode.</returns>
    private static bool TryConvertMode(object? parameter, out FlowDocumentReaderViewingMode mode)
    {
        mode = default;
        if (parameter is FlowDocumentReaderViewingMode value && IsViewingMode(value))
        {
            mode = value;
            return true;
        }

        if (parameter is not string name || !Enum.TryParse<FlowDocumentReaderViewingMode>(name, true, out var parsed) || !IsViewingMode(parsed))
        {
            return false;
        }

        mode = parsed;
        return true;
    }

    /// <summary>Clamps the zoom to the permitted range.</summary>
    /// <param name="zoom">The requested zoom.</param>
    /// <returns>The permitted zoom.</returns>
    private double CoerceZoom(double zoom) => Math.Max(MinZoom, Math.Min(MaxZoom, zoom));

    /// <summary>Gets whether any other viewing mode is enabled.</summary>
    /// <param name="mode">The mode to skip.</param>
    /// <returns>True when another mode is enabled.</returns>
    private bool AnyOtherEnabled(FlowDocumentReaderViewingMode mode) =>
        (mode != FlowDocumentReaderViewingMode.Page && IsPageViewEnabled)
        || (mode != FlowDocumentReaderViewingMode.TwoPage && IsTwoPageViewEnabled)
        || (mode != FlowDocumentReaderViewingMode.Scroll && IsScrollViewEnabled);

    /// <summary>Executes the SwitchViewingMode command.</summary>
    /// <param name="parameter">The command parameter.</param>
    private void ExecuteSwitch(object? parameter)
    {
        if (TryConvertMode(parameter, out var mode))
        {
            OnSwitchViewingModeCommand(mode);
            return;
        }

        if (parameter is not null || FindNextEnabledMode() is not { } next)
        {
            return;
        }

        OnSwitchViewingModeCommand(next);
    }

    /// <summary>Gets whether the SwitchViewingMode command can run: its mode is enabled, or it has no parameter and switches to the next enabled mode.</summary>
    /// <param name="parameter">The command parameter, a viewing mode or its name.</param>
    /// <returns>True when the command can run.</returns>
    private bool CanExecuteSwitch(object? parameter) =>
        TryConvertMode(parameter, out var mode) ? IsModeEnabled(this, mode) : parameter is null;

    /// <summary>Finds the next enabled viewing mode after the current one.</summary>
    /// <returns>The mode, or null when no other mode is enabled.</returns>
    private FlowDocumentReaderViewingMode? FindNextEnabledMode()
    {
        const int modeTotal = 3;
        for (var step = 1; step < modeTotal; step++)
        {
            var candidate = (FlowDocumentReaderViewingMode)(((int)ViewingMode + step) % modeTotal);
            if (IsModeEnabled(this, candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>Publishes the page state.</summary>
    /// <param name="number">The page number.</param>
    /// <param name="count">The page count.</param>
    /// <param name="previous">Whether a previous page exists.</param>
    /// <param name="next">Whether a next page exists.</param>
    private void SetPageState(int number, int count, bool previous, bool next)
    {
        SetValue(PageNumberPropertyKey, number);
        SetValue(PageCountPropertyKey, count);
        SetValue(CanGoToPreviousPagePropertyKey, previous);
        SetValue(CanGoToNextPagePropertyKey, next);
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>Gives the document to the visible viewer.</summary>
    private void AttachDocument()
    {
        ScrollViewer.Document = null;
        PageViewer.Document = null;
        if (_active is ReaderScrollViewer)
        {
            ScrollViewer.Document = Document;
        }
        else
        {
            PageViewer.Document = Document;
        }

        UpdatePageState();
        FindController.CloseIfUnavailable();
    }

    /// <summary>Shows the viewer for the current viewing mode.</summary>
    private void UpdateActiveViewer()
    {
        var kept = CaptureSelection();
        FrameworkElement target = ViewingMode == FlowDocumentReaderViewingMode.Scroll ? ScrollViewer : PageViewer;
        PageViewer.SetResourceReference(StyleProperty, ViewingMode == FlowDocumentReaderViewingMode.TwoPage ? TwoPageViewStyleKey : PageViewStyleKey);
        ScrollViewer.SetResourceReference(StyleProperty, ScrollViewStyleKey);
        if (ReferenceEquals(_active, target))
        {
            return;
        }

        ScrollViewer.Document = null;
        PageViewer.Document = null;
        DetachActive();
        _active = target;
        AttachActive();
        SyncZoom();
        AttachDocument();
        RestoreSelection(kept);
        InvalidateMeasure();
    }

    /// <summary>Puts the visible viewer into the content host of the template, or makes it a visual child while no template shows it.</summary>
    private void AttachActive()
    {
        if (_active is null)
        {
            return;
        }

        if (_contentHost is not null)
        {
            _contentHost.Child = _active;
            return;
        }

        if (Template is not null)
        {
            return;
        }

        AddChildVisual(_active);
        _activeIsVisualChild = true;
    }

    /// <summary>Takes the visible viewer out of the content host or the visual children.</summary>
    private void DetachActive()
    {
        if (_active is null)
        {
            return;
        }

        if (_contentHost is not null && ReferenceEquals(_contentHost.Child, _active))
        {
            _contentHost.Child = null;
        }

        if (!_activeIsVisualChild)
        {
            return;
        }

        RemoveChildVisual(_active);
        _activeIsVisualChild = false;
    }

    /// <summary>Pushes the zoom state to the composed viewers.</summary>
    private void SyncZoom()
    {
        // The minimum is applied twice so the maximum is never coerced against a stale minimum.
        var page = PageViewer;
        var scroll = ScrollViewer;
        page.MinZoom = MinZoom;
        page.MaxZoom = MaxZoom;
        page.MinZoom = MinZoom;
        page.ZoomIncrement = ZoomIncrement;
        page.Zoom = Zoom;
        scroll.MinZoom = MinZoom;
        scroll.MaxZoom = MaxZoom;
        scroll.MinZoom = MinZoom;
        scroll.ZoomIncrement = ZoomIncrement;
        scroll.Zoom = Zoom;
        SetValue(CanIncreaseZoomPropertyKey, Zoom < MaxZoom);
        SetValue(CanDecreaseZoomPropertyKey, Zoom > MinZoom);
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>A page viewer that reports page changes and zoom requests to its reader.</summary>
    /// <param name="owner">The reader.</param>
    private sealed class ReaderPageViewer(FlowDocumentReader owner) : FlowDocumentPageViewer
    {
        /// <inheritdoc/>
        protected override void OnPrintCompleted()
        {
            base.OnPrintCompleted();
            owner.OnPrintCompleted();
        }

        /// <inheritdoc/>
        protected override void OnPageViewsChanged()
        {
            base.OnPageViewsChanged();
            owner.UpdatePageState();
        }

        /// <inheritdoc/>
        protected override void OnDocumentChanged()
        {
            base.OnDocumentChanged();
            owner.UpdatePageState();
        }

        /// <inheritdoc/>
        protected override void OnMasterPageNumberChanged()
        {
            base.OnMasterPageNumberChanged();
            owner.UpdatePageState();
        }

        /// <inheritdoc/>
        protected override void OnIncreaseZoomCommand() => owner.OnIncreaseZoomCommand();

        /// <inheritdoc/>
        protected override void OnDecreaseZoomCommand() => owner.OnDecreaseZoomCommand();
    }

    /// <summary>A scroll viewer that reports zoom requests to its reader.</summary>
    /// <param name="owner">The reader.</param>
    private sealed class ReaderScrollViewer(FlowDocumentReader owner) : FlowDocumentScrollViewer
    {
        /// <inheritdoc/>
        protected override void OnPrintCompleted()
        {
            base.OnPrintCompleted();
            owner.OnPrintCompleted();
        }

        /// <inheritdoc/>
        protected override void OnIncreaseZoomCommand() => owner.OnIncreaseZoomCommand();

        /// <inheritdoc/>
        protected override void OnDecreaseZoomCommand() => owner.OnDecreaseZoomCommand();
    }
}

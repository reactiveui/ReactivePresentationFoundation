// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Windows.Annotations;
using System.Windows.Automation.Peers;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Displays a flow document in a continuously scrolling view.</summary>
/// <remarks>Printing is not available on this platform.</remarks>
public partial class FlowDocumentScrollViewer : Control
{
    /// <summary>Identifies the <see cref="Document"/> property.</summary>
    public static readonly DependencyProperty DocumentProperty = DependencyProperty.Register(
        nameof(Document),
        typeof(FlowDocument),
        typeof(FlowDocumentScrollViewer),
        new FrameworkPropertyMetadata(null, OnDocumentPropertyChanged));

    /// <summary>Identifies the <see cref="Zoom"/> property.</summary>
    public static readonly DependencyProperty ZoomProperty = DependencyProperty.Register(
        nameof(Zoom),
        typeof(double),
        typeof(FlowDocumentScrollViewer),
        new FrameworkPropertyMetadata(DefaultZoom, OnZoomPropertyChanged, static (d, v) => ((FlowDocumentScrollViewer)d).CoerceZoom((double)v!)),
        IsPositive);

    /// <summary>Identifies the <see cref="MaxZoom"/> property.</summary>
    public static readonly DependencyProperty MaxZoomProperty = DependencyProperty.Register(
        nameof(MaxZoom),
        typeof(double),
        typeof(FlowDocumentScrollViewer),
        new FrameworkPropertyMetadata(DefaultMaxZoom, OnZoomRangePropertyChanged, static (d, v) => Math.Max((double)v!, ((FlowDocumentScrollViewer)d).MinZoom)),
        IsPositive);

    /// <summary>Identifies the <see cref="MinZoom"/> property.</summary>
    public static readonly DependencyProperty MinZoomProperty = DependencyProperty.Register(
        nameof(MinZoom),
        typeof(double),
        typeof(FlowDocumentScrollViewer),
        new FrameworkPropertyMetadata(DefaultMinZoom, OnZoomRangePropertyChanged),
        IsPositive);

    /// <summary>Identifies the <see cref="ZoomIncrement"/> property.</summary>
    public static readonly DependencyProperty ZoomIncrementProperty = DependencyProperty.Register(
        nameof(ZoomIncrement),
        typeof(double),
        typeof(FlowDocumentScrollViewer),
        new FrameworkPropertyMetadata(DefaultZoomIncrement),
        IsPositive);

    /// <summary>Identifies the <see cref="SelectionBrush"/> property.</summary>
    public static readonly DependencyProperty SelectionBrushProperty = DependencyProperty.Register(
        nameof(SelectionBrush),
        typeof(Brush),
        typeof(FlowDocumentScrollViewer),
        new FrameworkPropertyMetadata(SystemColors.HighlightBrush));

    /// <summary>Identifies the <see cref="SelectionOpacity"/> property.</summary>
    public static readonly DependencyProperty SelectionOpacityProperty = DependencyProperty.Register(
        nameof(SelectionOpacity),
        typeof(double),
        typeof(FlowDocumentScrollViewer),
        new FrameworkPropertyMetadata(DefaultSelectionOpacity),
        IsOpacity);

    /// <summary>Identifies the <see cref="IsSelectionActive"/> property.</summary>
    public static readonly DependencyProperty IsSelectionActiveProperty = DependencyProperty.Register(
        nameof(IsSelectionActive),
        typeof(bool),
        typeof(FlowDocumentScrollViewer),
        new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="IsInactiveSelectionHighlightEnabled"/> property.</summary>
    public static readonly DependencyProperty IsInactiveSelectionHighlightEnabledProperty = DependencyProperty.Register(
        nameof(IsInactiveSelectionHighlightEnabled),
        typeof(bool),
        typeof(FlowDocumentScrollViewer),
        new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the <see cref="IsSelectionEnabled"/> property.</summary>
    public static readonly DependencyProperty IsSelectionEnabledProperty = DependencyProperty.Register(
        nameof(IsSelectionEnabled),
        typeof(bool),
        typeof(FlowDocumentScrollViewer),
        new FrameworkPropertyMetadata(true, OnIsSelectionEnabledChanged));

    /// <summary>Identifies the <see cref="IsToolBarVisible"/> property.</summary>
    public static readonly DependencyProperty IsToolBarVisibleProperty = DependencyProperty.Register(
        nameof(IsToolBarVisible),
        typeof(bool),
        typeof(FlowDocumentScrollViewer),
        new FrameworkPropertyMetadata(false, OnIsToolBarVisibleChanged));

    /// <summary>Identifies the <see cref="HorizontalScrollBarVisibility"/> property.</summary>
    public static readonly DependencyProperty HorizontalScrollBarVisibilityProperty = DependencyProperty.Register(
        nameof(HorizontalScrollBarVisibility),
        typeof(ScrollBarVisibility),
        typeof(FlowDocumentScrollViewer),
        new FrameworkPropertyMetadata(ScrollBarVisibility.Auto, OnScrollBarVisibilityChanged));

    /// <summary>Identifies the <see cref="VerticalScrollBarVisibility"/> property.</summary>
    public static readonly DependencyProperty VerticalScrollBarVisibilityProperty = DependencyProperty.Register(
        nameof(VerticalScrollBarVisibility),
        typeof(ScrollBarVisibility),
        typeof(FlowDocumentScrollViewer),
        new FrameworkPropertyMetadata(ScrollBarVisibility.Auto, OnScrollBarVisibilityChanged));

    /// <summary>Identifies the <see cref="CanIncreaseZoom"/> property.</summary>
    public static readonly DependencyProperty CanIncreaseZoomProperty;

    /// <summary>Identifies the <see cref="CanDecreaseZoom"/> property.</summary>
    public static readonly DependencyProperty CanDecreaseZoomProperty;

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

    /// <summary>Stores the percentage base.</summary>
    private const double Percent = 100.0;

    /// <summary>Identifies the read-only <see cref="CanIncreaseZoom"/> property.</summary>
    private static readonly DependencyPropertyKey CanIncreaseZoomPropertyKey;

    /// <summary>Identifies the read-only <see cref="CanDecreaseZoom"/> property.</summary>
    private static readonly DependencyPropertyKey CanDecreaseZoomPropertyKey;

    /// <summary>Stores the composed read-only text host.</summary>
    private readonly RichTextBox _host = new() { IsReadOnly = true, IsDocumentEnabled = true };

    /// <summary>Initializes static members of the <see cref="FlowDocumentScrollViewer"/> class.</summary>
    static FlowDocumentScrollViewer()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(FlowDocumentScrollViewer),
            new FrameworkPropertyMetadata(new ComponentResourceKey(typeof(PresentationUIStyleResources), "PUIFlowDocumentScrollViewer")));
        CanIncreaseZoomPropertyKey = DependencyProperty.RegisterReadOnly(nameof(CanIncreaseZoom), typeof(bool), typeof(FlowDocumentScrollViewer), new FrameworkPropertyMetadata(true));
        CanIncreaseZoomProperty = CanIncreaseZoomPropertyKey.DependencyProperty;
        CanDecreaseZoomPropertyKey = DependencyProperty.RegisterReadOnly(nameof(CanDecreaseZoom), typeof(bool), typeof(FlowDocumentScrollViewer), new FrameworkPropertyMetadata(true));
        CanDecreaseZoomProperty = CanDecreaseZoomPropertyKey.DependencyProperty;
        Bind(NavigationCommands.IncreaseZoom, static v => v.OnIncreaseZoomCommand(), static v => v.CanIncreaseZoom);
        Bind(NavigationCommands.DecreaseZoom, static v => v.OnDecreaseZoomCommand(), static v => v.CanDecreaseZoom);
        Bind(ApplicationCommands.Find, static v => v.OnFindCommand(), static v => v.FindController.CanShow);
        Bind(ApplicationCommands.Print, static v => v.OnPrintCommand(), static _ => false);
        Bind(ApplicationCommands.CancelPrint, static v => v.OnCancelPrintCommand(), static _ => false);
    }

    /// <summary>Initializes a new instance of the <see cref="FlowDocumentScrollViewer"/> class.</summary>
    public FlowDocumentScrollViewer()
    {
        SetValue(AnnotationService.DataIdProperty, AnnotationService.FlowDocumentDataId);
        AddChildVisual(_host);
        _hostIsVisualChild = true;
        _host.VerticalScrollBarVisibility = VerticalScrollBarVisibility;
        _host.HorizontalScrollBarVisibility = HorizontalScrollBarVisibility;
        _host.IsKeyboardFocusWithinChanged += (_, _) => SetValue(IsSelectionActiveProperty, _host.IsKeyboardFocusWithin);
    }

    /// <summary>Gets or sets the displayed document.</summary>
    public FlowDocument? Document { get => (FlowDocument?)GetValue(DocumentProperty); set => SetValue(DocumentProperty, value); }

    /// <summary>Gets or sets the zoom percentage.</summary>
    public double Zoom { get => (double)GetValue(ZoomProperty)!; set => SetValue(ZoomProperty, value); }

    /// <summary>Gets or sets the largest permitted zoom percentage.</summary>
    public double MaxZoom { get => (double)GetValue(MaxZoomProperty)!; set => SetValue(MaxZoomProperty, value); }

    /// <summary>Gets or sets the smallest permitted zoom percentage.</summary>
    public double MinZoom { get => (double)GetValue(MinZoomProperty)!; set => SetValue(MinZoomProperty, value); }

    /// <summary>Gets or sets the amount by which one zoom step changes the zoom.</summary>
    public double ZoomIncrement { get => (double)GetValue(ZoomIncrementProperty)!; set => SetValue(ZoomIncrementProperty, value); }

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

    /// <summary>Gets or sets a value indicating whether text can be selected.</summary>
    public bool IsSelectionEnabled { get => (bool)GetValue(IsSelectionEnabledProperty)!; set => SetValue(IsSelectionEnabledProperty, value); }

    /// <summary>Gets or sets a value indicating whether the tool bar is visible.</summary>
    public bool IsToolBarVisible { get => (bool)GetValue(IsToolBarVisibleProperty)!; set => SetValue(IsToolBarVisibleProperty, value); }

    /// <summary>Gets or sets the horizontal scroll bar visibility.</summary>
    public ScrollBarVisibility HorizontalScrollBarVisibility
    {
        get => (ScrollBarVisibility)GetValue(HorizontalScrollBarVisibilityProperty)!;
        set => SetValue(HorizontalScrollBarVisibilityProperty, value);
    }

    /// <summary>Gets or sets the vertical scroll bar visibility.</summary>
    public ScrollBarVisibility VerticalScrollBarVisibility
    {
        get => (ScrollBarVisibility)GetValue(VerticalScrollBarVisibilityProperty)!;
        set => SetValue(VerticalScrollBarVisibilityProperty, value);
    }

    /// <summary>Gets a value indicating whether the zoom can increase.</summary>
    public bool CanIncreaseZoom => (bool)GetValue(CanIncreaseZoomProperty)!;

    /// <summary>Gets a value indicating whether the zoom can decrease.</summary>
    public bool CanDecreaseZoom => (bool)GetValue(CanDecreaseZoomProperty)!;

    /// <summary>Gets the text selection, or <see langword="null"/> when there is no document.</summary>
    public TextSelection? Selection => Document is null ? null : _host.Selection;

    /// <summary>Gets the composed text host.</summary>
    internal RichTextBox Host => _host;

    /// <summary>Gets the logical children.</summary>
    protected internal override IEnumerator LogicalChildren => Document is null ? Panel.EmptyLogicalChildren : new object[] { Document }.GetEnumerator();

    /// <summary>Increases the zoom by <see cref="ZoomIncrement"/>.</summary>
    public void IncreaseZoom() => OnIncreaseZoomCommand();

    /// <summary>Decreases the zoom by <see cref="ZoomIncrement"/>.</summary>
    public void DecreaseZoom() => OnDecreaseZoomCommand();

    /// <summary>Shows the find tool bar, or hides it; this is the Find command.</summary>
    public void Find() => OnFindCommand();

    /// <summary>Prints the document; printing is not available on this platform.</summary>
    public void Print() => OnPrintCommand();

    /// <summary>Cancels printing; printing is not available on this platform.</summary>
    public void CancelPrint() => OnCancelPrintCommand();

    /// <inheritdoc/>
    internal override Size MeasureControlContent(Size availableSize)
    {
        if (Template is not null)
        {
            return base.MeasureControlContent(availableSize);
        }

        _host.Measure(availableSize);
        return _host.DesiredSize;
    }

    /// <inheritdoc/>
    internal override Size ArrangeControlContent(Size finalSize)
    {
        if (Template is not null)
        {
            return base.ArrangeControlContent(finalSize);
        }

        _host.Arrange(new(0, 0, finalSize.Width, finalSize.Height));
        return finalSize;
    }

    /// <inheritdoc/>
    protected override AutomationPeer? OnCreateAutomationPeer() => new FlowDocumentScrollViewerAutomationPeer(this);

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

    /// <summary>Handles the Print command; printing is not available on this platform.</summary>
    protected virtual void OnPrintCommand()
    {
    }

    /// <summary>Handles the CancelPrint command; printing is not available on this platform.</summary>
    protected virtual void OnCancelPrintCommand()
    {
    }

    /// <summary>Called when a print job completed.</summary>
    protected virtual void OnPrintCompleted()
    {
    }

    /// <inheritdoc/>
    protected override void OnContextMenuOpening(ContextMenuEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnContextMenuOpening(e);
    }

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

        if (e.Key is Key.OemPlus or Key.Add)
        {
            OnIncreaseZoomCommand();
            e.Handled = true;
        }
        else if (e.Key is Key.OemMinus or Key.Subtract)
        {
            OnDecreaseZoomCommand();
            e.Handled = true;
        }
    }

    /// <inheritdoc/>
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnMouseWheel(e);
        if (e.Handled || (Keyboard.Modifiers & ModifierKeys.Control) == 0)
        {
            return;
        }

        if (e.Delta > 0)
        {
            OnIncreaseZoomCommand();
        }
        else
        {
            OnDecreaseZoomCommand();
        }

        e.Handled = true;
    }

    /// <summary>Gets whether a value is a finite positive double.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True when valid.</returns>
    private static bool IsPositive(object? value) => value is double number && double.IsFinite(number) && number > 0;

    /// <summary>Gets whether a value is an opacity.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True when valid.</returns>
    private static bool IsOpacity(object? value) => value is double opacity && double.IsFinite(opacity) && opacity is >= 0 and <= 1;

    /// <summary>Registers one class command binding.</summary>
    /// <param name="command">The command.</param>
    /// <param name="execute">The action.</param>
    /// <param name="canExecute">The enabled test.</param>
    private static void Bind(RoutedCommand command, Action<FlowDocumentScrollViewer> execute, Func<FlowDocumentScrollViewer, bool> canExecute) =>
        CommandManager.RegisterClassCommandBinding(
            typeof(FlowDocumentScrollViewer),
            new(command, (s, _) => execute((FlowDocumentScrollViewer)s), (s, e) => e.CanExecute = canExecute((FlowDocumentScrollViewer)s)));

    /// <summary>Handles a document change.</summary>
    /// <param name="d">The viewer.</param>
    /// <param name="e">The change.</param>
    private static void OnDocumentPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((FlowDocumentScrollViewer)d).ApplyDocument(e.OldValue as FlowDocument, e.NewValue as FlowDocument);

    /// <summary>Handles a zoom change.</summary>
    /// <param name="d">The viewer.</param>
    /// <param name="e">The change.</param>
    private static void OnZoomPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((FlowDocumentScrollViewer)d).OnZoomChanged();

    /// <summary>Handles a zoom range change.</summary>
    /// <param name="d">The viewer.</param>
    /// <param name="e">The change.</param>
    private static void OnZoomRangePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((FlowDocumentScrollViewer)d).OnZoomRangeChanged();

    /// <summary>Handles a selection enabled change.</summary>
    /// <param name="d">The viewer.</param>
    /// <param name="e">The change.</param>
    private static void OnIsSelectionEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var viewer = (FlowDocumentScrollViewer)d;
        if (e.NewValue is not false)
        {
            return;
        }

        viewer._host.Selection.Select(viewer._host.Selection.Start, viewer._host.Selection.Start);
    }

    /// <summary>Handles a scroll bar visibility change.</summary>
    /// <param name="d">The viewer.</param>
    /// <param name="e">The change.</param>
    private static void OnScrollBarVisibilityChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var viewer = (FlowDocumentScrollViewer)d;
        viewer._host.HorizontalScrollBarVisibility = viewer.HorizontalScrollBarVisibility;
        viewer._host.VerticalScrollBarVisibility = viewer.VerticalScrollBarVisibility;
    }

    /// <summary>Clamps the zoom to the permitted range.</summary>
    /// <param name="zoom">The requested zoom.</param>
    /// <returns>The permitted zoom.</returns>
    private double CoerceZoom(double zoom) => Math.Max(MinZoom, Math.Min(MaxZoom, zoom));

    /// <summary>Moves the document into the composed host.</summary>
    /// <param name="oldDocument">The previous document.</param>
    /// <param name="newDocument">The new document.</param>
    private void ApplyDocument(FlowDocument? oldDocument, FlowDocument? newDocument)
    {
        if (oldDocument is not null)
        {
            RemoveLogicalChild(oldDocument);
        }

        if (newDocument is not null)
        {
            AddLogicalChild(newDocument);
        }

        _host.Document = newDocument?.Clone() ?? new FlowDocument();
        FindController.CloseIfUnavailable();
        InvalidateMeasure();
    }

    /// <summary>Handles a zoom range change.</summary>
    private void OnZoomRangeChanged()
    {
        CoerceValue(MaxZoomProperty);
        CoerceValue(ZoomProperty);
        UpdateCanZoom();
    }

    /// <summary>Handles a zoom change.</summary>
    private void OnZoomChanged()
    {
        var scale = Zoom / Percent;
        _host.LayoutTransform = new ScaleTransform(scale, scale);
        UpdateCanZoom();
        InvalidateMeasure();
    }

    /// <summary>Updates the zoom flags.</summary>
    private void UpdateCanZoom()
    {
        SetValue(CanIncreaseZoomPropertyKey, Zoom < MaxZoom);
        SetValue(CanDecreaseZoomPropertyKey, Zoom > MinZoom);
        CommandManager.InvalidateRequerySuggested();
    }
}

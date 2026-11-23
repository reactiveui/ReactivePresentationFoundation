// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>A control that receives and displays ink strokes.</summary>
/// <remarks>
/// Strokes are collected from the stylus, from touch (a touch contact is a stylus device) and from the mouse. The
/// <see cref="ActiveEditingMode"/> follows <see cref="EditingModeInverted"/> while the stylus is inverted and <see cref="EditingMode"/> otherwise.
/// The <c>DynamicRenderer</c> draws the ink of a stylus while it is collected.
/// </remarks>
[ContentProperty(nameof(Children))]
public partial class InkCanvas : FrameworkElement, IAddChild
{
    /// <summary>Identifies the <see cref="Background"/> dependency property.</summary>
    public static readonly DependencyProperty BackgroundProperty = Panel.BackgroundProperty.AddOwner(
        typeof(InkCanvas),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the attached Top property.</summary>
    public static readonly DependencyProperty TopProperty = DependencyProperty.RegisterAttached(
        "Top",
        typeof(double),
        typeof(InkCanvas),
        new FrameworkPropertyMetadata(double.NaN, OnPositioningChanged),
        IsValidOffset);

    /// <summary>Identifies the attached Bottom property.</summary>
    public static readonly DependencyProperty BottomProperty = DependencyProperty.RegisterAttached(
        "Bottom",
        typeof(double),
        typeof(InkCanvas),
        new FrameworkPropertyMetadata(double.NaN, OnPositioningChanged),
        IsValidOffset);

    /// <summary>Identifies the attached Left property.</summary>
    public static readonly DependencyProperty LeftProperty = DependencyProperty.RegisterAttached(
        "Left",
        typeof(double),
        typeof(InkCanvas),
        new FrameworkPropertyMetadata(double.NaN, OnPositioningChanged),
        IsValidOffset);

    /// <summary>Identifies the attached Right property.</summary>
    public static readonly DependencyProperty RightProperty = DependencyProperty.RegisterAttached(
        "Right",
        typeof(double),
        typeof(InkCanvas),
        new FrameworkPropertyMetadata(double.NaN, OnPositioningChanged),
        IsValidOffset);

    /// <summary>Identifies the <see cref="Strokes"/> dependency property.</summary>
    public static readonly DependencyProperty StrokesProperty = InkPresenter.StrokesProperty.AddOwner(
        typeof(InkCanvas),
        new FrameworkPropertyMetadata(null, OnStrokesChanged));

    /// <summary>Identifies the <see cref="DefaultDrawingAttributes"/> dependency property.</summary>
    public static readonly DependencyProperty DefaultDrawingAttributesProperty = DependencyProperty.Register(
        nameof(DefaultDrawingAttributes),
        typeof(DrawingAttributes),
        typeof(InkCanvas),
        new FrameworkPropertyMetadata(null, OnDefaultDrawingAttributesChanged));

    /// <summary>Identifies the <see cref="EditingMode"/> dependency property.</summary>
    public static readonly DependencyProperty EditingModeProperty = DependencyProperty.Register(
        nameof(EditingMode),
        typeof(InkCanvasEditingMode),
        typeof(InkCanvas),
        new FrameworkPropertyMetadata(InkCanvasEditingMode.Ink, OnEditingModeChanged),
        IsValidEditingMode);

    /// <summary>Identifies the <see cref="EditingModeInverted"/> dependency property.</summary>
    public static readonly DependencyProperty EditingModeInvertedProperty = DependencyProperty.Register(
        nameof(EditingModeInverted),
        typeof(InkCanvasEditingMode),
        typeof(InkCanvas),
        new FrameworkPropertyMetadata(InkCanvasEditingMode.EraseByStroke, OnEditingModeInvertedChanged),
        IsValidEditingMode);

    /// <summary>Identifies the <see cref="ActiveEditingMode"/> dependency property.</summary>
    public static readonly DependencyProperty ActiveEditingModeProperty;

    /// <summary>Identifies the <see cref="StrokeCollected"/> routed event.</summary>
    public static readonly RoutedEvent StrokeCollectedEvent = EventManager.RegisterRoutedEvent(
        nameof(StrokeCollected),
        RoutingStrategy.Bubble,
        typeof(InkCanvasStrokeCollectedEventHandler),
        typeof(InkCanvas));

    /// <summary>Identifies the <see cref="Gesture"/> routed event.</summary>
    public static readonly RoutedEvent GestureEvent = EventManager.RegisterRoutedEvent(
        nameof(Gesture),
        RoutingStrategy.Bubble,
        typeof(InkCanvasGestureEventHandler),
        typeof(InkCanvas));

    /// <summary>Identifies the <see cref="ActiveEditingModeChanged"/> routed event.</summary>
    public static readonly RoutedEvent ActiveEditingModeChangedEvent = EventManager.RegisterRoutedEvent(
        nameof(ActiveEditingModeChanged),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(InkCanvas));

    /// <summary>Identifies the <see cref="EditingModeChanged"/> routed event.</summary>
    public static readonly RoutedEvent EditingModeChangedEvent = EventManager.RegisterRoutedEvent(
        nameof(EditingModeChanged),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(InkCanvas));

    /// <summary>Identifies the <see cref="EditingModeInvertedChanged"/> routed event.</summary>
    public static readonly RoutedEvent EditingModeInvertedChangedEvent = EventManager.RegisterRoutedEvent(
        nameof(EditingModeInvertedChanged),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(InkCanvas));

    /// <summary>Identifies the <see cref="StrokeErased"/> routed event.</summary>
    public static readonly RoutedEvent StrokeErasedEvent = EventManager.RegisterRoutedEvent(
        nameof(StrokeErased),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(InkCanvas));

    /// <summary>The default eraser width and height.</summary>
    private const double DefaultEraserSize = 8;

    /// <summary>Identifies the read-only <see cref="ActiveEditingMode"/> dependency property.</summary>
    private static readonly DependencyPropertyKey ActiveEditingModePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ActiveEditingMode),
        typeof(InkCanvasEditingMode),
        typeof(InkCanvas),
        new FrameworkPropertyMetadata(InkCanvasEditingMode.Ink, OnActiveEditingModeChanged));

    /// <summary>The surface that hosts the child elements.</summary>
    private readonly InkCanvasInnerCanvas _innerCanvas;

    /// <summary>The presenter that draws the strokes.</summary>
    private readonly InkPresenter _inkPresenter;

    /// <summary>The visual that previews the stroke being collected by the mouse and the dots of the lasso.</summary>
    private readonly DrawingVisual _previewVisual = new();

    /// <summary>The strokes that are currently selected.</summary>
    private readonly StrokeCollection _selectedStrokes = [];

    /// <summary>The elements that are currently selected.</summary>
    private readonly List<UIElement> _selectedElements = [];

    /// <summary>Copies to and pastes from the clipboard.</summary>
    private readonly InkCanvasClipboard _clipboard = new();

    /// <summary>Decides which device edits the canvas and follows the inverted tip.</summary>
    private readonly InkCanvasEditingCoordinator _editingCoordinator;

    /// <summary>The decorator that hosts the presenter and the adorner layer, which is the only visual child.</summary>
    private AdornerDecorator? _localAdornerDecorator;

    /// <summary>The adorner that draws the selection.</summary>
    private InkCanvasSelectionAdorner? _selectionAdorner;

    /// <summary>The adorner that draws the frame while the selection is moved or resized.</summary>
    private InkCanvasFeedbackAdorner? _feedbackAdorner;

    /// <summary>The strokes that the lasso encloses while it is drawn, which are drawn as selected but are not selected yet.</summary>
    private StrokeCollection? _dynamicallySelectedStrokes;

    /// <summary>The recognizer used for gestures.</summary>
    private GestureRecognizer? _gestureRecognizer;

    /// <summary>The shape of the eraser.</summary>
    private StylusShape _eraserShape = new RectangleStylusShape(DefaultEraserSize, DefaultEraserSize);

    /// <summary>The stylus point description new strokes are created with.</summary>
    private StylusPointDescription _defaultStylusPointDescription = new();

    /// <summary>The active pointer interaction, if any.</summary>
    private InkCanvasPointerSession? _session;

    /// <summary>Whether the application supplies the cursor.</summary>
    private bool _useCustomCursor;

    /// <summary>Whether selected content can be moved.</summary>
    private bool _moveEnabled = true;

    /// <summary>Whether selected content can be resized.</summary>
    private bool _resizeEnabled = true;

    /// <summary>Initializes static members of the <see cref="InkCanvas"/> class.</summary>
    static InkCanvas()
    {
        ActiveEditingModeProperty = ActiveEditingModePropertyKey.DependencyProperty;
        OverrideInheritedMetadata();
        RegisterCommands();
        EventManager.RegisterClassHandler(typeof(InkCanvas), Stylus.StylusDownEvent, new StylusDownEventHandler(OnDeviceDown));
        EventManager.RegisterClassHandler(typeof(InkCanvas), Mouse.MouseDownEvent, new MouseButtonEventHandler(OnDeviceDown));
        EventManager.RegisterClassHandler(typeof(InkCanvas), Stylus.StylusUpEvent, new StylusEventHandler(OnDeviceUp));
        EventManager.RegisterClassHandler(typeof(InkCanvas), Mouse.MouseUpEvent, new MouseButtonEventHandler(OnDeviceUp));
        EventManager.RegisterClassHandler(typeof(InkCanvas), Mouse.QueryCursorEvent, new QueryCursorEventHandler(OnQueryCursorClassHandler), true);
    }

    /// <summary>Initializes a new instance of the <see cref="InkCanvas"/> class.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2403", Justification = "The hosted canvas needs its owner as logical parent, as in WPF.")]
    public InkCanvas()
    {
        _innerCanvas = new(this);
        _inkPresenter = new();
        _ = _innerCanvas.SetBinding(Panel.BackgroundProperty, new Binding { Path = new(BackgroundProperty), Mode = BindingMode.OneWay, Source = this });
        SetValue(StrokesProperty, new StrokeCollection());
        SetValue(DefaultDrawingAttributesProperty, new DrawingAttributes());
        _dynamicRenderer = new() { Enabled = false };
        StylusPlugIns.Add(_dynamicRenderer);
        _editingCoordinator = new(this);
        _editingCoordinator.UpdateActiveEditingState();
        ApplyDynamicRendererMode(ActiveEditingMode);
        UpdateDynamicRenderer();
    }

    /// <summary>Gets or sets the brush used to paint the background.</summary>
    public Brush? Background { get => (Brush?)GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }

    /// <summary>Gets or sets the strokes displayed by the control.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2305", Justification = "Preserves the canonical WPF settable dependency property.")]
    public StrokeCollection Strokes
    {
        get => (StrokeCollection)GetValue(StrokesProperty)!;
        set => SetValue(StrokesProperty, value);
    }

    /// <summary>Gets a value indicating whether a gesture recognizer is available.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsGestureRecognizerAvailable => (_gestureRecognizer ??= new GestureRecognizer()).IsRecognizerAvailable;

    /// <summary>Gets the collection of child elements hosted by the canvas.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public UIElementCollection Children => _innerCanvas.Children;

    /// <summary>Gets or sets the attributes new strokes are created with.</summary>
    public DrawingAttributes DefaultDrawingAttributes
    {
        get => (DrawingAttributes)GetValue(DefaultDrawingAttributesProperty)!;
        set => SetValue(DefaultDrawingAttributesProperty, value);
    }

    /// <summary>Gets or sets the shape of the eraser.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public StylusShape EraserShape
    {
        get
        {
            VerifyAccess();
            return _eraserShape;
        }

        set
        {
            VerifyAccess();
            ArgumentNullException.ThrowIfNull(value);
            _eraserShape = value;
            UpdateCursor();
        }
    }

    /// <summary>Gets the mode that is currently in effect.</summary>
    public InkCanvasEditingMode ActiveEditingMode => (InkCanvasEditingMode)GetValue(ActiveEditingModeProperty)!;

    /// <summary>Gets or sets the mode used with the normal pointer tip.</summary>
    public InkCanvasEditingMode EditingMode
    {
        get => (InkCanvasEditingMode)GetValue(EditingModeProperty)!;
        set => SetValue(EditingModeProperty, value);
    }

    /// <summary>Gets or sets the mode used with the inverted pointer tip.</summary>
    public InkCanvasEditingMode EditingModeInverted
    {
        get => (InkCanvasEditingMode)GetValue(EditingModeInvertedProperty)!;
        set => SetValue(EditingModeInvertedProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the application supplies the cursor.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool UseCustomCursor
    {
        get
        {
            VerifyAccess();
            return _useCustomCursor;
        }

        set
        {
            VerifyAccess();
            if (_useCustomCursor == value)
            {
                return;
            }

            _useCustomCursor = value;
            UpdateCursor();
        }
    }

    /// <summary>Gets or sets a value indicating whether selected content can be moved.</summary>
    public bool MoveEnabled
    {
        get
        {
            VerifyAccess();
            return _moveEnabled;
        }

        set
        {
            VerifyAccess();
            _moveEnabled = value;
        }
    }

    /// <summary>Gets or sets a value indicating whether selected content can be resized.</summary>
    public bool ResizeEnabled
    {
        get
        {
            VerifyAccess();
            return _resizeEnabled;
        }

        set
        {
            VerifyAccess();
            _resizeEnabled = value;
        }
    }

    /// <summary>Gets or sets the stylus point description new strokes are created with.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public StylusPointDescription DefaultStylusPointDescription
    {
        get
        {
            VerifyAccess();
            return _defaultStylusPointDescription;
        }

        set
        {
            VerifyAccess();
            ArgumentNullException.ThrowIfNull(value);
            _defaultStylusPointDescription = value;
        }
    }

    /// <summary>Gets or sets the clipboard formats tried when pasting.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IEnumerable<InkCanvasClipboardFormat> PreferredPasteFormats
    {
        get
        {
            VerifyAccess();
            return _clipboard.GetPreferredFormats();
        }

        set
        {
            VerifyAccess();
            _clipboard.SetPreferredFormats(value);
        }
    }

    /// <summary>Gets the canvas that hosts the child elements.</summary>
    internal InkCanvasInnerCanvas InnerCanvas => _innerCanvas;

    /// <summary>Gets the number of selected strokes.</summary>
    internal int SelectedStrokeCount => _selectedStrokes.Count;

    /// <summary>Gets the adorner that draws the selection, which is created with the first use.</summary>
    internal InkCanvasSelectionAdorner SelectionAdorner
    {
        get
        {
            if (_selectionAdorner is null)
            {
                _selectionAdorner = new(_innerCanvas);
                UpdateSelectionAdornerVisibility();
            }

            return _selectionAdorner;
        }
    }

    /// <summary>Gets the adorner that draws the frame while the selection is moved or resized, which is created with the first use.</summary>
    internal InkCanvasFeedbackAdorner FeedbackAdorner
    {
        get
        {
            VerifyAccess();
            return _feedbackAdorner ??= new(this);
        }
    }

    /// <summary>Gets the logical children, which are the hosted elements.</summary>
    protected internal override IEnumerator LogicalChildren =>
        _innerCanvas.InternalChildren.Count > 0 ? _innerCanvas.InternalChildren.GetEnumerator() : Panel.EmptyLogicalChildren;

    /// <summary>Gets the number of visual children.</summary>
    protected override int VisualChildrenCount => _localAdornerDecorator is null ? 0 : 1;

    /// <summary>Gets the presenter that draws the strokes.</summary>
    protected InkPresenter InkPresenter
    {
        get
        {
            VerifyAccess();
            return _inkPresenter;
        }
    }

    /// <summary>Gets the value of the attached Top property.</summary>
    /// <param name="element">The element to read.</param>
    /// <returns>The top offset.</returns>
    public static double GetTop(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(TopProperty)!;
    }

    /// <summary>Sets the value of the attached Top property.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="length">The top offset.</param>
    public static void SetTop(UIElement element, double length)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(TopProperty, length);
    }

    /// <summary>Gets the value of the attached Bottom property.</summary>
    /// <param name="element">The element to read.</param>
    /// <returns>The bottom offset.</returns>
    public static double GetBottom(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(BottomProperty)!;
    }

    /// <summary>Sets the value of the attached Bottom property.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="length">The bottom offset.</param>
    public static void SetBottom(UIElement element, double length)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(BottomProperty, length);
    }

    /// <summary>Gets the value of the attached Left property.</summary>
    /// <param name="element">The element to read.</param>
    /// <returns>The left offset.</returns>
    public static double GetLeft(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(LeftProperty)!;
    }

    /// <summary>Sets the value of the attached Left property.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="length">The left offset.</param>
    public static void SetLeft(UIElement element, double length)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(LeftProperty, length);
    }

    /// <summary>Gets the value of the attached Right property.</summary>
    /// <param name="element">The element to read.</param>
    /// <returns>The right offset.</returns>
    public static double GetRight(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(RightProperty)!;
    }

    /// <summary>Sets the value of the attached Right property.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="length">The right offset.</param>
    public static void SetRight(UIElement element, double length)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(RightProperty, length);
    }

    /// <summary>Gets the application gestures the recognizer is enabled for.</summary>
    /// <returns>The enabled gestures.</returns>
    public ReadOnlyCollection<ApplicationGesture> GetEnabledGestures() => (_gestureRecognizer ??= new GestureRecognizer()).GetEnabledGestures();

    /// <summary>Sets the application gestures the recognizer is enabled for.</summary>
    /// <param name="applicationGestures">The gestures to enable.</param>
    public void SetEnabledGestures(IEnumerable<ApplicationGesture> applicationGestures) =>
        (_gestureRecognizer ??= new GestureRecognizer()).SetEnabledGestures(applicationGestures);

    /// <summary>Builds the tree of the canvas: the adorner decorator, the presenter, the inner canvas and the adorner layer with the selection adorner.</summary>
    /// <returns><see langword="true"/> when this call built the tree.</returns>
    internal override bool ApplyTemplateCore()
    {
        if (_localAdornerDecorator is not null)
        {
            return false;
        }

        _localAdornerDecorator = new();
        AddVisualChild(_localAdornerDecorator);
        _localAdornerDecorator.Child = _inkPresenter;
        _inkPresenter.Child = _innerCanvas;
        _localAdornerDecorator.AdornerLayer.Add(SelectionAdorner);
        return true;
    }

    /// <inheritdoc/>
    void IAddChild.AddChild(object value) => ((IAddChild)_innerCanvas).AddChild(value);

    /// <inheritdoc/>
    void IAddChild.AddText(string text) => ((IAddChild)_innerCanvas).AddText(text);

    /// <summary>Gets the visual child at the given index.</summary>
    /// <param name="index">The zero-based index.</param>
    /// <returns>The child visual.</returns>
    protected override Visual GetVisualChild(int index) =>
        _localAdornerDecorator is null || index != 0 ? throw new ArgumentOutOfRangeException(nameof(index)) : _localAdornerDecorator;

    /// <summary>Measures the decorator that hosts the presenter and the adorner layer.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The desired size.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        _ = ApplyTemplate();
        _localAdornerDecorator!.Measure(availableSize);
        return _localAdornerDecorator.DesiredSize;
    }

    /// <summary>Arranges the decorator to fill the control.</summary>
    /// <param name="finalSize">The final size.</param>
    /// <returns>The size that was used.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        _ = ApplyTemplate();
        _localAdornerDecorator!.Arrange(new(default, finalSize));
        return finalSize;
    }

    /// <summary>Hit tests the whole area of the control, even where the background is empty.</summary>
    /// <param name="hitTestParameters">The hit test parameters.</param>
    /// <returns>The hit test result, or <see langword="null"/> outside of the control.</returns>
    protected override HitTestResult? HitTestCore(PointHitTestParameters hitTestParameters)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(hitTestParameters);
        return new Rect(default, RenderSize).Contains(hitTestParameters.HitPoint)
            ? new PointHitTestResult(this, hitTestParameters.HitPoint)
            : null;
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new InkCanvasAutomationPeer(this);

    /// <summary>Determines whether an attached offset is finite or not a number.</summary>
    /// <param name="value">The value to check.</param>
    /// <returns><see langword="true"/> when valid.</returns>
    private static bool IsValidOffset(object? value) => value is double offset && (double.IsNaN(offset) || double.IsFinite(offset));

    /// <summary>Determines whether an editing mode is defined.</summary>
    /// <param name="value">The value to check.</param>
    /// <returns><see langword="true"/> when defined.</returns>
    private static bool IsValidEditingMode(object? value) => value is InkCanvasEditingMode mode && Enum.IsDefined(mode);

    /// <summary>Invalidates the layout of the host when an attached offset changes.</summary>
    /// <param name="d">The element whose offset changed.</param>
    /// <param name="e">The change data.</param>
    private static void OnPositioningChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement { ParentVisual: InkCanvasInnerCanvas parent })
        {
            return;
        }

        if (e.Property == LeftProperty || e.Property == TopProperty)
        {
            parent.InvalidateMeasure();
            return;
        }

        parent.InvalidateArrange();
    }

    /// <summary>Re-targets the presenter and raises the replaced event when the strokes are replaced.</summary>
    /// <param name="d">The ink canvas.</param>
    /// <param name="e">The change data.</param>
    private static void OnStrokesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var canvas = (InkCanvas)d;
        var oldStrokes = e.OldValue as StrokeCollection;
        if (e.NewValue is not StrokeCollection newStrokes)
        {
            throw new ArgumentNullException(nameof(e), "The strokes cannot be null.");
        }

        if (oldStrokes is not null)
        {
            oldStrokes.StrokesChanged -= canvas.OnStrokesCollectionChanged;
        }

        newStrokes.StrokesChanged += canvas.OnStrokesCollectionChanged;
        canvas._inkPresenter.Strokes = newStrokes;
        canvas.ClearSelectedStrokesSilently();
        if (oldStrokes is null)
        {
            return;
        }

        canvas.OnStrokesReplaced(new(newStrokes, oldStrokes));
    }

    /// <summary>Raises the replaced event when the default drawing attributes are replaced.</summary>
    /// <param name="d">The ink canvas.</param>
    /// <param name="e">The change data.</param>
    private static void OnDefaultDrawingAttributesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is not DrawingAttributes newValue)
        {
            throw new ArgumentNullException(nameof(e), "The default drawing attributes cannot be null.");
        }

        var canvas = (InkCanvas)d;
        newValue.AttributeChanged += canvas.OnDefaultAttributeChanged;
        canvas.UpdateDynamicRenderer(newValue);
        canvas.UpdateCursor();
        if (e.OldValue is not DrawingAttributes oldValue)
        {
            return;
        }

        oldValue.AttributeChanged -= canvas.OnDefaultAttributeChanged;
        canvas.OnDefaultDrawingAttributesReplaced(new(newValue, oldValue));
    }

    /// <summary>Applies a changed editing mode.</summary>
    /// <param name="d">The ink canvas.</param>
    /// <param name="e">The change data.</param>
    private static void OnEditingModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var canvas = (InkCanvas)d;
        canvas._editingCoordinator.UpdateEditingState(false);
        canvas.OnEditingModeChanged(new(EditingModeChangedEvent, canvas));
    }

    /// <summary>Raises the inverted editing mode changed event.</summary>
    /// <param name="d">The ink canvas.</param>
    /// <param name="e">The change data.</param>
    private static void OnEditingModeInvertedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var canvas = (InkCanvas)d;
        canvas._editingCoordinator.UpdateEditingState(true);
        canvas.OnEditingModeInvertedChanged(new(EditingModeInvertedChangedEvent, canvas));
    }

    /// <summary>Ends interactions that no longer apply and raises the active mode changed event.</summary>
    /// <param name="d">The ink canvas.</param>
    /// <param name="e">The change data.</param>
    private static void OnActiveEditingModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var canvas = (InkCanvas)d;
        canvas.SwitchSessionTo((InkCanvasEditingMode)e.NewValue!);
        if ((InkCanvasEditingMode)e.NewValue! != InkCanvasEditingMode.Select)
        {
            canvas.ClearSelectionSilently();
        }

        canvas.ApplyDynamicRendererMode((InkCanvasEditingMode)e.NewValue!);
        canvas.UpdateSelectionAdornerVisibility();
        canvas.UpdateSelectionAdorner();

        canvas.OnActiveEditingModeChanged(new(ActiveEditingModeChangedEvent, canvas));
    }

    /// <summary>Asks for the pen cursor to be queried again when the default drawing attributes change.</summary>
    /// <param name="sender">The drawing attributes.</param>
    /// <param name="e">The change data.</param>
    private void OnDefaultAttributeChanged(object sender, PropertyDataChangedEventArgs e) => UpdateCursor();

    /// <summary>Drops selected strokes that are no longer part of the strokes and redraws.</summary>
    /// <param name="sender">The strokes.</param>
    /// <param name="e">The change data.</param>
    private void OnStrokesCollectionChanged(object sender, StrokeCollectionChangedEventArgs e)
    {
        if (e.Removed.Count == 0 || _selectedStrokes.Count == 0)
        {
            return;
        }

        foreach (var stroke in e.Removed)
        {
            if (_selectedStrokes.Remove(stroke))
            {
                stroke.IsSelected = false;
            }
        }

        RefreshOverlay();
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Media.Animation;
using RPF.Presentation.Automation;

namespace System.Windows;

/// <summary>Provides u i element behavior.</summary>
[Markup.UidProperty("Uid")]
public partial class UIElement : Media.Visual, IInputElement, IAnimatable
{
    /// <summary>Identifies whether this element can be a drag-and-drop target.</summary>
#nullable disable annotations
    public static readonly DependencyProperty AllowDropProperty = DependencyProperty.Register(
        nameof(AllowDrop),
        typeof(bool),
        typeof(UIElement),
        new(false));
#nullable restore annotations

    /// <summary>Identifies the persisted localization identifier.</summary>
#nullable disable annotations
    public static readonly DependencyProperty UidProperty = DependencyProperty.Register(
        nameof(Uid),
        typeof(string),
        typeof(UIElement),
        new UIPropertyMetadata(string.Empty));
#nullable restore annotations

    /// <summary>Identifies whether this element is rendered and reserves layout space.</summary>
    public static readonly DependencyProperty VisibilityProperty = DependencyProperty.Register(
        nameof(Visibility),
        typeof(Visibility),
        typeof(UIElement),
        new(Visibility.Visible, static (owner, args) => ((UIElement)owner).UpdateVisibility((Visibility)args.OldValue!, (Visibility)args.NewValue!)),
        static value => value is Visibility.Visible or Visibility.Hidden or Visibility.Collapsed);

    /// <summary>Identifies the opacity applied to this element and its descendants.</summary>
    public static readonly DependencyProperty OpacityProperty = DependencyProperty.Register(
        nameof(Opacity),
        typeof(double),
        typeof(UIElement),
        new UIPropertyMetadata(1.0, static (owner, _) => ((UIElement)owner).InvalidateVisualResource()));

    /// <summary>Identifies the cache policy applied to this element and its descendants.</summary>
    public static readonly DependencyProperty CacheModeProperty = DependencyProperty.Register(
        nameof(CacheMode),
        typeof(Media.CacheMode),
        typeof(UIElement),
        new UIPropertyMetadata(null, static (owner, _) => ((UIElement)owner).PushCacheMode()));

    /// <summary>Identifies bubbling wheel input.</summary>
#nullable disable annotations
    public static readonly RoutedEvent MouseWheelEvent = Input.Mouse.MouseWheelEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies tunneling wheel input.</summary>
    public static readonly RoutedEvent PreviewMouseWheelEvent = Input.Mouse.PreviewMouseWheelEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies a keyboard press.</summary>
    public static readonly RoutedEvent KeyDownEvent = Input.Keyboard.KeyDownEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies a keyboard release.</summary>
    public static readonly RoutedEvent KeyUpEvent = Input.Keyboard.KeyUpEvent.AddOwner(typeof(UIElement));
#nullable restore annotations

    /// <summary>Identifies committed Unicode text.</summary>
    public static readonly RoutedEvent TextInputEvent = new(nameof(TextInput));

    /// <summary>Identifies acquired keyboard focus.</summary>
    public static readonly RoutedEvent GotKeyboardFocusEvent = Input.Keyboard.GotKeyboardFocusEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies lost keyboard focus.</summary>
    public static readonly RoutedEvent LostKeyboardFocusEvent = Input.Keyboard.LostKeyboardFocusEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies acquired logical focus.</summary>
    public static readonly RoutedEvent GotFocusEvent = Input.FocusManager.GotFocusEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies lost logical focus.</summary>
    public static readonly RoutedEvent LostFocusEvent = Input.FocusManager.LostFocusEvent.AddOwner(typeof(UIElement));

    /// <summary>Identifies the keyboard focus state.</summary>
#nullable disable annotations
    public static readonly DependencyProperty IsKeyboardFocusedProperty;
#nullable restore annotations

    /// <summary>Identifies the read-only logical focus state.</summary>
#nullable disable annotations
    public static readonly DependencyProperty IsFocusedProperty;
#nullable restore annotations

    /// <summary>Identifies whether the element accepts interaction.</summary>
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.Register(
        nameof(IsEnabled),
        typeof(bool),
        typeof(UIElement),
        new UIPropertyMetadata(true, OnIsEnabledChanged, static (owner, value) => CoerceEnabledConstraint(owner, value)));

    /// <summary>Identifies whether the element accepts keyboard focus.</summary>
    public static readonly DependencyProperty FocusableProperty = DependencyProperty.Register(
        nameof(Focusable),
        typeof(bool),
        typeof(UIElement),
        new UIPropertyMetadata(false, OnFocusableChanged));

    /// <summary>Authorizes the keyboard manager to publish keyboard focus.</summary>
    internal static readonly DependencyPropertyKey IsKeyboardFocusedPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsKeyboardFocused),
        typeof(bool),
        typeof(UIElement),
        new(false, IsKeyboardFocused_Changed));

    /// <summary>Authorizes the focus manager to publish logical focus.</summary>
    internal static readonly DependencyPropertyKey IsFocusedPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsFocused),
        typeof(bool),
        typeof(UIElement),
        new(false));

    /// <summary>Caches invocation callbacks for additional routed-event delegate types.</summary>
    private static readonly Collections.Concurrent.ConcurrentDictionary<Type, Action<Delegate, object, RoutedEventArgs>> DelegateInvokers = new();

    /// <summary>Stores the handlers.</summary>
    private readonly Dictionary<RoutedEvent, List<RoutedEventHandlerRegistration>> _handlers = [];

    /// <summary>Stores typed delegate identities and their registration adapters.</summary>
    private readonly Dictionary<RoutedEvent, List<TypedHandlerRegistration>> _typedHandlers = [];

    /// <summary>Stores the constraint from the last measurement.</summary>
    private Size _previousAvailableSize;

    /// <summary>Stores the rectangle from the last arrangement.</summary>
    private Rect _previousFinalRect;

    /// <summary>Tracks whether a measurement has been attempted.</summary>
    private bool _hasMeasured;

    /// <summary>Retains native visibility reads without invoking layout resource lookups.</summary>
    private Visibility _visibilityCache;

    /// <summary>Tracks whether arrangement has been attempted independently of initial clean flags.</summary>
    private bool _hasArranged;

    /// <summary>Tracks an explicit render-size publication during the active arrange callback.</summary>
    private bool _renderSizeAssignedDuringArrange;

    /// <summary>Tracks an active measurement.</summary>
    private bool _measuring;

    /// <summary>Tracks an active arrangement.</summary>
    private bool _arranging;

    /// <summary>Tracks mutations during measurement.</summary>
    private int _measureVersion;

    /// <summary>Tracks mutations during arrangement.</summary>
    private int _arrangeVersion;

    /// <summary>The last complete OnRender command stream, retaining live resource identities.</summary>
    private Media.DrawCommand[] _renderCommands = [];

    /// <summary>The local invalidation generation.</summary>
    private long _renderVersion;

    /// <summary>The generation represented by the retained command stream.</summary>
    private long _recordedRenderVersion = -1;

    /// <summary>Prevents recursive callbacks from publishing incomplete rendering.</summary>
    private bool _recordingRender;

    /// <summary>Initializes shared read-only property identities.</summary>
    static UIElement()
    {
        RegisterRenderHintMetadata();
        IsKeyboardFocusedProperty = IsKeyboardFocusedPropertyKey.DependencyProperty;
        IsFocusedProperty = IsFocusedPropertyKey.DependencyProperty;
        IsVisibleProperty = IsVisiblePropertyKey.DependencyProperty;
        IsKeyboardFocusWithinProperty = IsKeyboardFocusWithinPropertyKey.DependencyProperty;
        IsMouseOverProperty = IsMouseOverPropertyKey.DependencyProperty;
        IsMouseDirectlyOverProperty = IsMouseDirectlyOverPropertyKey.DependencyProperty;
        IsMouseCapturedProperty = IsMouseCapturedPropertyKey.DependencyProperty;
        IsMouseCaptureWithinProperty = IsMouseCaptureWithinPropertyKey.DependencyProperty;
        PreviewTextInputEvent = Input.TextCompositionManager.PreviewTextInputEvent.AddOwner(typeof(UIElement));
        IsStylusDirectlyOverPropertyKey = DependencyProperty.RegisterReadOnly(nameof(IsStylusDirectlyOver), typeof(bool), typeof(UIElement), new(false, IsStylusDirectlyOver_Changed));
        IsStylusDirectlyOverProperty = IsStylusDirectlyOverPropertyKey.DependencyProperty;
        IsStylusCapturedPropertyKey = DependencyProperty.RegisterReadOnly(nameof(IsStylusCaptured), typeof(bool), typeof(UIElement), new(false, IsStylusCaptured_Changed));
        IsStylusCapturedProperty = IsStylusCapturedPropertyKey.DependencyProperty;
        IsStylusCaptureWithinPropertyKey = DependencyProperty.RegisterReadOnly(nameof(IsStylusCaptureWithin), typeof(bool), typeof(UIElement), new(false, IsStylusCaptureWithin_Changed));
        IsStylusCaptureWithinProperty = IsStylusCaptureWithinPropertyKey.DependencyProperty;
        IsStylusOverPropertyKey = DependencyProperty.RegisterReadOnly(nameof(IsStylusOver), typeof(bool), typeof(UIElement), new(false));
        IsStylusOverProperty = IsStylusOverPropertyKey.DependencyProperty;
        AreAnyTouchesDirectlyOverPropertyKey = DependencyProperty.RegisterReadOnly(nameof(AreAnyTouchesDirectlyOver), typeof(bool), typeof(UIElement), new(false));
        AreAnyTouchesDirectlyOverProperty = AreAnyTouchesDirectlyOverPropertyKey.DependencyProperty;
        AreAnyTouchesOverPropertyKey = DependencyProperty.RegisterReadOnly(nameof(AreAnyTouchesOver), typeof(bool), typeof(UIElement), new(false));
        AreAnyTouchesOverProperty = AreAnyTouchesOverPropertyKey.DependencyProperty;
        AreAnyTouchesCapturedPropertyKey = DependencyProperty.RegisterReadOnly(nameof(AreAnyTouchesCaptured), typeof(bool), typeof(UIElement), new(false));
        AreAnyTouchesCapturedProperty = AreAnyTouchesCapturedPropertyKey.DependencyProperty;
        AreAnyTouchesCapturedWithinPropertyKey = DependencyProperty.RegisterReadOnly(nameof(AreAnyTouchesCapturedWithin), typeof(bool), typeof(UIElement), new(false));
        AreAnyTouchesCapturedWithinProperty = AreAnyTouchesCapturedWithinPropertyKey.DependencyProperty;
        RegisterStylusTouchClassHandlers();
        RegisterManipulationClassHandlers();
    }

    /// <summary>Initializes a new instance of the <see cref="UIElement"/> class.</summary>
    public UIElement() => _visibilityCache = (Visibility)VisibilityProperty.GetMetadata(GetType()).DefaultValue!;

    /// <summary>Gets whether the desired size matches the current layout state.</summary>
    public bool IsMeasureValid { get; private set; } = true;

    /// <summary>Gets whether the render size matches the current layout state.</summary>
    public bool IsArrangeValid { get; private set; } = true;

    /// <summary>Gets or sets whether this element can be a drag-and-drop target.</summary>
    public bool AllowDrop { get => (bool)GetValue(AllowDropProperty)!; set => SetValue(AllowDropProperty, value); }

    /// <summary>Gets or sets the persisted localization identifier.</summary>
#nullable disable annotations
    public string Uid { get => (string)GetValue(UidProperty)!; set => SetValue(UidProperty, value); }
#nullable restore annotations

    /// <summary>Gets or sets the opacity applied to this element and its descendants.</summary>
    [Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
    public double Opacity { get => (double)GetValue(OpacityProperty)!; set => SetValue(OpacityProperty, value); }

    /// <summary>Gets or sets the cache policy applied to this element and its descendants.</summary>
#nullable disable annotations
    public Media.CacheMode CacheMode { get => (Media.CacheMode)GetValue(CacheModeProperty); set => SetValue(CacheModeProperty, value); }
#nullable restore annotations

    /// <summary>Gets or sets whether this element accepts keyboard focus.</summary>
    public bool Focusable { get => (bool?)GetValue(FocusableProperty) ?? false; set => SetValue(FocusableProperty, value); }

    /// <summary>Gets or sets whether the element renders and reserves layout space.</summary>
    [Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
    public Visibility Visibility { get => _visibilityCache; set => SetValue(VisibilityProperty, value); }

    /// <summary>Gets whether this element has keyboard focus.</summary>
    public bool IsKeyboardFocused => ReferenceEquals(Input.Keyboard.FocusedElement, this);

    /// <summary>Gets whether this element is the remembered target of a logical focus scope.</summary>
    public bool IsFocused => (bool)GetValue(IsFocusedProperty)!;

    /// <summary>Gets or sets whether this element accepts interaction.</summary>
    public bool IsEnabled { get => (bool)GetValue(IsEnabledProperty)!; set => SetValue(IsEnabledProperty, value); }

    /// <summary>Gets the desired size.</summary>
    public Size DesiredSize
    {
        get => _visibilityCache == Visibility.Collapsed ? default : field;
        protected set;
    }

    /// <summary>Gets or sets the render size.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Size RenderSize
    {
        get => _visibilityCache == Visibility.Collapsed ? default : field;
        set
        {
            VerifyAccess();
            if (_arranging)
            {
                _renderSizeAssignedDuringArrange = true;
            }

            if (field.Equals(value))
            {
                return;
            }

            field = value;
            InvalidateRenderOnly();
        }
    }

    /// <summary>Gets the last completed local recording without invoking the render callback.</summary>
    internal IReadOnlyList<Media.DrawCommand> RetainedDrawingCommands => _renderCommands;

    /// <summary>Gets whether this element is connected directly to a presentation source.</summary>
    internal virtual bool IsPresentationRoot => false;

    /// <summary>Gets whether a point inside the bounds of this element, which no child takes, hits the element itself; a layer that only holds other elements does not.</summary>
    internal virtual bool HitsOwnBounds => true;

    /// <summary>Gets whether this element is effectively considered to have keyboard focus.</summary>
    protected internal virtual bool HasEffectiveKeyboardFocus => IsKeyboardFocused;

    /// <summary>Requests keyboard focus.</summary>
    /// <returns>Whether focus was acquired.</returns>
    public bool Focus()
    {
        var focused = Input.Keyboard.Focus(this, out var accepted);
        if (ReferenceEquals(focused, this))
        {
            return true;
        }

        if (accepted)
        {
            return false;
        }

        Input.FocusManager.RememberUnacquiredFocus(this);
        return false;
    }

    /// <summary>Attempts to move keyboard focus in the requested direction.</summary>
    /// <param name="request">The traversal request.</param>
    /// <returns><see langword="true"/> when focus moved; otherwise, <see langword="false"/>.</returns>
    public virtual bool MoveFocus(Input.TraversalRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return false;
    }

    /// <summary>Predicts the element that would receive directional keyboard focus.</summary>
    /// <param name="direction">The directional navigation request.</param>
    /// <returns>The predicted target, or null when no target is available.</returns>
    public virtual DependencyObject? PredictFocus(Input.FocusNavigationDirection direction) => null;

    /// <summary>Dispatches a pointer press in element-local coordinates.</summary>
    /// <param name="position">The element-local position.</param>
    public void DispatchPointerPressed(Point position)
    {
        VerifyAccess();
        if (!IsEnabled || Visibility != Visibility.Visible)
        {
            return;
        }

        Input.Keyboard.NotifyPointerInput();
        _ = Focus();
        RaiseButtonTransition(Input.MouseButton.Left, position, true);
        OnPointerPressed(position);
    }

    /// <summary>Dispatches the press of a mouse button in element-local coordinates; only the left button also starts a control gesture.</summary>
    /// <param name="position">The element-local position.</param>
    /// <param name="button">The button that was pressed.</param>
    public void DispatchPointerPressed(Point position, Input.MouseButton button)
    {
        if (button == Input.MouseButton.Left)
        {
            DispatchPointerPressed(position);
            return;
        }

        VerifyAccess();
        if (TryRaiseButtonOnCapturedElement(button, position, true))
        {
            return;
        }

        if (!IsEnabled || Visibility != Visibility.Visible)
        {
            return;
        }

        Input.Keyboard.NotifyPointerInput();
        RaiseButtonTransition(button, position, true);
    }

    /// <summary>Dispatches pointer motion in element-local coordinates.</summary>
    /// <param name="position">The element-local position.</param>
    public void DispatchPointerMoved(Point position)
    {
        VerifyAccess();
        if (DragDropSession.TryHandlePointer(this, position, released: false))
        {
            return;
        }

        if (!IsEnabled || Visibility != Visibility.Visible)
        {
            return;
        }

        RaiseMouseMoveFromDirectlyOver(position);
        OnPointerMoved(position);
    }

    /// <summary>Dispatches a pointer release in element-local coordinates.</summary>
    /// <param name="position">The element-local position.</param>
    public void DispatchPointerReleased(Point position)
    {
        VerifyAccess();
        if (DragDropSession.TryHandlePointer(this, position, released: true))
        {
            return;
        }

        RaiseButtonTransition(Input.MouseButton.Left, position, false);
        OnPointerReleased(position);
    }

    /// <summary>Dispatches the release of a mouse button in element-local coordinates; only the left button also ends a control gesture.</summary>
    /// <param name="position">The element-local position.</param>
    /// <param name="button">The button that was released.</param>
    public void DispatchPointerReleased(Point position, Input.MouseButton button)
    {
        if (button == Input.MouseButton.Left)
        {
            DispatchPointerReleased(position);
            return;
        }

        VerifyAccess();
        if (TryRaiseButtonOnCapturedElement(button, position, false))
        {
            return;
        }

        RaiseButtonTransition(button, position, false);
    }

    /// <summary>Cancels a captured gesture without treating it as a successful release.</summary>
    public void DispatchPointerCanceled()
    {
        VerifyAccess();
        OnPointerCanceled();
    }

    /// <summary>Dispatches entry into the element's pointer bounds.</summary>
    /// <param name="position">The element-local pointer position.</param>
    public void DispatchPointerEntered(Point position)
    {
        VerifyAccess();
        if (!IsEnabled || Visibility != Visibility.Visible)
        {
            return;
        }

        OnPointerEntered(position);
    }

    /// <summary>Dispatches exit from the element's pointer bounds.</summary>
    /// <param name="position">The element-local pointer position.</param>
    public void DispatchPointerExited(Point position)
    {
        VerifyAccess();
        OnPointerExited(position);
    }

    /// <summary>Requests a new measure and presentation pass for this visual tree.</summary>
    public void InvalidateMeasure()
    {
        VerifyAccess();
        InvalidateMeasureLayout();
    }

    /// <summary>Requests a new arrangement and presentation pass for this visual tree.</summary>
    public void InvalidateArrange()
    {
        VerifyAccess();
        InvalidateArrangeLayout();
    }

    /// <summary>Performs the measure operation.</summary>
    /// <param name = "availableSize">The availableSize value.</param>
    public void Measure(Size availableSize)
    {
        VerifyAccess();
        OnMeasureStarting();
        OnLayoutStarting();
        if (TryBypassMeasure(availableSize))
        {
            return;
        }

        if (_measuring || (_hasMeasured && IsMeasureValid && _previousAvailableSize.Equals(availableSize)))
        {
            return;
        }

        var previousDesiredSize = DesiredSize;
        var version = _measureVersion;
        _previousAvailableSize = availableSize;
        _hasMeasured = true;
        BeginMeasureLayout();
        _measuring = true;
        var layout = GetLayoutState();
        layout.Enter();
        try
        {
            DesiredSize = MeasureLayoutCore(availableSize);
            SettleDescendantInvalidations();
            IsMeasureValid = version == _measureVersion || _absorbMeasureInvalidations;
            _retainedMeasureInvalidation &= !IsMeasureValid;
            CompleteMeasureLayout();
        }
        catch
        {
            IsMeasureValid = false;
            throw;
        }
        finally
        {
            _measuring = false;
            _absorbMeasureInvalidations = false;
            _descendantsInvalidatedDuringMeasure?.Clear();
            layout.Exit();
        }

        if (previousDesiredSize.Equals(DesiredSize))
        {
            return;
        }

        NotifyParentDesiredSizeChanged();
    }

    /// <summary>Performs the arrange operation.</summary>
    /// <param name = "finalRect">The finalRect value.</param>
    public void Arrange(Rect finalRect)
    {
        VerifyAccess();
        OnLayoutStarting();
        if (TryBypassArrange(finalRect) || _arranging)
        {
            return;
        }

        if (!_hasMeasured || !IsMeasureValid)
        {
            Measure(_hasMeasured ? _previousAvailableSize : new(finalRect.Width, finalRect.Height));
        }

        if (_hasArranged && IsArrangeValid && AreArrangeSlotsClose(_previousFinalRect, finalRect))
        {
            return;
        }

        finalRect = RoundArrangeSlot(finalRect);
        var version = _arrangeVersion;
        var previousSize = RenderSize;
        _hasArranged = true;
        _arrangingSlot = finalRect;
        LayoutCompletion.Enter(Dispatcher);
        _arranging = true;
        var layout = GetLayoutState();
        layout.Enter();
        var completed = false;
        try
        {
            ArrangeLayoutCore(finalRect);
            PublishArrangeClip(finalRect.Size);
            QueueRenderSizeChange(layout, previousSize);

            _previousFinalRect = finalRect;
            IsArrangeValid = IsArrangePassCurrent(version);
            CompleteArrangeLayout();
            completed = true;
            NotifyAutomationBoundsChanged();
        }
        finally
        {
            _arranging = false;
            layout.Exit();
            LayoutCompletion.Exit(Dispatcher, completed && IsArrangeValid);
        }
    }

    /// <summary>Performs the render drawing operation.</summary>
    /// <param name = "context">The context value.</param>
    public override void RenderDrawing(Media.DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        VerifyAccess();
        if (Visibility != Visibility.Visible && !context.IncludeHiddenContent)
        {
            return;
        }

        OnPresentationStarting();
        base.RenderDrawing(context);
        if (Visibility == Visibility.Visible && !_recordingRender && _recordedRenderVersion != _renderVersion)
        {
            var version = _renderVersion;
            _recordingRender = true;
            try
            {
                using RPF.Presentation.DrawingRecorder recording = new();
                OnRender(recording);
                recording.Close();

                // Keep completed ink while an invalidation requests another recording.
                _renderCommands = CopyRecordedCommands(recording.Commands);
                _recordedRenderVersion = version;
                UpdatePixelSnappingGuidelines();
            }
            finally
            {
                _recordingRender = false;
            }
        }

        foreach (var command in _renderCommands)
        {
            context.Replay(command);
        }
    }

    /// <summary>Performs the add handler operation.</summary>
    /// <param name = "routedEvent">The routedEvent value.</param>
    /// <param name = "handler">The handler value.</param>
    public void AddHandler(RoutedEvent routedEvent, EventHandler<RoutedEventArgs> handler)
        => AddHandlerRegistration(routedEvent, handler, false);

    /// <summary>Registers a WPF-compatible routed-event delegate.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The delegate to register.</param>
    public void AddHandler(RoutedEvent routedEvent, Delegate handler)
        => AddHandler(routedEvent, handler, false);

    /// <summary>Registers a routed-event delegate, optionally including handled events.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The delegate to register.</param>
    /// <param name="handledEventsToo">Whether to invoke the handler when the event is handled.</param>
#nullable disable annotations
    public void AddHandler(RoutedEvent routedEvent, Delegate handler, bool handledEventsToo)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(routedEvent);
        ArgumentNullException.ThrowIfNull(handler);
        ValidateRoutedHandlerType(routedEvent, handler);
        if (handler is EventHandler<RoutedEventArgs> compatibility)
        {
            AddHandlerRegistrationCore(routedEvent, compatibility, handledEventsToo);
        }
        else if (handler is RoutedEventHandler routed)
        {
            AddTypedHandlerCore(routedEvent, routed, static (callback, sender, e) => callback(sender, e), handledEventsToo);
        }
        else if (handler is Input.MouseWheelEventHandler wheel)
        {
            AddTypedHandlerCore(routedEvent, wheel, static (callback, sender, e) => callback(sender, (Input.MouseWheelEventArgs)e), handledEventsToo);
        }
        else if (handler is Input.KeyEventHandler key)
        {
            AddTypedHandlerCore(routedEvent, key, static (callback, sender, e) => callback(sender, (Input.KeyEventArgs)e), handledEventsToo);
        }
        else if (handler is Input.TextCompositionEventHandler text)
        {
            AddTypedHandlerCore(routedEvent, text, static (callback, sender, e) => callback(sender, (Input.TextCompositionEventArgs)e), handledEventsToo);
        }
        else
        {
            AddTypedHandlerCore(routedEvent, handler, GetRoutedHandlerInvoker(handler.GetType()), handledEventsToo);
        }
    }

    /// <summary>Performs the remove handler operation.</summary>
    /// <param name = "routedEvent">The routedEvent value.</param>
    /// <param name = "handler">The handler value.</param>
    public void RemoveHandler(RoutedEvent routedEvent, EventHandler<RoutedEventArgs> handler)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(routedEvent);
        ArgumentNullException.ThrowIfNull(handler);
        RemoveHandlerRegistrationCore(routedEvent, handler);
    }

    /// <summary>Removes a routed-event handler, matching the first equal registration for typed delegates.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The delegate to remove.</param>
    public void RemoveHandler(RoutedEvent routedEvent, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(routedEvent);
        ArgumentNullException.ThrowIfNull(handler);
        ValidateRoutedHandlerType(routedEvent, handler);
        if (handler is EventHandler<RoutedEventArgs> compatibility)
        {
            RemoveHandlerRegistrationCore(routedEvent, compatibility);
        }
        else
        {
            RemoveTypedHandlerCore(routedEvent, handler);
        }
    }

    /// <summary>Observes routed events received by this element; disposal detaches the handler.</summary>
    /// <param name = "routedEvent">The routedEvent value.</param>
    /// <returns>The operation result.</returns>
    public IObservable<RoutedEventArgs> ObserveEvent(RoutedEvent routedEvent)
    {
        ArgumentNullException.ThrowIfNull(routedEvent);
        VerifyAccess();
        return new AnonymousSignal<RoutedEventArgs>(observer =>
        {
            VerifyAccess();
            var gate = new object();
            var disposed = false;
            EventHandler<RoutedEventArgs> handler = (_, args) =>
            {
                lock (gate)
                {
                    if (!disposed)
                    {
                        observer.OnNext(args);
                    }
                }
            };
            AddHandler(routedEvent, handler);
            return new ActionDisposable(() =>
            {
                lock (gate)
                {
                    disposed = true;
                }

                if (CheckAccess())
                {
                    RemoveHandler(routedEvent, handler);
                }
                else
                {
                    _ = Dispatcher.BeginInvoke(() => RemoveHandler(routedEvent, handler));
                }
            });
        });
    }

    /// <summary>Routes vertical wheel input without modifiers.</summary>
    /// <param name="position">The root-local pointer position.</param>
    /// <param name="delta">The wheel delta.</param>
    public void DispatchMouseWheel(Point position, int delta) => DispatchMouseWheel(position, delta, false, Input.ModifierKeys.None);

    /// <summary>Routes wheel input without modifiers.</summary>
    /// <param name="position">The root-local pointer position.</param>
    /// <param name="delta">The wheel delta.</param>
    /// <param name="horizontal">Whether scrolling is horizontal.</param>
    public void DispatchMouseWheel(Point position, int delta, bool horizontal) => DispatchMouseWheel(position, delta, horizontal, Input.ModifierKeys.None);

    /// <summary>Routes native wheel input through preview and bubbling events.</summary>
    /// <param name="position">The root-local pointer position.</param>
    /// <param name="delta">The wheel delta.</param>
    /// <param name="horizontal">Whether scrolling is horizontal.</param>
    /// <param name="modifiers">The held input modifiers.</param>
    public void DispatchMouseWheel(Point position, int delta, bool horizontal, Input.ModifierKeys modifiers)
    {
        VerifyAccess();
        Input.Keyboard.UpdateModifiers(modifiers);
        var args = new Input.MouseWheelEventArgs(delta) { RoutedEvent = PreviewMouseWheelEvent };
        args.SetNativePosition(position, horizontal);
        var source = ResolveWheelSource(position);
        StageInput(args, source);
        args.RoutedEvent = MouseWheelEvent;
        StageInput(args, source);
    }

    /// <summary>Performs the raise event operation.</summary>
    /// <param name = "e">The e value.</param>
    public void RaiseEvent(RoutedEventArgs e)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(e);
        e.BeginRoute();
        try
        {
            UpdateInputModifiers(e);
            e.Source ??= this;
            foreach (var entry in RoutedEventRouteEntry.CaptureRoute(this, e.RoutedEvent))
            {
                entry.InvokeHandlers(e);
            }
        }
        finally
        {
            e.EndRoute();
        }
    }

    /// <summary>Uses the existing delegate signature policy for class registrations.</summary>
    /// <param name="type">The registered delegate type.</param>
    /// <returns>The typed invocation adapter.</returns>
    internal static Action<Delegate, object, RoutedEventArgs> CreateClassHandlerInvoker(Type type) => CreateDelegateInvoker(type);

    /// <summary>Reuses the cached invocation adapter for an instance handler's delegate type.</summary>
    /// <param name="type">The registered delegate type.</param>
    /// <returns>The cached typed invocation adapter.</returns>
    internal static Action<Delegate, object, RoutedEventArgs> GetRoutedHandlerInvoker(Type type) => DelegateInvokers.GetOrAdd(type, CreateDelegateInvoker);

    /// <summary>Prepares keyboard modifiers before content-origin input enters a visual route.</summary>
    /// <param name="e">The routed input.</param>
    internal static void PrepareRoutedInput(RoutedEventArgs e) => UpdateInputModifiers(e);

    /// <summary>Marks only this element's OnRender content dirty.</summary>
    internal override void OnRenderInvalidated() => _renderVersion++;

    /// <summary>Publishes logical focus and its routed notification.</summary>
    /// <param name="focused">The new logical focus state.</param>
    internal void UpdateLogicalFocused(bool focused)
    {
        if (IsFocused == focused)
        {
            return;
        }

        SetDerivedReadOnlyBoolean(IsFocusedPropertyKey, _ => focused);
        RaiseEvent(new(focused ? GotFocusEvent : LostFocusEvent));
    }

    /// <summary>Runs the existing visual input hook before class and instance handlers.</summary>
    /// <param name="e">The routed input.</param>
    internal void InvokeRoutedInputHook(RoutedEventArgs e)
    {
        InvokeInputHook(e);
        InvokeRouteObservers(e);
    }

    /// <summary>Captures this element's instance and class registrations before dispatch.</summary>
    /// <param name="routedEvent">The routed event identifier.</param>
    /// <returns>The immutable route entry.</returns>
    internal RoutedEventRouteEntry CaptureRouteEntry(RoutedEvent? routedEvent)
    {
        var handlers = routedEvent is not null && _handlers.TryGetValue(routedEvent, out var registrations) ? registrations.ToArray() : [];
        var classHandlers = routedEvent is null ? [] : EventManager.GetClassHandlers(GetType(), routedEvent);
        return new(this, classHandlers, handlers);
    }

    /// <summary>Tells whether a handler is registered for a routed event on this element.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <returns>Whether a handler is registered.</returns>
    internal bool HasHandlersFor(RoutedEvent routedEvent) => _handlers.ContainsKey(routedEvent);

    /// <summary>Prepares presentation even when retained drawing commands can be replayed.</summary>
    internal virtual void OnPresentationStarting()
    {
    }

    /// <summary>Allows framework measurement preparation after owner access is verified.</summary>
    internal virtual void OnMeasureStarting()
    {
    }

    /// <summary>Allows the framework assembly to complete initialization before cached or collapsed layout.</summary>
    internal virtual void OnLayoutStarting()
    {
    }

    /// <summary>Registers a typed WPF event handler without an owner-thread check.</summary>
    /// <typeparam name="TDelegate">The event delegate type.</typeparam>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The delegate to register.</param>
    /// <param name="invoke">The typed invocation callback.</param>
    internal void AddWpfTypedHandler<TDelegate>(RoutedEvent routedEvent, TDelegate handler, Action<TDelegate, object, RoutedEventArgs> invoke)
        where TDelegate : Delegate
    {
        ArgumentNullException.ThrowIfNull(routedEvent);
        ArgumentNullException.ThrowIfNull(handler);
        ValidateRoutedHandlerType(routedEvent, handler);
        ArgumentNullException.ThrowIfNull(invoke);
        if (handler is EventHandler<RoutedEventArgs> compatibility)
        {
            AddHandlerRegistrationCore(routedEvent, compatibility, false);
        }
        else
        {
            AddTypedHandlerCore(routedEvent, handler, invoke, false);
        }
    }

    /// <summary>Called after layout when an arrangement changes the render size.</summary>
    /// <param name="info">The pending size change.</param>
#nullable disable annotations
    protected internal virtual void OnRenderSizeChanged(SizeChangedInfo info)
#nullable restore annotations
    {
    }

    /// <summary>Registers a typed routed-event delegate using a cached invocation adapter.</summary>
    /// <typeparam name="TDelegate">The event delegate type.</typeparam>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The delegate to register.</param>
    /// <param name="invoke">The typed invocation callback.</param>
    protected void AddTypedHandler<TDelegate>(RoutedEvent routedEvent, TDelegate handler, Action<TDelegate, object, RoutedEventArgs> invoke)
        where TDelegate : Delegate
        => AddTypedHandler(routedEvent, handler, invoke, false);

    /// <summary>Removes the first registration whose complete typed delegate matches.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The delegate to remove.</param>
    protected void RemoveTypedHandler(RoutedEvent routedEvent, Delegate handler)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(routedEvent);
        ArgumentNullException.ThrowIfNull(handler);
        RemoveTypedHandlerCore(routedEvent, handler);
    }

    /// <summary>Invalidates layout after child collection changes.</summary>
    protected override void OnVisualChildrenChanged()
    {
        OnVisualChildrenLayoutChanged();
        NotifyAutomationChanged(AutomationPeerInvalidation.Children);
    }

    /// <summary>Invalidates parent-dependent layout after attachment changes.</summary>
    protected override void OnVisualParentChanged()
    {
        base.OnVisualParentChanged();
        NotifyContentHoverOfTreeChange();
        if (ParentVisual is not null)
        {
            Runtime.ExceptionServices.ExceptionDispatchInfo? attachmentFailure = null;
            try
            {
                UpdateIsVisibleCache();
            }
            catch (Exception exception)
            {
                attachmentFailure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }

            InvalidateReparentedLayout(ref attachmentFailure);
            try
            {
                Input.Keyboard.ReevaluateFocus();
            }
            catch (Exception exception)
            {
                attachmentFailure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }

            attachmentFailure?.Throw();
            return;
        }

        using var scope = Input.Keyboard.BeginDetachedFocusCancellation(this);
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            UpdateIsVisibleCache();
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        RunInteractionCallback(InteractionCallbackKind.DetachCancellation, ref failure);
        InvalidateReparentedLayout(ref failure);
        failure?.Throw();
    }

    /// <summary>Measures the complete layout box.</summary>
    /// <param name="availableSize">The available layout space.</param>
    /// <returns>The desired layout size.</returns>
    protected virtual Size MeasureLayoutCore(Size availableSize) => MeasureCore(availableSize);

    /// <summary>Arranges the complete layout box.</summary>
    /// <param name="finalRect">The allocated layout rectangle.</param>
    protected virtual void ArrangeLayoutCore(Rect finalRect)
    {
        Bounds = finalRect;
        _renderSizeAssignedDuringArrange = false;
        IsResolvingLayoutBounds = true;
        try
        {
            ArrangeCore(finalRect);
        }
        finally
        {
            IsResolvingLayoutBounds = false;
        }

        var content = GetParentContentMatrix();
        if (!content.IsIdentity)
        {
            var scaled = Bounds;
            Bounds = new(scaled.X * content.M11, scaled.Y * content.M22, scaled.Width, scaled.Height);
        }

        UpdateRenderTransform();
        PublishLayoutVisualOffset();
    }

    /// <summary>Performs the measure core operation.</summary>
    /// <param name = "availableSize">The availableSize value.</param>
    /// <returns>The operation result.</returns>
    protected virtual Size MeasureCore(Size availableSize) => new();

    /// <summary>Defines the template for arranging the element and its content within the allocated rectangle.</summary>
    /// <param name="finalRect">The allocated layout rectangle.</param>
    protected virtual void ArrangeCore(Rect finalRect)
    {
        var finalSize = new Size(Math.Max(0, finalRect.Width), Math.Max(0, finalRect.Height));
        ArrangeCore(finalSize);
        if (_renderSizeAssignedDuringArrange)
        {
            return;
        }

        RenderSize = finalSize;
    }

    /// <summary>Performs the arrange core operation.</summary>
    /// <param name = "finalSize">The finalSize value.</param>
    protected virtual void ArrangeCore(Size finalSize)
    {
    }

    /// <summary>Performs the on render operation.</summary>
    /// <param name = "drawingContext">The drawingContext value.</param>
    protected virtual void OnRender(Media.DrawingContext drawingContext)
    {
    }

    /// <summary>Creates the element's accessibility peer when one is available.</summary>
    /// <returns>The peer, or null when the element has no peer.</returns>
    protected virtual Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => null;

    /// <summary>Handles an access key directed to this element. By default the element takes keyboard focus, as in WPF.</summary>
    /// <param name="e">The access-key event.</param>
    protected virtual void OnAccessKey(Input.AccessKeyEventArgs e) => _ = Focus();

    /// <summary>Handles a physical key press.</summary>
    /// <param name="e">The key event.</param>
    protected virtual void OnKeyDown(Input.KeyEventArgs e)
    {
    }

    /// <summary>Handles a physical key release.</summary>
    /// <param name="e">The key event.</param>
    protected virtual void OnKeyUp(Input.KeyEventArgs e)
    {
    }

    /// <summary>Handles committed Unicode text.</summary>
    /// <param name="e">The text event.</param>
    protected virtual void OnTextInput(Input.TextCompositionEventArgs e)
    {
    }

    /// <summary>Handles acquired keyboard focus.</summary>
    /// <param name="e">The focus event.</param>
    protected virtual void OnGotKeyboardFocus(Input.KeyboardFocusChangedEventArgs e)
    {
    }

    /// <summary>Handles lost keyboard focus.</summary>
    /// <param name="e">The focus event.</param>
    protected virtual void OnLostKeyboardFocus(Input.KeyboardFocusChangedEventArgs e)
    {
    }

    /// <summary>Handles acquired logical focus.</summary>
    /// <param name="e">The focus event.</param>
    protected virtual void OnGotFocus(RoutedEventArgs e)
    {
    }

    /// <summary>Handles lost logical focus.</summary>
    /// <param name="e">The focus event.</param>
    protected virtual void OnLostFocus(RoutedEventArgs e)
    {
    }

    /// <summary>Handles bubbling wheel input.</summary>
    /// <param name="e">The wheel event.</param>
    protected virtual void OnMouseWheel(Input.MouseWheelEventArgs e)
    {
    }

    /// <summary>Handles tunneling wheel input.</summary>
    /// <param name="e">The wheel event.</param>
    protected virtual void OnPreviewMouseWheel(Input.MouseWheelEventArgs e)
    {
    }

    /// <summary>Handles a pointer press.</summary>
    /// <param name="position">The element-local position.</param>
    protected virtual void OnPointerPressed(Point position)
    {
    }

    /// <summary>Handles pointer motion.</summary>
    /// <param name="position">The element-local position.</param>
    protected virtual void OnPointerMoved(Point position)
    {
    }

    /// <summary>Handles a pointer release.</summary>
    /// <param name="position">The element-local position.</param>
    protected virtual void OnPointerReleased(Point position)
    {
    }

    /// <summary>Handles cancellation of an incomplete pointer gesture.</summary>
    protected virtual void OnPointerCanceled()
    {
    }

    /// <summary>Handles entry into the element's pointer bounds.</summary>
    /// <param name="position">The element-local pointer position.</param>
    protected virtual void OnPointerEntered(Point position)
    {
    }

    /// <summary>Handles exit from the element's pointer bounds.</summary>
    /// <param name="position">The element-local pointer position.</param>
    protected virtual void OnPointerExited(Point position)
    {
    }

    /// <summary>Cancels gestures below an element that no longer permits interaction.</summary>
    /// <param name="visual">The affected visual subtree.</param>
    private static void CancelPointerSubtree(Media.Visual visual)
    {
        if (visual.VisualChildren.Count == 0)
        {
            (visual as UIElement)?.OnPointerCanceled();
            return;
        }

        var targets = new List<UIElement>();
        CollectPointerTargets(visual, targets);
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        foreach (var element in targets)
        {
            try
            {
                element.OnPointerCanceled();
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <summary>Snapshots cancellation targets before callbacks can alter the visual tree.</summary>
    /// <param name="visual">The affected subtree.</param>
    /// <param name="targets">The stable callback targets.</param>
    private static void CollectPointerTargets(Media.Visual visual, List<UIElement> targets)
    {
        if (visual is UIElement element)
        {
            targets.Add(element);
        }

        for (var index = 0; index < visual.VisualChildren.Count; index++)
        {
            CollectPointerTargets(visual.VisualChildren[index], targets);
        }
    }

    /// <summary>Tracks modifiers before delivering keyboard input.</summary>
    /// <param name="args">The routed input.</param>
    private static void UpdateInputModifiers(RoutedEventArgs args)
    {
        if (args is not Input.KeyEventArgs keyEvent || !IsKeyRoute(args.RoutedEvent))
        {
            return;
        }

        Input.Keyboard.UpdateModifiers(keyEvent.Modifiers);
        Input.Keyboard.RecordKey(keyEvent);
        Input.Keyboard.NotifyKeyboardInput();
    }

    /// <summary>Compiles a reusable callback for a custom routed-event delegate.</summary>
    /// <param name="type">The delegate type.</param>
    /// <returns>The cached invocation callback.</returns>
    private static Action<Delegate, object, RoutedEventArgs> CreateDelegateInvoker(Type type)
    {
        var invoke = GetDelegateInvokeMethod(type);
        var parameters = invoke.GetParameters();
        if (invoke.ReturnType != typeof(void) || parameters.Length != 2 || parameters[0].ParameterType != typeof(object) || !typeof(RoutedEventArgs).IsAssignableFrom(parameters[1].ParameterType))
        {
            throw new ArgumentException("The handler must accept an object sender and routed event arguments.", nameof(type));
        }

        var handler = Linq.Expressions.Expression.Parameter(typeof(Delegate), "handler");
        var sender = Linq.Expressions.Expression.Parameter(typeof(object), "sender");
        var arguments = Linq.Expressions.Expression.Parameter(typeof(RoutedEventArgs), "arguments");
        var call = Linq.Expressions.Expression.Invoke(
            Linq.Expressions.Expression.Convert(handler, type),
            sender,
            Linq.Expressions.Expression.Convert(arguments, parameters[1].ParameterType));
        return Linq.Expressions.Expression.Lambda<Action<Delegate, object, RoutedEventArgs>>(call, handler, sender, arguments).Compile();
    }

    /// <summary>Gets the runtime-preserved invocation method of a concrete delegate type.</summary>
    /// <param name="type">The delegate type.</param>
    /// <returns>The delegate invocation method.</returns>
    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification =
        "The runtime type guard restricts this lookup to concrete delegate types. The .NET trimmer always retains delegate Invoke methods, " +
        "as documented by dotnet/runtime v10.0.0 System/Dynamic/Utils/TypeUtils.cs GetInvokeMethod (lines 884-889).")]
    private static Reflection.MethodInfo GetDelegateInvokeMethod(Type type)
    {
        if (!type.IsSubclassOf(typeof(MulticastDelegate)))
        {
            throw new ArgumentException("The handler must be a delegate.", nameof(type));
        }

        return type.GetMethod("Invoke") ?? throw new ArgumentException("The handler must be a delegate.", nameof(type));
    }

    /// <summary>Enforces registered event delegate identity before changing the handler store.</summary>
    /// <param name="routedEvent">The routed event identifier.</param>
    /// <param name="handler">The delegate to validate.</param>
    private static void ValidateRoutedHandlerType(RoutedEvent routedEvent, Delegate handler)
    {
        var handlerType = handler.GetType();
        if (routedEvent.HandlerType is null ||
            handlerType == routedEvent.HandlerType ||
            handlerType == typeof(RoutedEventHandler))
        {
            return;
        }

        throw new ArgumentException("Handler type is not valid for this routed event.");
    }

    /// <summary>Completes each interaction-change phase without replacing an earlier failure.</summary>
    /// <param name="kind">The invalidation or cancellation phase.</param>
    /// <param name="failure">The first captured callback failure.</param>
    private void RunInteractionCallback(InteractionCallbackKind kind, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            if (kind == InteractionCallbackKind.Measure)
            {
                InvalidateMeasure();
            }
            else if (kind == InteractionCallbackKind.Visual)
            {
                InvalidateRenderOnly();
            }
            else if (kind == InteractionCallbackKind.Cancellation)
            {
                CancelPointerSubtree(this);
            }
            else
            {
                CancelDetachedInteractionSubtree();
            }
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Cancels gestures immediately when an ancestor becomes disabled.</summary>
    private void UpdateEnabled()
    {
        Input.Keyboard.ScheduleFocusReevaluation();
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        RunInteractionCallback(InteractionCallbackKind.Visual, ref failure);
        if (!IsEnabled)
        {
            RunInteractionCallback(InteractionCallbackKind.Cancellation, ref failure);
        }

        failure?.Throw();
    }

    /// <summary>Registers a complete typed delegate with handled-event eligibility checked once for the registration.</summary>
    /// <typeparam name="TDelegate">The event delegate type.</typeparam>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The delegate to register.</param>
    /// <param name="invoke">The typed invocation callback.</param>
    /// <param name="handledEventsToo">Whether handled events are included.</param>
    private void AddTypedHandler<TDelegate>(RoutedEvent routedEvent, TDelegate handler, Action<TDelegate, object, RoutedEventArgs> invoke, bool handledEventsToo)
        where TDelegate : Delegate
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(routedEvent);
        ArgumentNullException.ThrowIfNull(handler);
        ArgumentNullException.ThrowIfNull(invoke);
        AddTypedHandlerCore(routedEvent, handler, invoke, handledEventsToo);
    }

    /// <summary>Registers a complete typed handler after the caller has validated its arguments.</summary>
    /// <typeparam name="TDelegate">The event delegate type.</typeparam>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The delegate to register.</param>
    /// <param name="invoke">The typed invocation callback.</param>
    /// <param name="handledEventsToo">Whether handled events are included.</param>
    private void AddTypedHandlerCore<TDelegate>(RoutedEvent routedEvent, TDelegate handler, Action<TDelegate, object, RoutedEventArgs> invoke, bool handledEventsToo)
        where TDelegate : Delegate
    {
        ref var registrations = ref Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(_typedHandlers, routedEvent, out _);
        registrations ??= [];

        EventHandler<RoutedEventArgs> adapter = (sender, e) => invoke(handler, sender!, e);
        registrations.Add(new(handler, adapter));
        AddHandlerRegistrationCore(routedEvent, adapter, handledEventsToo, handler);
    }

    /// <summary>Snapshots compatibility callback entries, or a single adapter for a complete typed registration.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The callbacks to register.</param>
    /// <param name="handledEventsToo">Whether handled events are included.</param>
    /// <param name="originalHandler">The original typed delegate, when the callback is an adapter.</param>
    private void AddHandlerRegistration(RoutedEvent routedEvent, EventHandler<RoutedEventArgs> handler, bool handledEventsToo, Delegate? originalHandler = null)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(routedEvent);
        ArgumentNullException.ThrowIfNull(handler);
        AddHandlerRegistrationCore(routedEvent, handler, handledEventsToo, originalHandler);
    }

    /// <summary>Stores routed callbacks without imposing an owner-thread check.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The callbacks to register.</param>
    /// <param name="handledEventsToo">Whether handled events are included.</param>
    /// <param name="originalHandler">The original typed delegate, when the callback is an adapter.</param>
    private void AddHandlerRegistrationCore(RoutedEvent routedEvent, EventHandler<RoutedEventArgs> handler, bool handledEventsToo, Delegate? originalHandler = null)
    {
        if (ReferenceEquals(routedEvent, PresentationSource.SourceChangedEvent))
        {
            PresentationSource.NoteSourceChangedHandler();
        }

        _eventHandlersStoreExists = true;
        ref var registrations = ref Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(_handlers, routedEvent, out _);
        registrations ??= [];

        foreach (var entry in handler.GetInvocationList())
        {
            registrations.Add(new((EventHandler<RoutedEventArgs>)entry, handledEventsToo, originalHandler ?? entry));
        }
    }

    /// <summary>Removes a generated WPF event handler without an owner-thread check.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The delegate to remove.</param>
    private void RemoveWpfTypedHandler(RoutedEvent routedEvent, Delegate handler)
        => RemoveHandler(routedEvent, handler);

    /// <summary>Removes the first matching complete typed registration.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The delegate to remove.</param>
    private void RemoveTypedHandlerCore(RoutedEvent routedEvent, Delegate handler)
    {
        if (!_typedHandlers.TryGetValue(routedEvent, out var registrations))
        {
            ReclaimEventHandlersStore();
            return;
        }

        for (var index = 0; index < registrations.Count; index++)
        {
            if (registrations[index].Handler != handler)
            {
                continue;
            }

            RemoveHandlerRegistrationCore(routedEvent, registrations[index].Adapter);
            registrations.RemoveAt(index);
            if (registrations.Count == 0)
            {
                _ = _typedHandlers.Remove(routedEvent);
            }

            return;
        }
    }

    /// <summary>Removes the last matching sequence of compatibility callback entries.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The callback sequence to remove.</param>
    private void RemoveHandlerRegistrationCore(RoutedEvent routedEvent, EventHandler<RoutedEventArgs> handler)
    {
        if (!_handlers.TryGetValue(routedEvent, out var handlers))
        {
            ReclaimEventHandlersStore();
            return;
        }

        var entries = handler.GetInvocationList();
        for (var start = handlers.Count - entries.Length; start >= 0; start--)
        {
            var match = true;
            for (var offset = 0; offset < entries.Length; offset++)
            {
                if ((Delegate)handlers[start + offset].Handler != entries[offset])
                {
                    match = false;
                    break;
                }
            }

            if (match)
            {
                handlers.RemoveRange(start, entries.Length);
                if (handlers.Count == 0)
                {
                    _ = _handlers.Remove(routedEvent);
                }

                ReclaimEventHandlersStore();
                return;
            }
        }
    }

    /// <summary>Invokes the control input hook before registered handlers.</summary>
    /// <param name="e">The routed event.</param>
    private void InvokeInputHook(RoutedEventArgs e)
    {
        if (e is Input.MouseWheelEventArgs wheel && ReferenceEquals(e.RoutedEvent, MouseWheelEvent))
        {
            OnMouseWheel(wheel);
        }
        else if (e is Input.MouseWheelEventArgs preview && ReferenceEquals(e.RoutedEvent, PreviewMouseWheelEvent))
        {
            OnPreviewMouseWheel(preview);
        }
        else if (!InvokeKeyboardInputHook(e) && !InvokePointerInputHook(e) && !InvokeDragInputHook(e))
        {
            InvokeFocusHook(e);
        }
    }

    /// <summary>Invokes the logical focus hook matching the routed-event identity.</summary>
    /// <param name="e">The routed focus event.</param>
    private void InvokeFocusHook(RoutedEventArgs e)
    {
        if (ReferenceEquals(e.RoutedEvent, GotFocusEvent))
        {
            OnGotFocus(e);
        }
        else if (ReferenceEquals(e.RoutedEvent, LostFocusEvent))
        {
            OnLostFocus(e);
        }
    }

    /// <summary>Invalidates visibility, queues focus reevaluation and cancels hidden gestures.</summary>
    /// <param name="previous">The visibility before this accepted transition.</param>
    /// <param name="value">The newly accepted visibility before user callbacks.</param>
    private void UpdateVisibility(Visibility previous, Visibility value)
    {
        _visibilityCache = value;
        Input.Keyboard.ScheduleFocusReevaluation();
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        UpdateVisibilityLayout(previous, ref failure);

        if (Visibility != Visibility.Visible)
        {
            RunInteractionCallback(InteractionCallbackKind.Cancellation, ref failure);
        }

        try
        {
            UpdateIsVisibleCache();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Finishes detach cancellation and immediate focus cleanup before propagating callback failures.</summary>
    private void CancelDetachedInteractionSubtree()
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            CancelPointerSubtree(this);
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            Input.Keyboard.ReevaluateFocus();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Stores one complete typed delegate registration and its routed-event adapter.</summary>
    /// <param name="Handler">The original delegate, including its complete invocation list.</param>
    /// <param name="Adapter">The registered invocation adapter.</param>
    private sealed record TypedHandlerRegistration(Delegate Handler, EventHandler<RoutedEventArgs> Adapter);
}

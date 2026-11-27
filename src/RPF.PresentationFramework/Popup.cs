// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Controls.Primitives;

/// <summary>Presents a child in an independent owned desktop surface.</summary>
public partial class Popup : FrameworkElement
{
    /// <summary>Identifies the visual presented in the transient surface.</summary>
    public static readonly DependencyProperty ChildProperty = DependencyProperty.Register(nameof(Child), typeof(UIElement), typeof(Popup));

    /// <summary>Identifies whether the transient surface is open.</summary>
    public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(
        nameof(IsOpen),
        typeof(bool),
        typeof(Popup),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            null,
            static (owner, value) => value is true && owner is Popup { IsLoaded: false, ParentVisual: not null } ? false : value));

    /// <summary>Identifies whether outside interaction leaves the surface open.</summary>
    public static readonly DependencyProperty StaysOpenProperty = DependencyProperty.Register(nameof(StaysOpen), typeof(bool), typeof(Popup), new(true));

    /// <summary>Identifies the placement anchor.</summary>
    public static readonly DependencyProperty PlacementProperty = DependencyProperty.Register(
        nameof(Placement),
        typeof(PlacementMode),
        typeof(Popup),
        new(PlacementMode.Bottom),
        static value => value is PlacementMode mode
            && Enum.IsDefined(mode));

    /// <summary>Identifies the element used as the placement reference.</summary>
    public static readonly DependencyProperty PlacementTargetProperty = DependencyProperty.Register(nameof(PlacementTarget), typeof(UIElement), typeof(Popup));

    /// <summary>Identifies the placement rectangle relative to the target.</summary>
    public static readonly DependencyProperty PlacementRectangleProperty = DependencyProperty.Register(
        nameof(PlacementRectangle),
        typeof(Rect),
        typeof(Popup),
        new(default(Rect)),
        static value => value is Rect rectangle && IsPlacementRectangle(rectangle));

    /// <summary>Identifies the horizontal displacement in logical screen units.</summary>
    public static readonly DependencyProperty HorizontalOffsetProperty = DependencyProperty.Register(
        nameof(HorizontalOffset),
        typeof(double),
        typeof(Popup),
        new(0.0),
        static value => value is double offset
            && double.IsFinite(offset));

    /// <summary>Identifies the vertical displacement in logical screen units.</summary>
    public static readonly DependencyProperty VerticalOffsetProperty = DependencyProperty.Register(
        nameof(VerticalOffset),
        typeof(double),
        typeof(Popup),
        new(0.0),
        static value => value is double offset
            && double.IsFinite(offset));

    /// <summary>Identifies the provider used when the placement mode is custom.</summary>
    public static readonly DependencyProperty CustomPopupPlacementCallbackProperty = DependencyProperty.Register(
        nameof(CustomPopupPlacementCallback),
        typeof(CustomPopupPlacementCallback),
        typeof(Popup));

    /// <summary>The portable distance below the pointer for mouse-relative placement.</summary>
    private const double MouseAnchorHeight = 16;

    /// <summary>The number of times the child is measured at most before its size is taken as it is.</summary>
    private const int MeasurePassLimit = 4;

    /// <summary>The visibility of every popup, boxed once.</summary>
    private static readonly object CollapsedVisibility = Visibility.Collapsed;

    /// <summary>Stores the current transient surface.</summary>
    private Window? _window;

    /// <summary>The reusable visual root retained between transient surface presentations.</summary>
    private ContentPresenter? _popupRoot;

    /// <summary>Stores focus before the transient surface was created.</summary>
    private IInputElement? _previousFocus;

    /// <summary>Prevents property rollback from starting another presentation transition.</summary>
    private bool _rollingBack;

    /// <summary>Initializes static members of the <see cref="Popup"/> class.</summary>
    /// <remarks>As in WPF, a popup is always collapsed: it takes no space in the layout of its parent, whatever its size properties ask for.</remarks>
    static Popup() =>
        VisibilityProperty.OverrideMetadata(typeof(Popup), new FrameworkPropertyMetadata(CollapsedVisibility, null, static (_, _) => CollapsedVisibility));

    /// <summary>Initializes a new instance of the <see cref="Popup"/> class.</summary>
    public Popup()
    {
        DataContextChanged += HandleDataContextChanged;
        Loaded += (_, _) => _ = Dispatcher.BeginInvoke(() => CoerceValue(IsOpenProperty), Threading.DispatcherPriority.Input);
        Unloaded += (_, _) => SetCurrentValue(IsOpenProperty, false);
    }

    /// <summary>Occurs after the transient surface has been presented.</summary>
    public event EventHandler? Opened;

    /// <summary>Occurs after an open transient surface has released its child.</summary>
    public event EventHandler? Closed;

    /// <summary>Gets or sets the child rendered in the independent surface.</summary>
    public UIElement? Child { get => (UIElement?)GetValue(ChildProperty); set => SetValue(ChildProperty, value); }

    /// <summary>Gets or sets whether the transient surface is presented.</summary>
    public bool IsOpen { get => (bool)GetValue(IsOpenProperty)!; set => SetValue(IsOpenProperty, value); }

    /// <summary>Gets or sets whether outside input leaves this surface open.</summary>
    public bool StaysOpen { get => (bool)GetValue(StaysOpenProperty)!; set => SetValue(StaysOpenProperty, value); }

    /// <summary>Gets or sets the placement anchor.</summary>
    public PlacementMode Placement { get => (PlacementMode)GetValue(PlacementProperty)!; set => SetValue(PlacementProperty, value); }

    /// <summary>Gets or sets the reference element for placement and native ownership.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public UIElement? PlacementTarget { get => (UIElement?)GetValue(PlacementTargetProperty); set => SetValue(PlacementTargetProperty, value); }

    /// <summary>Gets or sets the rectangle used instead of the target's full bounds.</summary>
    public Rect PlacementRectangle { get => (Rect)GetValue(PlacementRectangleProperty)!; set => SetValue(PlacementRectangleProperty, value); }

    /// <summary>Gets or sets the horizontal displacement.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double HorizontalOffset { get => (double)GetValue(HorizontalOffsetProperty)!; set => SetValue(HorizontalOffsetProperty, value); }

    /// <summary>Gets or sets the vertical displacement.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double VerticalOffset { get => (double)GetValue(VerticalOffsetProperty)!; set => SetValue(VerticalOffsetProperty, value); }

    /// <summary>Gets or sets the preferred custom target-relative placement provider.</summary>
    public CustomPopupPlacementCallback? CustomPopupPlacementCallback
    {
        get => (CustomPopupPlacementCallback?)GetValue(CustomPopupPlacementCallbackProperty);
        set => SetValue(CustomPopupPlacementCallbackProperty, value);
    }

    /// <summary>Gets the screen bounds used by the presentation host.</summary>
    internal Rect PresentationBounds { get; private set; }

    /// <summary>Gets the size the root of the surface asks for, which holds the child to the size properties of the popup.</summary>
    private Size MeasuredSize => Child is not null && _popupRoot is { } root ? root.DesiredSize : default;

    /// <summary>
    /// Tells whether a rectangle can be a placement rectangle: the empty rectangle, which stands for the bounds of the target as in
    /// WPF, or one with finite edges.
    /// </summary>
    /// <param name="rectangle">The rectangle.</param>
    /// <returns>Whether the rectangle is accepted.</returns>
    internal static bool IsPlacementRectangle(Rect rectangle) => rectangle.IsEmpty ||
        (double.IsFinite(rectangle.X) && double.IsFinite(rectangle.Y) && double.IsFinite(rectangle.Right) && double.IsFinite(rectangle.Bottom) &&
        rectangle.Width >= 0 && rectangle.Height >= 0);

    /// <summary>Closes in response to transient input dismissal.</summary>
    internal void Dismiss()
    {
        if (StaysOpen)
        {
            return;
        }

        SetCurrentValue(IsOpenProperty, false);
    }

    /// <summary>Reserves no space for the independently presented child.</summary>
    /// <param name="availableSize">The owner's available layout space.</param>
    /// <returns>An empty desired size.</returns>
    protected override Size MeasureOverride(Size availableSize) => default;

    /// <summary>Applies presentation transitions and rolls failed changes back.</summary>
    /// <param name="e">The changed dependency property.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (_rollingBack)
        {
            return;
        }

        try
        {
            ApplyPresentationChange(e);
        }
        catch
        {
            if (RetainsCommittedPresentation(e))
            {
                throw;
            }

            RollbackPresentationChange(e);
            throw;
        }
    }

    /// <summary>Checks whether a property change affects screen geometry.</summary>
    /// <param name="property">The changed property.</param>
    /// <returns>Whether the surface needs repositioning.</returns>
    private static bool IsPlacementProperty(DependencyProperty property) => property == PlacementProperty || property == PlacementTargetProperty
        || property == PlacementRectangleProperty || property == HorizontalOffsetProperty || property == VerticalOffsetProperty || property == CustomPopupPlacementCallbackProperty;

    /// <summary>Finds the containing desktop surface for placement and ownership.</summary>
    /// <param name="element">The placement or focused element.</param>
    /// <returns>The containing window, if present.</returns>
    private static Window? FindWindow(IInputElement? element)
    {
        for (var current = Input.Keyboard.GetContainingVisual(element); current is not null; current = current.ParentVisual)
        {
            if (current is Window window)
            {
                return window;
            }
        }

        return null;
    }

    /// <summary>Adds target layout origins to the owner's logical client origin.</summary>
    /// <param name="target">The placement visual.</param>
    /// <param name="rectangle">The target-relative rectangle.</param>
    /// <param name="origin">The owner's logical screen origin.</param>
    /// <returns>The corresponding screen rectangle.</returns>
    private static Rect GetScreenRectangle(UIElement target, Rect rectangle, Point origin)
    {
        var x = origin.X + rectangle.X;
        var y = origin.Y + rectangle.Y;
        for (Visual? current = target; current is not null && current is not Window; current = current.ParentVisual)
        {
            x += current.Bounds.X;
            y += current.Bounds.Y;
        }

        return new(x, y, rectangle.Width, rectangle.Height);
    }

    /// <summary>Tells whether a property constrains the size of the surface.</summary>
    /// <param name="property">The changed property.</param>
    /// <returns>Whether the size of the root of the surface follows the property.</returns>
    private static bool IsSizeProperty(DependencyProperty property) => property == WidthProperty || property == HeightProperty
        || property == MinWidthProperty || property == MinHeightProperty || property == MaxWidthProperty || property == MaxHeightProperty;

    /// <summary>Applies the requested presentation transition after the property is committed.</summary>
    /// <param name="args">The changed presentation property.</param>
    private void ApplyPresentationChange(DependencyPropertyChangedEventArgs args)
    {
        if (args.Property == IsOpenProperty)
        {
            UpdateOpenState();
        }
        else if (args.Property == ChildProperty)
        {
            ReplaceChild(args.OldValue as UIElement);
        }
        else if (args.Property == StaysOpenProperty)
        {
            ApplyStaysOpenChange();
        }
        else if (IsSizeProperty(args.Property))
        {
            ApplySizeChange();
        }
        else if (_window is not null && IsPlacementProperty(args.Property))
        {
            PositionSurface();
        }
    }

    /// <summary>Opens or closes the surface according to the committed open state.</summary>
    private void UpdateOpenState()
    {
        if (!IsOpen)
        {
            CloseSurface();
            return;
        }

        OpenSurface();
    }

    /// <summary>Creates and presents a correctly owned transient window.</summary>
    private void OpenSurface()
    {
        FinishClosingFade();
        if (_window is not null)
        {
            return;
        }

        ValidateChild(Child);
        var owner = GetOwner();
        var geometry = (RPF.Presentation.IPopupWindowHost)owner.NativeHost!;

        // As in WPF, the root of a popup is no window: it takes no theme style of a window (no background and no border).
        var window = new Window { Topmost = true, OverridesDefaultStyle = true };
        _window = window;

        // Directional navigation ends at the edge of the popup instead of cycling.
        Input.KeyboardNavigation.SetDirectionalNavigation(window, Input.KeyboardNavigationMode.Continue);

        // As in WPF, the root of the tree a popup shows has the popup as its logical parent, so an element inside can find its popup.
        AddLogicalChild(window);
        _previousFocus = Input.Keyboard.FocusedElement;
        window.Closed += HandleSurfaceClosed;
        window.KeyDown += HandleSurfaceKeyDown;
        try
        {
            window.Owner = owner;
            window.DataContext = DataContext;
            _popupRoot ??= new ContentPresenter();
            SynchronizeRootSize();
            _popupRoot.Content = Child;
            window.Content = _popupRoot;
            CalculateBounds(geometry);
            window.Width = PresentationBounds.Width;
            window.Height = PresentationBounds.Height;
            RPF.Presentation.PopupPresentationRuntime.Register(window, this);
            StartOpeningAnimation(geometry);
            window.Show();
            if (_window is not null)
            {
                if (window.NativeHost is not RPF.Presentation.IPopupWindowHost host)
                {
                    throw new NotSupportedException("The presentation host does not support transient desktop surfaces.");
                }

                host.ConfigurePopup(PresentationBounds, false);
                EstablishPopupCapture();
            }
        }
        catch
        {
            ReleaseSurface(window, false);
            throw;
        }

        if (_window is null)
        {
            return;
        }

        OnOpened(EventArgs.Empty);
    }

    /// <summary>Validates the independent child's visual ownership.</summary>
    /// <param name="child">The proposed child.</param>
    private void ValidateChild(UIElement? child)
    {
        child?.VerifyAccess();
        ValidateLogicalChild(child);
        if (child?.ParentVisual is not null && !ReferenceEquals(child.ParentVisual, _popupRoot))
        {
            throw new InvalidOperationException("A popup child must not belong to another visual tree.");
        }

        for (Visual? ancestor = this; ancestor is not null; ancestor = ancestor.ParentVisual)
        {
            if (ReferenceEquals(ancestor, child))
            {
                throw new InvalidOperationException("A popup cannot present itself or a visual ancestor.");
            }
        }
    }

    /// <summary>Gets the presented owner and verifies desktop geometry support.</summary>
    /// <returns>The shown placement owner.</returns>
    private Window GetOwner()
    {
        PlacementTarget?.VerifyAccess();
        var owner = FindWindow(PlacementTarget ?? this) ?? Application.CurrentOrNull?.MainWindow;
        if (owner is not { IsVisible: true })
        {
            throw new InvalidOperationException("A popup requires a placement target in a shown window.");
        }

        if (owner.NativeHost is not RPF.Presentation.IPopupWindowHost)
        {
            throw new NotSupportedException("The placement owner's presentation host does not expose desktop geometry.");
        }

        return owner;
    }

    /// <summary>
    /// Measures the child until what it asks for is settled. The first pass applies the template of the child, and the triggers of
    /// that template can change its size, which the pass that was under way does not see.
    /// </summary>
    /// <param name="available">The size the child may take.</param>
    private void MeasureChild(Size available)
    {
        // As in WPF, the child is measured through the root of the surface, which holds it to the size properties of the popup.
        if (Child is null || _popupRoot is not { } root)
        {
            return;
        }

        for (var pass = 0; pass < MeasurePassLimit; pass++)
        {
            root.Measure(available);
            if (root.IsMeasureValid)
            {
                return;
            }
        }
    }

    /// <summary>Copies the width, height and their limits of the popup to the root of the surface, which holds the child to them.</summary>
    private void SynchronizeRootSize()
    {
        if (_popupRoot is not { } root)
        {
            return;
        }

        root.SetCurrentValue(WidthProperty, Width);
        root.SetCurrentValue(HeightProperty, Height);
        root.SetCurrentValue(MinWidthProperty, MinWidth);
        root.SetCurrentValue(MinHeightProperty, MinHeight);
        root.SetCurrentValue(MaxWidthProperty, MaxWidth);
        root.SetCurrentValue(MaxHeightProperty, MaxHeight);
    }

    /// <summary>Applies a changed size property of an open popup to the root of the surface and places the surface again.</summary>
    private void ApplySizeChange()
    {
        if (_window is null)
        {
            return;
        }

        SynchronizeRootSize();
        PositionSurface();
    }

    /// <summary>Measures the child and converts target coordinates to a bounded screen rectangle.</summary>
    /// <param name="geometry">The owner's desktop geometry.</param>
    private void CalculateBounds(RPF.Presentation.IPopupWindowHost geometry)
    {
        if (geometry.CoordinateSpace == RPF.Presentation.PopupCoordinateSpace.OwnerClient)
        {
            CalculateOwnerRelativeBounds(geometry);
            return;
        }

        var area = geometry.WorkArea;
        MeasureChild(new(Math.Max(1, area.Width), Math.Max(1, area.Height)));
        var rectangle = GetTargetRectangle(geometry);
        var mode = Placement switch
        {
            PlacementMode.Mouse => PlacementMode.Bottom,
            PlacementMode.MousePoint => PlacementMode.AbsolutePoint,
            _ => Placement,
        };
        if (mode == PlacementMode.Custom)
        {
            var callback = CustomPopupPlacementCallback ?? throw new InvalidOperationException("Custom placement requires a placement callback.");
            PresentationBounds = PopupPlacement.CalculateCustom(rectangle, MeasuredSize, area, new(HorizontalOffset, VerticalOffset), callback);
            return;
        }

        PresentationBounds = PopupPlacement.Calculate(mode, rectangle, MeasuredSize, area, HorizontalOffset, VerticalOffset);
    }

    /// <summary>Calculates coordinates for a compositor-owned transient surface.</summary>
    /// <param name="geometry">The owner-relative geometry provider.</param>
    private void CalculateOwnerRelativeBounds(RPF.Presentation.IPopupWindowHost geometry)
    {
        MeasureChild(new(PopupPlacement.MaximumDimension, PopupPlacement.MaximumDimension));
        var rectangle = GetTargetRectangle(geometry);
        var mode = Placement switch
        {
            PlacementMode.Mouse => PlacementMode.Bottom,
            PlacementMode.MousePoint => PlacementMode.AbsolutePoint,
            _ => Placement,
        };
        if (mode == PlacementMode.Custom)
        {
            var callback = CustomPopupPlacementCallback ?? throw new InvalidOperationException("Custom placement requires a placement callback.");
            PresentationBounds = PopupPlacement.CalculateCustomUnconstrained(rectangle, MeasuredSize, new(HorizontalOffset, VerticalOffset), callback);
            return;
        }

        PresentationBounds = PopupPlacement.CalculateUnconstrained(mode, rectangle, MeasuredSize, HorizontalOffset, VerticalOffset);
    }

    /// <summary>Converts the placement reference to logical screen coordinates.</summary>
    /// <param name="geometry">The owner's desktop geometry.</param>
    /// <returns>The screen-space placement anchor.</returns>
    private Rect GetTargetRectangle(RPF.Presentation.IPopupWindowHost geometry)
    {
        var target = PlacementTarget ?? this;
        var rectangle = PlacementRectangle;
        if (rectangle == default || rectangle.IsEmpty)
        {
            rectangle = new(0, 0, target.RenderSize.Width, target.RenderSize.Height);
        }

        if (Placement is PlacementMode.Mouse or PlacementMode.MousePoint)
        {
            var pointer = RPF.Presentation.PopupPresentationRuntime.GetPointer()
                ?? throw new NotSupportedException("Mouse placement requires a pointer coordinate reported by the presentation host.");
            return new(pointer.X, pointer.Y, 0, Placement == PlacementMode.Mouse ? MouseAnchorHeight : 0);
        }

        return Placement is PlacementMode.Absolute or PlacementMode.AbsolutePoint
            ? rectangle
            : GetScreenRectangle(target, rectangle, geometry.ClientOrigin);
    }

    /// <summary>Updates an existing transient surface after a placement change.</summary>
    private void PositionSurface()
    {
        // A surface that is still being opened has no host yet; it is placed with the current values when it is shown. The child can
        // change a placement property the moment it joins the surface, for example through a trigger of its template.
        if (_window is not { NativeHost: not null } window)
        {
            return;
        }

        var owner = GetOwner();
        var previous = PresentationBounds;
        CalculateBounds((RPF.Presentation.IPopupWindowHost)owner.NativeHost!);
        try
        {
            ((RPF.Presentation.IPopupWindowHost)window.NativeHost!).ConfigurePopup(PresentationBounds, false);
            window.Owner = owner;
            window.SetClientSize(new(PresentationBounds.Width, PresentationBounds.Height));
        }
        catch
        {
            PresentationBounds = previous;
            throw;
        }
    }

    /// <summary>Replaces an open child's visual without retaining the former child.</summary>
    /// <param name="previous">The previously committed child.</param>
    private void ReplaceChild(UIElement? previous)
    {
        var child = Child;
        ValidateChild(child);
        UpdateLogicalChild(child);
        if (!ReferenceEquals(Child, child) || _popupRoot is not { } root)
        {
            return;
        }

        try
        {
            var focused = Input.Keyboard.FocusedElement;
            var ownedFocus = _window is { } window && focused is not null && ReferenceEquals(FindWindow(focused), window);
            root.Content = child;
            if (ownedFocus && !ReferenceEquals(FindWindow(focused), _window))
            {
                _ = Input.Keyboard.Focus(null);
            }

            if (_window is not null)
            {
                PositionSurface();
            }
        }
        catch
        {
            root.Content = previous;
            throw;
        }
    }

    /// <summary>Closes and releases the presented child.</summary>
    private void CloseSurface()
    {
        if (_window is not { } window)
        {
            return;
        }

        ReleaseSurface(window, true, CanFadeOut);
    }

    /// <summary>Detaches routing, releases content and closes the host before notifying subscribers.</summary>
    /// <param name="window">The completed transient surface.</param>
    /// <param name="notify">Whether a successful open should publish a close event.</param>
    /// <param name="fade">Whether the surface fades out and is hidden when the fade ends, instead of at once.</param>
    private void ReleaseSurface(Window window, bool notify, bool fade = false)
    {
        ReleasePopupCapture(window);
        _window = null;
        RemoveLogicalChild(window);
        RPF.Presentation.PopupPresentationRuntime.Unregister(window);
        window.Closed -= HandleSurfaceClosed;
        window.KeyDown -= HandleSurfaceKeyDown;
        var focused = Input.Keyboard.FocusedElement;
        var restoreFocus = focused is null || ReferenceEquals(FindWindow(focused), window);
        var previousFocus = _previousFocus;
        _previousFocus = null;
        if (fade)
        {
            BeginClosingFade(window);
        }
        else
        {
            DestroySurface(window);
        }

        if (restoreFocus)
        {
            _ = Input.Keyboard.Focus(null);
            if (previousFocus is not null)
            {
                _ = Input.Keyboard.Focus(previousFocus);
            }
        }

        if (!notify)
        {
            return;
        }

        OnClosed(EventArgs.Empty);
    }

    /// <summary>Synchronizes the property after a native close or owner shutdown.</summary>
    /// <param name="sender">The closing surface.</param>
    /// <param name="args">The close event.</param>
    private void HandleSurfaceClosed(object? sender, EventArgs args)
    {
        if (sender is not Window window || !ReferenceEquals(_window, window))
        {
            return;
        }

        _closeAtOnce = true;
        try
        {
            SetCurrentValue(IsOpenProperty, false);
        }
        finally
        {
            _closeAtOnce = false;
        }
    }

    /// <summary>Dismisses transient surfaces on Escape.</summary>
    /// <param name="sender">The surface receiving input.</param>
    /// <param name="args">The physical key transition.</param>
    private void HandleSurfaceKeyDown(object? sender, KeyEventArgs args)
    {
        if (args.Key != Input.Key.Escape || StaysOpen)
        {
            return;
        }

        Dismiss();
        args.Handled = true;
    }

    /// <summary>Keeps inherited context available across the independent presentation tree.</summary>
    /// <param name="sender">The context source.</param>
    /// <param name="args">The context notification.</param>
    private void HandleDataContextChanged(object? sender, DependencyPropertyChangedEventArgs args)
    {
        if (_window is not { } window)
        {
            return;
        }

        window.DataContext = DataContext;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Represents a fixed-size page with absolutely positioned children.</summary>
[Markup.ContentProperty(nameof(Children))]
public sealed partial class FixedPage : FrameworkElement, Markup.IAddChild, Markup.IUriContext, IFixedNavigate
{
    /// <summary>Identifies the attached Left property.</summary>
    public static readonly DependencyProperty LeftProperty = DependencyProperty.RegisterAttached(
        "Left",
        typeof(double),
        typeof(FixedPage),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsParentArrange));

    /// <summary>Identifies the attached Top property.</summary>
    public static readonly DependencyProperty TopProperty = DependencyProperty.RegisterAttached(
        "Top",
        typeof(double),
        typeof(FixedPage),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsParentArrange));

    /// <summary>Identifies the attached Right property.</summary>
    public static readonly DependencyProperty RightProperty = DependencyProperty.RegisterAttached(
        "Right",
        typeof(double),
        typeof(FixedPage),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsParentArrange));

    /// <summary>Identifies the attached Bottom property.</summary>
    public static readonly DependencyProperty BottomProperty = DependencyProperty.RegisterAttached(
        "Bottom",
        typeof(double),
        typeof(FixedPage),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsParentArrange));

    /// <summary>Identifies the attached NavigateUri property.</summary>
    public static readonly DependencyProperty NavigateUriProperty = DependencyProperty.RegisterAttached(
        "NavigateUri",
        typeof(Uri),
        typeof(FixedPage),
        new FrameworkPropertyMetadata(null, Hyperlink.OnNavigateUriChanged, Hyperlink.CoerceNavigateUri));

    /// <summary>Identifies the background brush.</summary>
    public static readonly DependencyProperty BackgroundProperty = Panel.BackgroundProperty.AddOwner(
        typeof(FixedPage),
        new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the page content rectangle.</summary>
    public static readonly DependencyProperty ContentBoxProperty = DependencyProperty.Register(nameof(ContentBox), typeof(Rect), typeof(FixedPage), new FrameworkPropertyMetadata(Rect.Empty));

    /// <summary>Identifies the page bleed rectangle.</summary>
    public static readonly DependencyProperty BleedBoxProperty = DependencyProperty.Register(nameof(BleedBox), typeof(Rect), typeof(FixedPage), new FrameworkPropertyMetadata(Rect.Empty));

    /// <summary>Identifies the page print ticket.</summary>
    public static readonly DependencyProperty PrintTicketProperty = DependencyProperty.RegisterAttached(nameof(PrintTicket), typeof(object), typeof(FixedPage), new FrameworkPropertyMetadata(null));

    /// <summary>Retains the page child collection after first use.</summary>
    private UIElementCollection? _children;

    /// <summary>Initializes dependency property metadata for fixed page coordinates.</summary>
    static FixedPage()
    {
        FlowDirectionProperty.OverrideMetadata(typeof(FixedPage), new FrameworkPropertyMetadata(FlowDirection.LeftToRight, FrameworkPropertyMetadataOptions.AffectsParentArrange)
        {
            CoerceValueCallback = static (_, _) => FlowDirection.LeftToRight,
        });
    }

    /// <summary>Initializes a new instance of the <see cref="FixedPage"/> class; in document mode the page does not inherit property values.</summary>
    public FixedPage() => InheritanceBehavior = XpsValidatingLoader.DocumentMode ? InheritanceBehavior.SkipAllNext : InheritanceBehavior.Default;

    /// <summary>Gets the page's visual and logical children.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public UIElementCollection Children
    {
        get
        {
            VerifyAccess();
            return _children ??= new(this, this);
        }
    }

    /// <summary>Gets or sets the page background.</summary>
    public Brush? Background { get => (Brush?)GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }

    /// <summary>Gets or sets the content rectangle.</summary>
    public Rect ContentBox { get => (Rect)GetValue(ContentBoxProperty)!; set => SetValue(ContentBoxProperty, value); }

    /// <summary>Gets or sets the bleed rectangle.</summary>
    public Rect BleedBox { get => (Rect)GetValue(BleedBoxProperty)!; set => SetValue(BleedBoxProperty, value); }

    /// <summary>Gets or sets the page print ticket.</summary>
    public object? PrintTicket { get => GetValue(PrintTicketProperty); set => SetValue(PrintTicketProperty, value); }

    Uri? Markup.IUriContext.BaseUri { get => (Uri?)GetValue(BaseUriHelper.BaseUriProperty); set => SetValue(BaseUriHelper.BaseUriProperty, value); }

    /// <inheritdoc/>
    protected internal override IEnumerator LogicalChildren => Children.GetEnumerator();

    /// <inheritdoc/>
    protected override int VisualChildrenCount => _children?.Count ?? 0;

    /// <summary>Gets the attached Left value.</summary>
    /// <param name="element">The target element.</param>
    /// <returns>The left offset.</returns>
    [TypeConverter(typeof(LengthConverter))]
    [AttachedPropertyBrowsableForChildren]
    public static double GetLeft(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(LeftProperty)!;
    }

    /// <summary>Sets the attached Left value.</summary>
    /// <param name="element">The target element.</param>
    /// <param name="value">The left offset.</param>
    public static void SetLeft(UIElement element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(LeftProperty, value);
    }

    /// <summary>Gets the attached Top value.</summary>
    /// <param name="element">The target element.</param>
    /// <returns>The top offset.</returns>
    [TypeConverter(typeof(LengthConverter))]
    [AttachedPropertyBrowsableForChildren]
    public static double GetTop(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(TopProperty)!;
    }

    /// <summary>Sets the attached Top value.</summary>
    /// <param name="element">The target element.</param>
    /// <param name="value">The top offset.</param>
    public static void SetTop(UIElement element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(TopProperty, value);
    }

    /// <summary>Gets the attached Right value.</summary>
    /// <param name="element">The target element.</param>
    /// <returns>The right offset.</returns>
    [TypeConverter(typeof(LengthConverter))]
    [AttachedPropertyBrowsableForChildren]
    public static double GetRight(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(RightProperty)!;
    }

    /// <summary>Sets the attached Right value.</summary>
    /// <param name="element">The target element.</param>
    /// <param name="value">The right offset.</param>
    public static void SetRight(UIElement element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(RightProperty, value);
    }

    /// <summary>Gets the attached Bottom value.</summary>
    /// <param name="element">The target element.</param>
    /// <returns>The bottom offset.</returns>
    [TypeConverter(typeof(LengthConverter))]
    [AttachedPropertyBrowsableForChildren]
    public static double GetBottom(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(BottomProperty)!;
    }

    /// <summary>Sets the attached Bottom value.</summary>
    /// <param name="element">The target element.</param>
    /// <param name="value">The bottom offset.</param>
    public static void SetBottom(UIElement element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(BottomProperty, value);
    }

    /// <summary>Gets the attached NavigateUri value.</summary>
    /// <param name="element">The target element.</param>
    /// <returns>The navigation destination, or null.</returns>
    [AttachedPropertyBrowsableForChildren]
    public static Uri? GetNavigateUri(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (Uri?)element.GetValue(NavigateUriProperty);
    }

    /// <summary>Sets the attached NavigateUri value.</summary>
    /// <param name="element">The target element.</param>
    /// <param name="uri">The navigation destination.</param>
    public static void SetNavigateUri(UIElement element, Uri? uri)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(NavigateUriProperty, uri);
    }

    /// <summary>Matches WPF, which acts on the mouse wheel here only in debug builds.</summary>
    /// <param name="e">The mouse wheel data.</param>
    protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
    {
        // Release builds of WPF do nothing here; the base implementation is intentionally not called.
    }

    /// <inheritdoc/>
    protected override Automation.Peers.AutomationPeer OnCreateAutomationPeer() => new Automation.Peers.FixedPageAutomationPeer(this);

    /// <inheritdoc/>
    protected override Visual GetVisualChild(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _children?.Count ?? 0);
        return _children![index];
    }

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        if (Background is not { } background)
        {
            return;
        }

        drawingContext.DrawRectangle(background, null, new(0, 0, ActualWidth, ActualHeight));
    }

    void Markup.IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value is not UIElement element)
        {
            throw new ArgumentException($"Parameter is unexpected type '{value.GetType()}'. Expected type is '{typeof(UIElement)}'.", nameof(value));
        }

        _ = Children.Add(element);
    }

    void Markup.IAddChild.AddText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        throw new ArgumentException($"'{text}' text cannot be added because text is not valid in this element.");
    }

    /// <summary>Measures children without contributing to the desired size.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>An empty desired size.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        var infiniteSize = new Size(double.PositiveInfinity, double.PositiveInfinity);
        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                enumerator.Current.Measure(infiniteSize);
            }
        }
        finally
        {
            enumerator.Dispose();
        }

        return new(0, 0);
    }

    /// <summary>Arranges children at their attached offsets.</summary>
    /// <param name="finalSize">The final size.</param>
    /// <returns>The arranged page size.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                var child = enumerator.Current;
                var desiredSize = child.DesiredSize;
                var left = GetLeft(child);
                var top = GetTop(child);
                var right = GetRight(child);
                var bottom = GetBottom(child);
                var fallbackX = double.IsNaN(right) ? 0 : finalSize.Width - desiredSize.Width - right;
                var x = double.IsNaN(left) ? fallbackX : left;
                var fallbackY = double.IsNaN(bottom) ? 0 : finalSize.Height - desiredSize.Height - bottom;
                var y = double.IsNaN(top) ? fallbackY : top;

                child.Arrange(new(x, y, desiredSize.Width, desiredSize.Height));
            }
        }
        finally
        {
            enumerator.Dispose();
        }

        return finalSize;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <summary>Panning, deferred scrolling, content offsets and scroll-changed notification for <see cref="ScrollViewer"/>.</summary>
public partial class ScrollViewer
{
    /// <summary>Identifies the scroll-changed routed event.</summary>
    public static readonly RoutedEvent ScrollChangedEvent = EventManager.RegisterRoutedEvent(
        nameof(ScrollChanged),
        RoutingStrategy.Bubble,
        typeof(ScrollChangedEventHandler),
        typeof(ScrollViewer));

    /// <summary>Identifies the ContentHorizontalOffset property.</summary>
    public static readonly DependencyProperty ContentHorizontalOffsetProperty;

    /// <summary>Identifies the ContentVerticalOffset property.</summary>
    public static readonly DependencyProperty ContentVerticalOffsetProperty;

    /// <summary>Identifies the IsDeferredScrollingEnabled attached property.</summary>
    public static readonly DependencyProperty IsDeferredScrollingEnabledProperty = DependencyProperty.RegisterAttached(
        nameof(IsDeferredScrollingEnabled),
        typeof(bool),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the PanningMode attached property.</summary>
    public static readonly DependencyProperty PanningModeProperty = DependencyProperty.RegisterAttached(
        nameof(PanningMode),
        typeof(PanningMode),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(PanningMode.None),
        static value => value is >= PanningMode.None and <= PanningMode.VerticalFirst);

    /// <summary>Identifies the PanningDeceleration attached property.</summary>
    public static readonly DependencyProperty PanningDecelerationProperty = DependencyProperty.RegisterAttached(
        nameof(PanningDeceleration),
        typeof(double),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(0.001),
        IsFiniteNonNegative);

    /// <summary>Identifies the PanningRatio attached property.</summary>
    public static readonly DependencyProperty PanningRatioProperty = DependencyProperty.RegisterAttached(
        nameof(PanningRatio),
        typeof(double),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(1.0),
        IsFiniteNonNegative);

    /// <summary>Authorizes updates to ContentHorizontalOffset.</summary>
    private static readonly DependencyPropertyKey ContentHorizontalOffsetPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ContentHorizontalOffset),
        typeof(double),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(0.0));

    /// <summary>Authorizes updates to ContentVerticalOffset.</summary>
    private static readonly DependencyPropertyKey ContentVerticalOffsetPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ContentVerticalOffset),
        typeof(double),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(0.0));

    /// <summary>The scroll metrics last reported through <see cref="ScrollChanged"/>.</summary>
    private Vector _reportedOffset;

    /// <summary>The extent last reported through <see cref="ScrollChanged"/>.</summary>
    private Size _reportedExtent;

    /// <summary>The viewport last reported through <see cref="ScrollChanged"/>.</summary>
    private Size _reportedViewport;

    /// <summary>Occurs when the scroll offset, extent or viewport changes.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "WPF 10.0 declares ScrollChanged with the ScrollChangedEventHandler delegate, so the public contract keeps it.")]
    [SuppressMessage("Design", "RCS1159", Justification = "WPF 10.0 declares ScrollChanged with the ScrollChangedEventHandler delegate, so the public contract keeps it.")]
    public event ScrollChangedEventHandler ScrollChanged
    {
        add => AddHandler(ScrollChangedEvent, value);
        remove => RemoveHandler(ScrollChangedEvent, value);
    }

    /// <summary>Gets the horizontal offset of the scrolled content.</summary>
    public double ContentHorizontalOffset => (double)GetValue(ContentHorizontalOffsetProperty)!;

    /// <summary>Gets the vertical offset of the scrolled content.</summary>
    public double ContentVerticalOffset => (double)GetValue(ContentVerticalOffsetProperty)!;

    /// <summary>Gets or sets a value indicating whether scrolling is deferred until the thumb is released.</summary>
    public bool IsDeferredScrollingEnabled
    {
        get => GetIsDeferredScrollingEnabled(this);
        set => SetIsDeferredScrollingEnabled(this, value);
    }

    /// <summary>Gets or sets how touch manipulation pans the content.</summary>
    public PanningMode PanningMode
    {
        get => GetPanningMode(this);
        set => SetPanningMode(this, value);
    }

    /// <summary>Gets or sets the rate at which touch panning decelerates.</summary>
    public double PanningDeceleration
    {
        get => GetPanningDeceleration(this);
        set => SetPanningDeceleration(this, value);
    }

    /// <summary>Gets or sets the ratio of scrolled pixels to panned pixels.</summary>
    public double PanningRatio
    {
        get => GetPanningRatio(this);
        set => SetPanningRatio(this, value);
    }

    /// <summary>Gets a value indicating whether the viewer handles keyboard scrolling itself.</summary>
    protected internal override bool HandlesScrolling => TemplatedParent is Control { HandlesScrolling: true };

    /// <summary>Gets or sets the logical scrolling provider used by the viewer.</summary>
    protected internal IScrollInfo? ScrollInfo { get; set; }

    /// <summary>Gets whether deferred scrolling is enabled on an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The attached value.</returns>
    public static bool GetIsDeferredScrollingEnabled(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsDeferredScrollingEnabledProperty)!;
    }

    /// <summary>Sets whether deferred scrolling is enabled on an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value to set.</param>
    public static void SetIsDeferredScrollingEnabled(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsDeferredScrollingEnabledProperty, value);
    }

    /// <summary>Gets the panning mode of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The attached value.</returns>
    public static PanningMode GetPanningMode(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (PanningMode)element.GetValue(PanningModeProperty)!;
    }

    /// <summary>Sets the panning mode of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="panningMode">The value to set.</param>
    public static void SetPanningMode(DependencyObject element, PanningMode panningMode)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(PanningModeProperty, panningMode);
    }

    /// <summary>Gets the panning deceleration of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The attached value.</returns>
    public static double GetPanningDeceleration(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(PanningDecelerationProperty)!;
    }

    /// <summary>Sets the panning deceleration of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value to set.</param>
    public static void SetPanningDeceleration(DependencyObject element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(PanningDecelerationProperty, value);
    }

    /// <summary>Gets the panning ratio of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The attached value.</returns>
    public static double GetPanningRatio(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(PanningRatioProperty)!;
    }

    /// <summary>Sets the panning ratio of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value to set.</param>
    public static void SetPanningRatio(DependencyObject element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(PanningRatioProperty, value);
    }

    /// <summary>Re-measures the viewer so that it picks up changed scroll metrics.</summary>
    public void InvalidateScrollInfo()
    {
        if (Template is not null && ScrollInfo is not null && !SyncScrollInfo())
        {
            return;
        }

        InvalidateMeasure();
    }

    /// <summary>Raises <see cref="ScrollChanged"/>.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnScrollChanged(ScrollChangedEventArgs e) => RaiseEvent(e);

    /// <summary>Validates that a panning value is finite and not negative.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True when valid.</returns>
    private static bool IsFiniteNonNegative(object? value) => value is double number && double.IsFinite(number) && number >= 0;

    /// <summary>Publishes content offsets and raises <see cref="ScrollChanged"/> when the metrics moved.</summary>
    private void NotifyScrollMetrics()
    {
        SetValue(ContentHorizontalOffsetPropertyKey, HorizontalOffset);
        SetValue(ContentVerticalOffsetPropertyKey, VerticalOffset);
        var offset = new Vector(HorizontalOffset, VerticalOffset);
        var extent = new Size(ExtentWidth, ExtentHeight);
        var viewport = new Size(ViewportWidth, ViewportHeight);
        if (offset == _reportedOffset && extent == _reportedExtent && viewport == _reportedViewport)
        {
            return;
        }

        var args = new ScrollChangedEventArgs(
            offset,
            offset - _reportedOffset,
            extent,
            new Vector(extent.Width - _reportedExtent.Width, extent.Height - _reportedExtent.Height),
            viewport,
            new Vector(viewport.Width - _reportedViewport.Width, viewport.Height - _reportedViewport.Height))
        {
            RoutedEvent = ScrollChangedEvent,
            Source = this,
        };
        _reportedOffset = offset;
        _reportedExtent = extent;
        _reportedViewport = viewport;
        OnScrollChanged(args);
    }
}

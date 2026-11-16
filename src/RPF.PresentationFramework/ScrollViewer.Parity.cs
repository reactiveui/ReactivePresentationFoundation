// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ScrollViewer.cs.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls;

/// <content>Panning, deferred scrolling, content offsets and the scroll-changed notification.</content>
public partial class ScrollViewer
{
    /// <summary>Identifies the scroll-changed routed event.</summary>
    public static readonly RoutedEvent ScrollChangedEvent = EventManager.RegisterRoutedEvent(
        nameof(ScrollChanged),
        RoutingStrategy.Bubble,
        typeof(ScrollChangedEventHandler),
        typeof(ScrollViewer));

    /// <summary>Identifies the ContentVerticalOffset property.</summary>
    public static readonly DependencyProperty ContentVerticalOffsetProperty;

    /// <summary>Identifies the ContentHorizontalOffset property.</summary>
    public static readonly DependencyProperty ContentHorizontalOffsetProperty;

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
        new FrameworkPropertyMetadata(PanningMode.None, OnPanningModeChanged));

    /// <summary>Identifies the PanningDeceleration attached property.</summary>
    public static readonly DependencyProperty PanningDecelerationProperty = DependencyProperty.RegisterAttached(
        nameof(PanningDeceleration),
        typeof(double),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(0.001),
        CheckFiniteNonNegative);

    /// <summary>Identifies the PanningRatio attached property.</summary>
    public static readonly DependencyProperty PanningRatioProperty = DependencyProperty.RegisterAttached(
        nameof(PanningRatio),
        typeof(double),
        typeof(ScrollViewer),
        new FrameworkPropertyMetadata(1D),
        CheckFiniteNonNegative);

    /// <summary>Authorizes updates to ContentVerticalOffset.</summary>
    private static readonly DependencyPropertyKey ContentVerticalOffsetPropertyKey = RegisterReadOnlyDouble(nameof(ContentVerticalOffset));

    /// <summary>Authorizes updates to ContentHorizontalOffset.</summary>
    private static readonly DependencyPropertyKey ContentHorizontalOffsetPropertyKey = RegisterReadOnlyDouble(nameof(ContentHorizontalOffset));

    /// <summary>Occurs when the offsets, the extent or the viewport of the content change.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "WPF 10.0 declares ScrollChanged with the ScrollChangedEventHandler delegate, so the public contract keeps it.")]
    [SuppressMessage("Design", "RCS1159", Justification = "WPF 10.0 declares ScrollChanged with the ScrollChangedEventHandler delegate, so the public contract keeps it.")]
    public event ScrollChangedEventHandler ScrollChanged
    {
        add => AddHandler(ScrollChangedEvent, value);
        remove => RemoveHandler(ScrollChangedEvent, value);
    }

    /// <summary>Gets the vertical offset of the content, which unlike <see cref="VerticalOffset"/> does not follow a deferred thumb drag.</summary>
    public double ContentVerticalOffset
    {
        get => (double)GetValue(ContentVerticalOffsetProperty)!;
        private set => SetValue(ContentVerticalOffsetPropertyKey, value);
    }

    /// <summary>Gets the horizontal offset of the content, which unlike <see cref="HorizontalOffset"/> does not follow a deferred thumb drag.</summary>
    public double ContentHorizontalOffset
    {
        get => (double)GetValue(ContentHorizontalOffsetProperty)!;
        private set => SetValue(ContentHorizontalOffsetPropertyKey, value);
    }

    /// <summary>Gets or sets a value indicating whether the content stays where it is while the thumb is dragged, and scrolls when it is released.</summary>
    public bool IsDeferredScrollingEnabled
    {
        get => (bool)GetValue(IsDeferredScrollingEnabledProperty)!;
        set => SetValue(IsDeferredScrollingEnabledProperty, value);
    }

    /// <summary>Gets or sets how touch manipulation pans the content.</summary>
    public PanningMode PanningMode
    {
        get => (PanningMode)GetValue(PanningModeProperty)!;
        set => SetValue(PanningModeProperty, value);
    }

    /// <summary>Gets or sets the rate at which touch panning decelerates, in device-independent units per square millisecond.</summary>
    public double PanningDeceleration
    {
        get => (double)GetValue(PanningDecelerationProperty)!;
        set => SetValue(PanningDecelerationProperty, value);
    }

    /// <summary>Gets or sets the ratio of scrolled distance to panned distance.</summary>
    public double PanningRatio
    {
        get => (double)GetValue(PanningRatioProperty)!;
        set => SetValue(PanningRatioProperty, value);
    }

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

    /// <summary>Raises <see cref="ScrollChanged"/>.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnScrollChanged(ScrollChangedEventArgs e) => RaiseEvent(e);

    /// <summary>Validates that a panning value is not negative and not infinite.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True when valid.</returns>
    private static bool CheckFiniteNonNegative(object? value) =>
        value is double number && Primitives.ScrollDoubleUtil.GreaterThanOrClose(number, 0) && !double.IsInfinity(number);

    /// <summary>Applies a new panning mode to a scroll viewer.</summary>
    /// <param name="d">The element.</param>
    /// <param name="e">The property change.</param>
    private static void OnPanningModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => (d as ScrollViewer)?.OnPanningModeChanged();

    /// <summary>Enables manipulation on a viewer with a template while panning is on, as WPF does; RPF does not pan by touch yet.</summary>
    private void OnPanningModeChanged()
    {
        if (TemplateRoot is null)
        {
            return;
        }

        InvalidateProperty(IsManipulationEnabledProperty);
        if (PanningMode == PanningMode.None)
        {
            return;
        }

        SetCurrentValue(IsManipulationEnabledProperty, true);
    }
}

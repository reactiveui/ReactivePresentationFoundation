// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Markup;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Arranges tool bars in bands, where each band is a row of tool bars along the tray orientation.</summary>
[ContentProperty("ToolBars")]
public class ToolBarTray : FrameworkElement, IAddChild
{
    /// <summary>Identifies the Background dependency property.</summary>
    public static readonly DependencyProperty BackgroundProperty = DependencyProperty.Register(
        nameof(Background),
        typeof(Brush),
        typeof(ToolBarTray),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the IsLocked attached dependency property, which locks the tool bars of a tray from being moved.</summary>
    public static readonly DependencyProperty IsLockedProperty = DependencyProperty.RegisterAttached(
        nameof(IsLocked),
        typeof(bool),
        typeof(ToolBarTray),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Identifies the Orientation dependency property, which the tray passes to its tool bars.</summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
        nameof(Orientation),
        typeof(Orientation),
        typeof(ToolBarTray),
        new FrameworkPropertyMetadata(Orientation.Horizontal, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>The tool bars of the tray, which are its visual and logical children, created on first use.</summary>
    private ToolBarCollection? _toolBars;

    /// <summary>Gets or sets the brush that paints the background of the tray.</summary>
    public Brush? Background
    {
        get => (Brush?)GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    /// <summary>Gets or sets a value that indicates whether the tool bars of the tray are locked.</summary>
    public bool IsLocked
    {
        get => (bool)GetValue(IsLockedProperty)!;
        set => SetValue(IsLockedProperty, value);
    }

    /// <summary>Gets or sets the orientation of the tray, which the tool bars follow.</summary>
    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty)!;
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>Gets the tool bars of the tray.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public Collection<ToolBar> ToolBars => Bars;

    /// <summary>Gets the logical children, which are the tool bars of the tray.</summary>
    protected internal override IEnumerator LogicalChildren => ((IEnumerable)Bars).GetEnumerator();

    /// <summary>Gets the tool bars, creating the collection on first use so that it does not capture the tray during construction.</summary>
    private ToolBarCollection Bars => _toolBars ??= new(this);

    /// <summary>Gets a value that indicates whether the tool bars of an element are locked.</summary>
    /// <param name="element">The element.</param>
    /// <returns>True when the tool bars are locked.</returns>
    public static bool GetIsLocked(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsLockedProperty)!;
    }

    /// <summary>Sets whether the tool bars of an element are locked.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">True to lock the tool bars.</param>
    public static void SetIsLocked(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsLockedProperty, value);
    }

    /// <summary>Adds a tool bar to the tray.</summary>
    /// <param name="value">The tool bar.</param>
    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value is not ToolBar toolBar)
        {
            throw new ArgumentException("A ToolBarTray can only contain ToolBar children.", nameof(value));
        }

        Bars.Add(toolBar);
    }

    /// <summary>Rejects text, since a tool bar tray has no text content.</summary>
    /// <param name="text">The text.</param>
    void IAddChild.AddText(string text) =>
        throw new InvalidOperationException("A ToolBarTray cannot contain text.");

    /// <summary>Registers a tool bar that was added to the tray as a visual child.</summary>
    /// <param name="toolBar">The tool bar.</param>
    internal void OnToolBarAdded(ToolBar toolBar)
    {
        AddVisualChild(toolBar);
        InvalidateMeasure();
    }

    /// <summary>Unregisters a tool bar that was removed from the tray.</summary>
    /// <param name="toolBar">The tool bar.</param>
    internal void OnToolBarRemoved(ToolBar toolBar)
    {
        RemoveVisualChild(toolBar);
        InvalidateMeasure();
    }

    /// <summary>Measures the tool bars band by band and returns the size of the bands.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The desired size of the tray.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF FrameworkElement override parameter name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF FrameworkElement override parameter name.")]
    protected override Size MeasureOverride(Size constraint)
    {
        var horizontal = Orientation == Orientation.Horizontal;
        var widestBand = 0D;
        var stackedBands = 0D;
        foreach (var band in GetBands())
        {
            var bandLength = 0D;
            var bandThickness = 0D;
            foreach (var toolBar in band)
            {
                toolBar.SetToolBarOrientation(Orientation);
                toolBar.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
                var size = toolBar.DesiredSize;
                bandLength += horizontal ? size.Width : size.Height;
                bandThickness = Math.Max(bandThickness, horizontal ? size.Height : size.Width);
            }

            widestBand = Math.Max(widestBand, bandLength);
            stackedBands += bandThickness;
        }

        return horizontal ? new(widestBand, stackedBands) : new(stackedBands, widestBand);
    }

    /// <summary>Arranges each band of tool bars, stacking the bands across the tray.</summary>
    /// <param name="arrangeSize">The allocated size.</param>
    /// <returns>The size that was arranged.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF FrameworkElement override parameter name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF FrameworkElement override parameter name.")]
    protected override Size ArrangeOverride(Size arrangeSize)
    {
        var horizontal = Orientation == Orientation.Horizontal;
        var offset = 0D;
        foreach (var band in GetBands())
        {
            var bandThickness = 0D;
            foreach (var toolBar in band)
            {
                var size = toolBar.DesiredSize;
                bandThickness = Math.Max(bandThickness, horizontal ? size.Height : size.Width);
            }

            var position = 0D;
            foreach (var toolBar in band)
            {
                var size = toolBar.DesiredSize;
                Rect bounds = horizontal
                    ? new(position, offset, size.Width, bandThickness)
                    : new(offset, position, bandThickness, size.Height);
                toolBar.Arrange(bounds);
                position += horizontal ? size.Width : size.Height;
            }

            offset += bandThickness;
        }

        return arrangeSize;
    }

    /// <summary>Gets a visual child of the tray, which is a tool bar.</summary>
    /// <param name="index">The index of the child.</param>
    /// <returns>The visual child.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Maintainability", "SST1181", Justification = "WPF 10.0.13 declares this protected override on ToolBarTray, so the public surface must keep it.")]
    protected override Visual GetVisualChild(int index) => base.GetVisualChild(index);

    /// <summary>Draws the background of the tray.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF UIElement override parameter name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF UIElement override parameter name.")]
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        if (Background is not { } brush)
        {
            return;
        }

        drawingContext.DrawRectangle(brush, null, new(RenderSize));
    }

    /// <summary>Groups the tool bars into bands ordered by band and then by position within the band.</summary>
    /// <returns>The bands, each a list of tool bars.</returns>
    private List<List<ToolBar>> GetBands()
    {
        List<ToolBar> ordered = [.. Bars];
        ordered.Sort(static (left, right) =>
            left.Band != right.Band ? left.Band.CompareTo(right.Band) : left.BandIndex.CompareTo(right.BandIndex));

        List<List<ToolBar>> bands = [];
        foreach (var toolBar in ordered)
        {
            if (bands.Count == 0 || bands[^1][0].Band != toolBar.Band)
            {
                bands.Add([]);
            }

            bands[^1].Add(toolBar);
        }

        return bands;
    }
}

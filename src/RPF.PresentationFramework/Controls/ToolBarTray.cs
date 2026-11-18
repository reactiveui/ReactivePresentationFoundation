// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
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
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the Orientation dependency property, which the tray passes to its tool bars.</summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
        nameof(Orientation),
        typeof(Orientation),
        typeof(ToolBarTray),
        new FrameworkPropertyMetadata(Orientation.Horizontal, FrameworkPropertyMetadataOptions.AffectsMeasure, OnOrientationChanged));

    /// <summary>The thickness of each band of the last measure, in the order of the bands.</summary>
    private readonly List<double> _bandThicknesses = [];

    /// <summary>The tool bars of the tray, which are its visual and logical children, created on first use.</summary>
    private ToolBarCollection? _toolBars;

    /// <summary>Initializes static members of the <see cref="ToolBarTray"/> class.</summary>
    static ToolBarTray()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ToolBarTray), new FrameworkPropertyMetadata(typeof(ToolBarTray)));
        KeyboardNavigation.ControlTabNavigationProperty.OverrideMetadata(typeof(ToolBarTray), new FrameworkPropertyMetadata(KeyboardNavigationMode.Cycle));
    }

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
        AddLogicalChild(toolBar);
        AddVisualChild(toolBar);
        toolBar.UpdateOrientation();
        InvalidateMeasure();
    }

    /// <summary>Unregisters a tool bar that was removed from the tray.</summary>
    /// <param name="toolBar">The tool bar.</param>
    internal void OnToolBarRemoved(ToolBar toolBar)
    {
        RemoveVisualChild(toolBar);
        RemoveLogicalChild(toolBar);
        toolBar.UpdateOrientation();
        InvalidateMeasure();
    }

    /// <summary>Measures the tool bars band by band, giving each tool bar the length that is left after the shortest lengths of the others.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The desired size of the tray.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        var horizontal = Orientation == Orientation.Horizontal;
        var desiredSize = default(Size);
        _bandThicknesses.Clear();
        foreach (var band in GetBands())
        {
            var (bandLength, bandThickness) = MeasureBand(band, horizontal, horizontal ? availableSize.Width : availableSize.Height);
            _bandThicknesses.Add(bandThickness);
            desiredSize = horizontal
                ? new(Math.Max(desiredSize.Width, bandLength), desiredSize.Height + bandThickness)
                : new(desiredSize.Width + bandThickness, Math.Max(desiredSize.Height, bandLength));
        }

        return desiredSize;
    }

    /// <summary>Arranges each band of tool bars, stacking the bands across the tray.</summary>
    /// <param name="finalSize">The allocated size.</param>
    /// <returns>The size that was arranged.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var horizontal = Orientation == Orientation.Horizontal;
        var offset = 0D;
        var bandIndex = 0;
        foreach (var band in GetBands())
        {
            var bandThickness = bandIndex < _bandThicknesses.Count ? _bandThicknesses[bandIndex] : 0D;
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
            bandIndex++;
        }

        return finalSize;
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

    /// <summary>Measures the tool bars of a band, each with the length that is left after the shortest lengths of the tool bars that follow it.</summary>
    /// <param name="band">The tool bars of the band.</param>
    /// <param name="horizontal">Whether the tray lays its bands out horizontally.</param>
    /// <param name="availableLength">The length that is available along the band.</param>
    /// <returns>The length and the thickness of the band.</returns>
    private static (double Length, double Thickness) MeasureBand(List<ToolBar> band, bool horizontal, double availableLength)
    {
        // The length that is left is the available length less the shortest lengths of the tool bars of the band.
        var remainingLength = availableLength;
        foreach (var toolBar in band)
        {
            remainingLength -= toolBar.MinLength;
            if (remainingLength < 0)
            {
                remainingLength = 0;
                break;
            }
        }

        var thickness = 0D;
        var length = 0D;
        foreach (var toolBar in band)
        {
            remainingLength += toolBar.MinLength;
            toolBar.Measure(horizontal ? new(remainingLength, double.PositiveInfinity) : new(double.PositiveInfinity, remainingLength));
            var size = toolBar.DesiredSize;
            var toolBarLength = horizontal ? size.Width : size.Height;
            thickness = Math.Max(thickness, horizontal ? size.Height : size.Width);
            length += toolBarLength;
            remainingLength = Math.Max(0, remainingLength - toolBarLength);
        }

        return (length, thickness);
    }

    /// <summary>Gives the tool bars the orientation of the tray again when it changes.</summary>
    /// <param name="d">The tray.</param>
    /// <param name="e">The change.</param>
    private static void OnOrientationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        foreach (var toolBar in ((ToolBarTray)d).Bars)
        {
            toolBar.UpdateOrientation();
        }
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

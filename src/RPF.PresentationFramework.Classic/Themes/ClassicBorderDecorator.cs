// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Classic/Microsoft/Windows/Themes/ClassicBorderDecorator.cs.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>
/// Draws the borders of the Classic theme around its child: raised and sunken bevels, etched frames, separator lines, tab shapes and
/// the ring of a radio button, in the system colors or in shades derived from the background.
/// </summary>
public sealed partial class ClassicBorderDecorator : Decorator
{
    /// <summary>Identifies the <see cref="Background"/> dependency property.</summary>
    public static readonly DependencyProperty BackgroundProperty = Panel.BackgroundProperty.AddOwner(
        typeof(ClassicBorderDecorator),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Journal, BorderBrushesChanged));

    /// <summary>Identifies the <see cref="BorderStyle"/> dependency property.</summary>
    public static readonly DependencyProperty BorderStyleProperty = DependencyProperty.Register(
        nameof(BorderStyle),
        typeof(ClassicBorderStyle),
        typeof(ClassicBorderDecorator),
        new FrameworkPropertyMetadata(
            ClassicBorderStyle.Raised,
            FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange,
            BorderBrushesChanged),
        IsValidBorderStyle);

    /// <summary>Identifies the <see cref="BorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty BorderBrushProperty;

    /// <summary>Identifies the <see cref="BorderThickness"/> dependency property.</summary>
    public static readonly DependencyProperty BorderThicknessProperty = DependencyProperty.Register(
        nameof(BorderThickness),
        typeof(Thickness),
        typeof(ClassicBorderDecorator),
        new FrameworkPropertyMetadata(
            default(Thickness),
            FrameworkPropertyMetadataOptions.AffectsArrange | FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
        IsValidBorderThickness);

    /// <summary>The number of lines of a thin border.</summary>
    private const double OneLine = 1;

    /// <summary>The number of lines of a bevel, and of a border in a brush of its own: one line and one for moving pressed content.</summary>
    private const double TwoLines = 2;

    /// <summary>The number of lines of a raised button border: the bevel and the focus frame.</summary>
    private const double ThreeLines = 3;

    /// <summary>The number of lines each border style is made of, by style. A radio button has no lines.</summary>
    private static readonly double[] StyleLines =
    [
        OneLine, ThreeLines, ThreeLines, ThreeLines, TwoLines, TwoLines, OneLine, OneLine, TwoLines, TwoLines, TwoLines, TwoLines, OneLine, OneLine, TwoLines, TwoLines, 0,
    ];

    /// <summary>The shades of the system: light, lighter, dark and darker.</summary>
    private static readonly Brush[] SystemShades =
    [
        SystemColors.ControlLightBrush, SystemColors.ControlLightLightBrush, SystemColors.ControlDarkBrush, SystemColors.ControlDarkDarkBrush,
    ];

    /// <summary>Stores the shades derived from the background; null while the shades of the system are used.</summary>
    private SolidColorBrush[] _customShades;

    /// <summary>Initializes static members of the <see cref="ClassicBorderDecorator"/> class.</summary>
    static ClassicBorderDecorator()
    {
        // The default of the border brush is the marker brush, which exists once the property initializers have run.
        BorderBrushProperty = DependencyProperty.Register(
            nameof(BorderBrush),
            typeof(Brush),
            typeof(ClassicBorderDecorator),
            new FrameworkPropertyMetadata(ClassicBorderBrush, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Journal));
        SnapsToDevicePixelsProperty.OverrideMetadata(typeof(ClassicBorderDecorator), new FrameworkPropertyMetadata(true));
    }

    /// <summary>The shades a border is drawn in.</summary>
    private enum Shade
    {
        /// <summary>The light shade, which is the control color itself.</summary>
        Light,

        /// <summary>The lighter shade.</summary>
        LightLight,

        /// <summary>The dark shade.</summary>
        Dark,

        /// <summary>The darker shade.</summary>
        DarkDark,
    }

    /// <summary>Gets the brush that stands for the borders of the Classic theme: while it is the border brush, the border is drawn in the style of <see cref="BorderStyle"/>.</summary>
    public static Brush ClassicBorderBrush { get; } = CreateClassicBorderBrush();

    /// <summary>Gets or sets the brush that fills the area inside the border. A solid color other than the system control color also colors the bevels.</summary>
    public Brush Background
    {
        get => (Brush)GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    /// <summary>Gets or sets the style of the border.</summary>
    /// <exception cref="ArgumentException">The value is no border style.</exception>
    public ClassicBorderStyle BorderStyle
    {
        get => (ClassicBorderStyle)GetValue(BorderStyleProperty);
        set => SetValue(BorderStyleProperty, value);
    }

    /// <summary>Gets or sets the brush of the border. Any brush but <see cref="ClassicBorderBrush"/> draws a plain border, except for tabs and radio buttons.</summary>
    public Brush BorderBrush
    {
        get => (Brush)GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>Gets or sets the thickness of the whole border, which the lines of the style share.</summary>
    /// <exception cref="ArgumentException">A side is negative, infinite or not a number.</exception>
    public Thickness BorderThickness
    {
        get => (Thickness)GetValue(BorderThicknessProperty);
        set => SetValue(BorderThicknessProperty, value);
    }

    /// <summary>Measures the child inside the border.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The size of the child plus the border; a border that does not fit a dimension is left out of it.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        var border = BorderThickness;
        var borderWidth = border.Left + border.Right;
        var borderHeight = border.Top + border.Bottom;
        if (Child is not { } child)
        {
            return new(Math.Min(borderWidth, constraint.Width), Math.Min(borderHeight, constraint.Height));
        }

        var fitsWidth = constraint.Width >= borderWidth;
        var fitsHeight = constraint.Height >= borderHeight;
        child.Measure(new(fitsWidth ? constraint.Width - borderWidth : 0, fitsHeight ? constraint.Height - borderHeight : 0));
        var desired = child.DesiredSize;
        return new(desired.Width + (fitsWidth ? borderWidth : 0), desired.Height + (fitsHeight ? borderHeight : 0));
    }

    /// <summary>Arranges the child inside the border; a pressed style moves it one unit right and down.</summary>
    /// <param name="arrangeSize">The size the parent gives the decorator.</param>
    /// <returns>The same size.</returns>
    protected override Size ArrangeOverride(Size arrangeSize)
    {
        if (Child is not { } child)
        {
            return arrangeSize;
        }

        var border = BorderThickness;
        var borderWidth = border.Left + border.Right;
        var borderHeight = border.Top + border.Bottom;
        if (arrangeSize.Width < borderWidth || arrangeSize.Height < borderHeight)
        {
            child.Arrange(default);
            return arrangeSize;
        }

        var shift = BorderStyle is ClassicBorderStyle.RaisedPressed or ClassicBorderStyle.ThinPressed or ClassicBorderStyle.AltPressed ? 1 : 0;
        child.Arrange(new(border.Left + shift, border.Top + shift, arrangeSize.Width - borderWidth, arrangeSize.Height - borderHeight));
        return arrangeSize;
    }

    /// <summary>Draws the border and the background.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        var style = BorderStyle;
        var bounds = new Rect(0, 0, ActualWidth, ActualHeight);
        if (style == ClassicBorderStyle.RadioButton)
        {
            DrawRadioButtonBorder(drawingContext, bounds);
            return;
        }

        var borderThickness = BorderThickness;
        var lines = ReferenceEquals(BorderBrush, ClassicBorderBrush) ? StyleLines[(int)style] : TwoLines;
        var line = new Thickness(borderThickness.Left / lines, borderThickness.Top / lines, borderThickness.Right / lines, borderThickness.Bottom / lines);
        bounds = DrawStyledBorder(drawingContext, style, line, bounds);
        if (Background is { } background && bounds.Width > 0 && bounds.Height > 0)
        {
            drawingContext.DrawRectangle(background, null, bounds);
        }

        if (!SnapsToDevicePixels)
        {
            return;
        }

        VisualXSnappingGuidelines ??= CreateGuidelines(RenderSize.Width, line.Left, line.Right, (int)lines);
        VisualYSnappingGuidelines ??= CreateGuidelines(RenderSize.Height, line.Top, line.Bottom, (int)lines);
    }

    /// <summary>Creates the brush that stands for the borders of the Classic theme.</summary>
    /// <returns>A frozen brush that is only ever compared, never drawn.</returns>
    private static SolidColorBrush CreateClassicBorderBrush()
    {
        var brush = new SolidColorBrush();
        brush.Freeze();
        return brush;
    }

    /// <summary>Determines whether a value is a border style.</summary>
    /// <param name="o">The value.</param>
    /// <returns>Whether the value can be set.</returns>
    private static bool IsValidBorderStyle(object o) => (ClassicBorderStyle)o is >= ClassicBorderStyle.None and <= ClassicBorderStyle.RadioButton;

    /// <summary>Determines whether a thickness has sides that are neither negative nor infinite nor not a number.</summary>
    /// <param name="o">The thickness.</param>
    /// <returns>Whether the thickness can be set.</returns>
    private static bool IsValidBorderThickness(object o)
    {
        var thickness = (Thickness)o;
        return IsValidSide(thickness.Left) && IsValidSide(thickness.Right) && IsValidSide(thickness.Top) && IsValidSide(thickness.Bottom);
    }

    /// <summary>Determines whether one side of a thickness is a finite number that is not negative.</summary>
    /// <param name="side">The side.</param>
    /// <returns>Whether the side is valid.</returns>
    private static bool IsValidSide(double side) => side >= 0 && !double.IsPositiveInfinity(side);

    /// <summary>Determines whether a style draws a tab.</summary>
    /// <param name="style">The style.</param>
    /// <returns>Whether the style is one of the four tab styles.</returns>
    private static bool IsTabStyle(ClassicBorderStyle style) =>
        style is ClassicBorderStyle.TabLeft or ClassicBorderStyle.TabTop or ClassicBorderStyle.TabRight or ClassicBorderStyle.TabBottom;

    /// <summary>Creates the guidelines that keep each line of a border on whole pixels: the edges of every line, from both ends.</summary>
    /// <param name="length">The length of the decorator along the axis.</param>
    /// <param name="near">The thickness of a line at the near end.</param>
    /// <param name="far">The thickness of a line at the far end.</param>
    /// <param name="steps">The number of lines.</param>
    /// <returns>The guidelines.</returns>
    private static DoubleCollection CreateGuidelines(double length, double near, double far, int steps)
    {
        var guidelines = new DoubleCollection();
        for (var step = 0; step <= steps; step++)
        {
            guidelines.Add(step * near);
            guidelines.Add(length - (step * far));
        }

        return guidelines;
    }

    /// <summary>
    /// Chooses the shades again when the background or the style changes: a solid, visible background other than the system control
    /// color colors the bevels, except for the sunken style and the radio button, which always use the shades of the system.
    /// </summary>
    /// <param name="d">The decorator.</param>
    /// <param name="e">The change.</param>
    private static void BorderBrushesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var decorator = (ClassicBorderDecorator)d;
        decorator._tabCache = null;
        decorator.UpdateCustomShades();
        decorator.VisualXSnappingGuidelines = null;
        decorator.VisualYSnappingGuidelines = null;
    }

    /// <summary>Draws the border: the focus frame of a focused or pressed button, then the style, or a plain border in a brush of its own.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="style">The style.</param>
    /// <param name="line">The thickness of one line of the style.</param>
    /// <param name="bounds">The bounds of the decorator.</param>
    /// <returns>The bounds inside the border.</returns>
    private Rect DrawStyledBorder(DrawingContext dc, ClassicBorderStyle style, Thickness line, Rect bounds)
    {
        if (style is ClassicBorderStyle.RaisedFocused or ClassicBorderStyle.RaisedPressed)
        {
            bounds = DrawBorder(SystemColors.WindowFrameBrush, line, dc, bounds);
        }

        var borderBrush = BorderBrush;
        return ReferenceEquals(borderBrush, ClassicBorderBrush) || IsTabStyle(style)
            ? Drawers[(int)style](this, dc, line, bounds)
            : DrawBorder(borderBrush, BorderThickness, dc, bounds);
    }

    /// <summary>Derives the shades from the background, or returns to the shades of the system.</summary>
    private void UpdateCustomShades()
    {
        if (BorderStyle is ClassicBorderStyle.Sunken or ClassicBorderStyle.RadioButton
            || Background is not SolidColorBrush { Color: { A: > 0 } color } control
            || color == SystemColors.ControlColor)
        {
            _customShades = null;
            return;
        }

        if (_customShades is not null && color == _customShades[(int)Shade.Light].Color)
        {
            return;
        }

        var dark = ClassicShades.Darken(color);
        var frame = SystemColors.WindowFrameColor;
        var darkDark = Color.FromArgb(Average(dark.A, frame.A), Average(dark.R, frame.R), Average(dark.G, frame.G), Average(dark.B, frame.B));
        _customShades = [control, new(ClassicShades.Lighten(color)), new(dark), new(darkDark)];
    }

    /// <summary>Gets the brush of a shade: derived from the background, else of the system.</summary>
    /// <param name="shade">The shade.</param>
    /// <returns>The brush.</returns>
    private Brush ShadeBrush(Shade shade) => _customShades is { } custom ? custom[(int)shade] : SystemShades[(int)shade];
}

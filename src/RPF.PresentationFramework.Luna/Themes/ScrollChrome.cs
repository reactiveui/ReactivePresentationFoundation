// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Luna/Microsoft/Windows/Themes/ScrollChrome.cs.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>
/// Draws the Luna look of the parts of a scroll bar: a rounded frame of two lines around a soft fill, above a shadow, with four gripper
/// lines on a thumb or an arrow on an arrow button, in the blue, olive or silver color scheme.
/// </summary>
public sealed partial class ScrollChrome : FrameworkElement
{
    /// <summary>Identifies the <see cref="ThemeColor"/> dependency property.</summary>
    public static readonly DependencyProperty ThemeColorProperty = ButtonChrome.ThemeColorProperty.AddOwner(
        typeof(ScrollChrome),
        new FrameworkPropertyMetadata(ThemeColor.NormalColor, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="HasOuterBorder"/> dependency property.</summary>
    public static readonly DependencyProperty HasOuterBorderProperty = DependencyProperty.Register(
        nameof(HasOuterBorder),
        typeof(bool),
        typeof(ScrollChrome),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the scroll glyph attached dependency property.</summary>
    public static readonly DependencyProperty ScrollGlyphProperty = DependencyProperty.RegisterAttached(
        nameof(ScrollGlyph),
        typeof(ScrollGlyph),
        typeof(ScrollChrome),
        new FrameworkPropertyMetadata(ScrollGlyph.None, FrameworkPropertyMetadataOptions.AffectsRender),
        ScrollChromeParts.IsValidScrollGlyph);

    /// <summary>Identifies the <see cref="Padding"/> dependency property.</summary>
    public static readonly DependencyProperty PaddingProperty = Control.PaddingProperty.AddOwner(typeof(ScrollChrome));

    /// <summary>Identifies the <see cref="RenderMouseOver"/> dependency property.</summary>
    public static readonly DependencyProperty RenderMouseOverProperty = ButtonChrome.RenderMouseOverProperty.AddOwner(
        typeof(ScrollChrome),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="RenderPressed"/> dependency property.</summary>
    public static readonly DependencyProperty RenderPressedProperty = ButtonChrome.RenderPressedProperty.AddOwner(
        typeof(ScrollChrome),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>The smallest size in which a frame line is drawn; the corner radius of the outer line; also how far the shadow starts below the frame.</summary>
    private const double TwoUnits = 2;

    /// <summary>The corner radius of the inner line.</summary>
    private const double InnerRadius = 1.5;

    /// <summary>The corner radius of the shadow.</summary>
    private const double ShadowRadius = 3;

    /// <summary>Draws the arrow and keeps its place until the chrome is laid out again.</summary>
    private readonly ScrollArrowPlacement _arrow = new();

    /// <summary>Initializes static members of the <see cref="ScrollChrome"/> class: a change of the enabled state draws the chrome again.</summary>
    static ScrollChrome() =>
        IsEnabledProperty.OverrideMetadata(typeof(ScrollChrome), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Gets or sets the color scheme of the chrome: blue, olive or silver.</summary>
    /// <exception cref="ArgumentException">The value is no color scheme.</exception>
    public ThemeColor ThemeColor
    {
        get => (ThemeColor)GetValue(ThemeColorProperty);
        set => SetValue(ThemeColorProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the chrome has its white outer line and its shadow. The silver color scheme always
    /// draws its outer line, and has no shadow unless the chrome is disabled.
    /// </summary>
    public bool HasOuterBorder
    {
        get => (bool)GetValue(HasOuterBorderProperty);
        set => SetValue(HasOuterBorderProperty, value);
    }

    /// <summary>Gets or sets the space kept free around the frame. Padding that nothing set is not applied.</summary>
    public Thickness Padding
    {
        get => (Thickness)GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the chrome is drawn as if the pointer were over it.</summary>
    public bool RenderMouseOver
    {
        get => (bool)GetValue(RenderMouseOverProperty);
        set => SetValue(RenderMouseOverProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the chrome is drawn pressed.</summary>
    public bool RenderPressed
    {
        get => (bool)GetValue(RenderPressedProperty);
        set => SetValue(RenderPressedProperty, value);
    }

    /// <summary>Gets the glyph of this chrome.</summary>
    private ScrollGlyph ScrollGlyph => (ScrollGlyph)GetValue(ScrollGlyphProperty);

    /// <summary>Gets the colors of the color scheme.</summary>
    private ScrollPalette Palette
    {
        get
        {
            var themeColor = ThemeColor;
            if (themeColor == ThemeColor.Metallic)
            {
                return Silver;
            }

            return themeColor == ThemeColor.Homestead ? Olive : Blue;
        }
    }

    /// <summary>Gets the glyph an element shows.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The glyph.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static ScrollGlyph GetScrollGlyph(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (ScrollGlyph)element.GetValue(ScrollGlyphProperty);
    }

    /// <summary>Sets the glyph an element shows.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The glyph.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetScrollGlyph(DependencyObject element, ScrollGlyph value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ScrollGlyphProperty, value);
    }

    /// <summary>Asks for no space: the chrome fills whatever it is given.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>An empty size.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        _arrow.Reset();
        return default;
    }

    /// <summary>Takes the size it is given.</summary>
    /// <param name="finalSize">The size the parent gives the chrome.</param>
    /// <returns>The same size.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        _arrow.Reset();
        return finalSize;
    }

    /// <summary>Draws the shadow, the frame and the glyph.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        var glyph = ScrollGlyph;
        var look = new Look(Palette, IsEnabled, RenderMouseOver, RenderPressed);
        var thumb = ScrollChromeParts.IsGripper(glyph);
        var bounds = ScrollChromeParts.AlignToBar(ScrollChromeParts.PaddedBounds(this, PaddingProperty), glyph);
        bounds = DrawShadow(drawingContext, bounds, SelectShadow(look));
        bounds = DrawBorders(drawingContext, bounds, SelectFill(look, glyph), SelectOuterBorder(look, thumb), SelectInnerBorder(look, thumb));
        if (glyph == ScrollGlyph.None || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        var palette = look.Palette;
        if (!thumb)
        {
            _arrow.Draw(drawingContext, bounds, glyph, look.Pick(palette.Arrow, DisabledGlyph));
            return;
        }

        ScrollChromeParts.DrawGripper(
            drawingContext,
            bounds,
            glyph == ScrollGlyph.HorizontalGripper,
            look.Pick(palette.Gripper, DisabledGlyph),
            look.Pick(palette.GripperShadow, DisabledGripperShadow));
    }

    /// <summary>Draws the shadow below the frame and makes room for it.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="bounds">The bounds of the chrome.</param>
    /// <param name="shadow">The pen of the shadow; null for a chrome without one.</param>
    /// <returns>The bounds of the middle of the outer line of the frame.</returns>
    private static Rect DrawShadow(DrawingContext dc, Rect bounds, Pen shadow)
    {
        if (shadow is null || bounds.Width <= 0 || bounds.Height <= TwoUnits)
        {
            return bounds;
        }

        dc.DrawRoundedRectangle(null, shadow, new(bounds.X, bounds.Y + TwoUnits, bounds.Width, bounds.Height - TwoUnits), ShadowRadius, ShadowRadius);
        return new(bounds.X, bounds.Y, Math.Max(0, bounds.Width - 1), bounds.Height - 1);
    }

    /// <summary>Draws the two lines of the frame around the fill. Without an outer line the inner line carries the fill.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="bounds">The bounds of the middle of the outer line.</param>
    /// <param name="fill">The fill.</param>
    /// <param name="outer">The pen of the outer line; null for a chrome without one.</param>
    /// <param name="inner">The pen of the inner line.</param>
    /// <returns>The bounds inside the frame.</returns>
    private static Rect DrawBorders(DrawingContext dc, Rect bounds, Brush fill, Pen outer, Pen inner)
    {
        if (bounds.Width < TwoUnits || bounds.Height < TwoUnits)
        {
            return bounds;
        }

        if (outer is not null)
        {
            dc.DrawRoundedRectangle(fill, outer, bounds, TwoUnits, TwoUnits);
            fill = null;
            bounds = new(bounds.X + 1, bounds.Y + 1, bounds.Width - TwoUnits, bounds.Height - TwoUnits);
        }

        if (bounds.Width < TwoUnits || bounds.Height < TwoUnits)
        {
            return bounds;
        }

        dc.DrawRoundedRectangle(fill, inner, bounds, InnerRadius, InnerRadius);
        return new(bounds.X + 1, bounds.Y + 1, bounds.Width - TwoUnits, bounds.Height - TwoUnits);
    }

    /// <summary>Selects the fill for the state of the chrome: each kind of thumb has its own, and so does an arrow button in the blue color scheme.</summary>
    /// <param name="look">The colors and the state of the chrome.</param>
    /// <param name="glyph">The glyph.</param>
    /// <returns>The fill.</returns>
    private static Brush SelectFill(Look look, ScrollGlyph glyph)
    {
        var palette = look.Palette;
        if (glyph == ScrollGlyph.VerticalGripper)
        {
            return look.Pick(palette.VerticalFill, DisabledFill);
        }

        return look.Pick(glyph == ScrollGlyph.HorizontalGripper ? palette.HorizontalFill : palette.ButtonFill, DisabledFill);
    }

    /// <summary>Selects the inner line of the frame for the state of the chrome.</summary>
    /// <param name="look">The colors and the state of the chrome.</param>
    /// <param name="thumb">Whether the chrome is a thumb.</param>
    /// <returns>The pen.</returns>
    private static Pen SelectInnerBorder(Look look, bool thumb) =>
        look.Pick(thumb ? look.Palette.ThumbInnerBorder : look.Palette.InnerBorder, DisabledInnerBorder);

    /// <summary>Selects the shadow for the state of the chrome.</summary>
    /// <param name="look">The colors and the state of the chrome.</param>
    /// <returns>The pen; null for a chrome without an outer border and for an enabled chrome in the silver color scheme.</returns>
    private Pen SelectShadow(Look look)
    {
        if (!HasOuterBorder)
        {
            return null;
        }

        return look.Enabled ? look.Palette.Shadow : DisabledShadow;
    }

    /// <summary>Selects the outer line of the frame for the state of the chrome.</summary>
    /// <param name="look">The colors and the state of the chrome.</param>
    /// <param name="thumb">Whether the chrome is a thumb.</param>
    /// <returns>The pen; null for a chrome without an outer border, unless the color scheme always draws the line.</returns>
    private Pen SelectOuterBorder(Look look, bool thumb)
    {
        var palette = look.Palette;
        if (!palette.AlwaysHasOuterLine && !HasOuterBorder)
        {
            return null;
        }

        return look.Pick(thumb ? palette.ThumbOuterBorder : palette.OuterBorder, WhiteBorder);
    }
}

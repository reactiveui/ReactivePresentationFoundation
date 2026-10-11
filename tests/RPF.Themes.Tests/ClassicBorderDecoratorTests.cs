// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
extern alias classic;

using System.Windows.Controls;
using ClassicBorderDecorator = classic::Microsoft.Windows.Themes.ClassicBorderDecorator;
using ClassicBorderStyle = classic::Microsoft.Windows.Themes.ClassicBorderStyle;

namespace RPF.Themes.Tests;

/// <summary>Tests the border decorator of the Classic theme.</summary>
public sealed class ClassicBorderDecoratorTests
{
    /// <summary>The width of the arranged decorator.</summary>
    private const double Width = 40;

    /// <summary>The height of the arranged decorator.</summary>
    private const double Height = 20;

    /// <summary>The desired width of the test child.</summary>
    private const double ChildWidth = 30;

    /// <summary>The desired height of the test child.</summary>
    private const double ChildHeight = 12;

    /// <summary>The thickness of a raised button border: two bevel lines and the focus frame.</summary>
    private const double ButtonBorder = 3;

    /// <summary>The thickness of a border of two lines.</summary>
    private const double TwoLines = 2;

    /// <summary>The space a border of two lines takes from a dimension.</summary>
    private const double FourLines = 4;

    /// <summary>The space a button border takes from a dimension.</summary>
    private const double ButtonBorderBoth = 6;

    /// <summary>The number of rectangles of two bevels, or of a focus frame and a flat border.</summary>
    private const int EightEdges = 8;

    /// <summary>The number of rectangles of a focus frame and two bevels.</summary>
    private const int TwelveEdges = 12;

    /// <summary>The number of rectangles of one bevel or one plain border.</summary>
    private const int FourEdges = 4;

    /// <summary>The number of rectangles one half of a bevel draws: its two shadowed edges come first, then its two lit edges.</summary>
    private const int PairSize = 2;

    /// <summary>The number of parts of a tab.</summary>
    private const int TabParts = 4;

    /// <summary>The number of drawings of a radio button: two arcs and the face.</summary>
    private const int RadioParts = 3;

    /// <summary>A size too small for a tab.</summary>
    private const double TinyTab = 5;

    /// <summary>The size of a radio button.</summary>
    private const double RadioSize = 13;

    /// <summary>A size too small for a radio button.</summary>
    private const double TinyRadio = 11;

    /// <summary>A value that is no border style.</summary>
    private const int UnknownStyle = 17;

    /// <summary>The lighter shade the theme derives from pure red: lightness three quarters, cut off to whole channels.</summary>
    private static readonly Color LighterRed = Color.FromRgb(0xFF, 0x7F, 0x7F);

    /// <summary>The darker shade the theme derives from pure red: two thirds of its lightness.</summary>
    private static readonly Color DarkerRed = Color.FromRgb(0xA9, 0x00, 0x00);

    /// <summary>The lighter shade the theme derives from middle gray.</summary>
    private static readonly Color LighterGray = Color.FromRgb(0xBF, 0xBF, 0xBF);

    /// <summary>The darker shade the theme derives from middle gray.</summary>
    private static readonly Color DarkerGray = Color.FromRgb(0x55, 0x55, 0x55);

    /// <summary>Verifies the property defaults and that values that make no sense are refused.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultsAndValidationMatchWpf()
    {
        var decorator = new ClassicBorderDecorator();

        await Assert.That(decorator.BorderStyle).IsEqualTo(ClassicBorderStyle.Raised);
        await Assert.That(decorator.BorderBrush).IsSameReferenceAs(ClassicBorderDecorator.ClassicBorderBrush);
        await Assert.That(ClassicBorderDecorator.ClassicBorderBrush.IsFrozen).IsTrue();
        await Assert.That(decorator.BorderThickness).IsEqualTo(default(Thickness));
        await Assert.That(decorator.Background).IsNull();
        await Assert.That(decorator.SnapsToDevicePixels).IsTrue();
        await Assert.That(() => decorator.BorderStyle = (ClassicBorderStyle)UnknownStyle).Throws<ArgumentException>();
        await Assert.That(() => decorator.BorderThickness = new(-1, 0, 0, 0)).Throws<ArgumentException>();
        await Assert.That(() => decorator.BorderThickness = new(0, double.PositiveInfinity, 0, 0)).Throws<ArgumentException>();
        await Assert.That(() => decorator.BorderThickness = new(0, 0, double.NaN, 0)).Throws<ArgumentException>();
    }

    /// <summary>Verifies the child is measured and arranged inside the border, and a pressed style moves it one unit right and down.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ChildSitsInsideTheBorder()
    {
        var unbounded = new Size(double.PositiveInfinity, double.PositiveInfinity);
        var child = NewChild();
        var raised = new ClassicBorderDecorator { BorderThickness = new(ButtonBorder), Child = child };
        raised.Measure(unbounded);
        raised.Arrange(new(default, raised.DesiredSize));
        var raisedOffset = child.TranslatePoint(default, raised);
        var pressedChild = NewChild();
        var pressed = new ClassicBorderDecorator { BorderThickness = new(ButtonBorder), BorderStyle = ClassicBorderStyle.RaisedPressed, Child = pressedChild };
        pressed.Measure(unbounded);
        pressed.Arrange(new(default, pressed.DesiredSize));
        var pressedOffset = pressedChild.TranslatePoint(default, pressed);
        var empty = new ClassicBorderDecorator { BorderThickness = new(ButtonBorder) };
        empty.Measure(new(TwoLines, Height));
        var cramped = new ClassicBorderDecorator { BorderThickness = new(ButtonBorder), Child = NewChild() };
        cramped.Measure(new(TwoLines, Height));

        await Assert.That(raised.DesiredSize).IsEqualTo(new(ChildWidth + ButtonBorderBoth, ChildHeight + ButtonBorderBoth));
        await Assert.That(raisedOffset).IsEqualTo(new(ButtonBorder, ButtonBorder));
        await Assert.That(child.RenderSize).IsEqualTo(new(ChildWidth, ChildHeight));
        await Assert.That(pressedOffset).IsEqualTo(new(ButtonBorder + 1, ButtonBorder + 1));
        await Assert.That(empty.DesiredSize).IsEqualTo(new(TwoLines, ButtonBorderBoth));
        await Assert.That(cramped.DesiredSize.Height).IsEqualTo(ChildHeight + ButtonBorderBoth);
    }

    /// <summary>Verifies a raised border is two bevels in the shades of the system around the background, and focus and pressing add the window frame.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RaisedBordersAreBevelsInSystemShades()
    {
        var raised = Flatten(Render(new() { BorderThickness = new(ButtonBorder), Background = Brushes.Transparent }));
        var focused = Flatten(Render(new() { BorderThickness = new(ButtonBorder), BorderStyle = ClassicBorderStyle.RaisedFocused }));
        var pressed = Flatten(Render(new() { BorderThickness = new(ButtonBorder), BorderStyle = ClassicBorderStyle.RaisedPressed }));
        Brush?[] order = [raised[0].Brush, raised[PairSize].Brush, raised[FourEdges].Brush, raised[FourEdges + PairSize].Brush];

        await Assert.That(raised.Count).IsEqualTo(EightEdges + 1);
        await Assert.That(AreSame(order, SystemColors.ControlDarkDarkBrush, SystemColors.ControlLightLightBrush, SystemColors.ControlDarkBrush, SystemColors.ControlLightBrush)).IsTrue();
        await Assert.That(BoundsOf(raised[0])).IsEqualTo(new(Width - 1, 0, 1, Height));
        await Assert.That(BoundsOf(raised[1])).IsEqualTo(new(0, Height - 1, Width, 1));
        await Assert.That(BoundsOf(raised[PairSize])).IsEqualTo(new(0, 0, Width - 1, 1));
        await Assert.That(BoundsOf(raised[FourEdges])).IsEqualTo(new(Width - TwoLines, 1, 1, Height - TwoLines));
        await Assert.That(raised[^1].Brush).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(BoundsOf(raised[^1])).IsEqualTo(new(TwoLines, TwoLines, Width - FourLines, Height - FourLines));
        await Assert.That(focused.Count).IsEqualTo(TwelveEdges);
        await Assert.That(focused[0].Brush).IsSameReferenceAs(SystemColors.WindowFrameBrush);
        await Assert.That(BoundsOf(focused[0])).IsEqualTo(new(0, 0, Width, 1));
        await Assert.That(focused[FourEdges].Brush).IsSameReferenceAs(SystemColors.ControlDarkDarkBrush);
        await Assert.That(pressed.Count).IsEqualTo(EightEdges);
        await Assert.That(pressed[FourEdges].Brush).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(BoundsOf(pressed[FourEdges])).IsEqualTo(new(1, 1, Width - TwoLines, 1));
    }

    /// <summary>Verifies a solid background colors the bevels with shades derived from it, except where the theme keeps the shades of the system.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task BackgroundColorsTheBevels()
    {
        var frame = SystemColors.WindowFrameColor;
        var red = new SolidColorBrush(Colors.Red);
        var colored = Flatten(Render(new() { BorderThickness = new(TwoLines), Background = red }));
        var gray = Flatten(Render(new() { BorderThickness = new(TwoLines), Background = new SolidColorBrush(Color.FromRgb(0x80, 0x80, 0x80)) }));
        var sunken = Flatten(Render(new() { BorderThickness = new(TwoLines), Background = red, BorderStyle = ClassicBorderStyle.Sunken }));
        var control = Flatten(Render(new() { BorderThickness = new(TwoLines), Background = new SolidColorBrush(SystemColors.ControlColor) }));
        var invisible = Flatten(Render(new() { BorderThickness = new(TwoLines), Background = new SolidColorBrush(Color.FromArgb(0, 0xFF, 0, 0)) }));
        var expectedDarkDark = Color.FromArgb(
            (byte)((0xFF + frame.A) / PairSize),
            (byte)((DarkerRed.R + frame.R) / PairSize),
            (byte)(frame.G / PairSize),
            (byte)(frame.B / PairSize));

        await Assert.That(ColorOf(colored[0])).IsEqualTo(expectedDarkDark);
        await Assert.That(ColorOf(colored[PairSize])).IsEqualTo(LighterRed);
        await Assert.That(ColorOf(colored[FourEdges])).IsEqualTo(DarkerRed);
        await Assert.That(colored[FourEdges + PairSize].Brush).IsSameReferenceAs(red);
        await Assert.That(ColorOf(gray[PairSize])).IsEqualTo(LighterGray);
        await Assert.That(ColorOf(gray[FourEdges])).IsEqualTo(DarkerGray);
        await Assert.That(sunken[0].Brush).IsSameReferenceAs(SystemColors.ControlLightLightBrush);
        await Assert.That(sunken[PairSize].Brush).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(control[0].Brush).IsSameReferenceAs(SystemColors.ControlDarkDarkBrush);
        await Assert.That(invisible[0].Brush).IsSameReferenceAs(SystemColors.ControlDarkDarkBrush);
    }

    /// <summary>Verifies the other bevel styles, the grooves and the lines use the shades WPF gives them.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task OtherStylesUseTheirShades()
    {
        var etched = Flatten(Render(new() { BorderThickness = new(TwoLines), BorderStyle = ClassicBorderStyle.Etched }));
        var thinRaised = Flatten(Render(new() { BorderThickness = new(1), BorderStyle = ClassicBorderStyle.ThinRaised }));
        var thinPressed = Flatten(Render(new() { BorderThickness = new(1), BorderStyle = ClassicBorderStyle.ThinPressed }));
        var altRaised = Flatten(Render(new() { BorderThickness = new(TwoLines), BorderStyle = ClassicBorderStyle.AltRaised }));
        var altPressed = Flatten(Render(new() { BorderThickness = new(TwoLines), BorderStyle = ClassicBorderStyle.AltPressed }));
        var horizontal = Flatten(Render(new() { BorderThickness = new(0, 1, 0, 1), BorderStyle = ClassicBorderStyle.HorizontalLine, Background = Brushes.Transparent }));
        var vertical = Flatten(Render(new() { BorderThickness = new(1, 0, 1, 0), BorderStyle = ClassicBorderStyle.VerticalLine }));
        var none = Flatten(Render(new() { BorderThickness = new(1), BorderStyle = ClassicBorderStyle.None, Background = Brushes.Transparent }));

        await Assert.That(etched.Count).IsEqualTo(EightEdges);
        await Assert.That(etched[0].Brush).IsSameReferenceAs(SystemColors.ControlLightLightBrush);
        await Assert.That(etched[FourEdges].Brush).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(thinRaised.Count).IsEqualTo(FourEdges);
        await Assert.That(thinRaised[0].Brush).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(thinRaised[PairSize].Brush).IsSameReferenceAs(SystemColors.ControlLightLightBrush);
        await Assert.That(thinPressed[0].Brush).IsSameReferenceAs(SystemColors.ControlLightLightBrush);
        await Assert.That(altRaised[0].Brush).IsSameReferenceAs(SystemColors.ControlDarkDarkBrush);
        await Assert.That(altRaised[PairSize].Brush).IsSameReferenceAs(SystemColors.ControlLightBrush);
        await Assert.That(altPressed.Count).IsEqualTo(FourEdges);
        await Assert.That(altPressed[0].Brush).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(horizontal[0].Brush).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(BoundsOf(horizontal[0])).IsEqualTo(new(0, 0, Width, 1));
        await Assert.That(BoundsOf(horizontal[1])).IsEqualTo(new(0, Height - 1, Width, 1));
        await Assert.That(BoundsOf(horizontal[PairSize])).IsEqualTo(new(0, 1, Width, Height - TwoLines));
        await Assert.That(BoundsOf(vertical[1])).IsEqualTo(new(Width - 1, 0, 1, Height));
        await Assert.That(none.Count).IsEqualTo(1);
        await Assert.That(BoundsOf(none[0])).IsEqualTo(new(0, 0, Width, Height));
    }

    /// <summary>Verifies a border brush of its own draws a plain border: edge by edge when opaque, as one frame otherwise, and filled when it does not fit.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task OwnBorderBrushDrawsAPlainBorder()
    {
        var translucent = new SolidColorBrush(Color.FromArgb(0x80, 0, 0, 0xFF));
        var plain = Flatten(Render(new() { BorderThickness = new(TwoLines), BorderBrush = Brushes.Blue, Background = Brushes.Green }));
        var frame = Flatten(Render(new() { BorderThickness = new(TwoLines), BorderBrush = translucent }));
        var tooThick = Flatten(Render(new() { BorderThickness = new(Height), BorderBrush = Brushes.Blue, Background = Brushes.Green }));

        await Assert.That(plain.Count).IsEqualTo(FourEdges + 1);
        await Assert.That(plain[0].Brush).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(BoundsOf(plain[0])).IsEqualTo(new(0, 0, Width, TwoLines));
        await Assert.That(BoundsOf(plain[^1])).IsEqualTo(new(TwoLines, TwoLines, Width - FourLines, Height - FourLines));
        await Assert.That(frame.Count).IsEqualTo(1);
        await Assert.That(frame[0].Brush).IsSameReferenceAs(translucent);
        await Assert.That(BoundsOf(frame[0])).IsEqualTo(new(0, 0, Width, Height));
        await Assert.That(tooThick.Count).IsEqualTo(1);
        await Assert.That(tooThick[0].Brush).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(BoundsOf(tooThick[0])).IsEqualTo(new(0, 0, Width, Height));
    }

    /// <summary>Verifies the tab styles draw four parts, turned for the side the tab sits on, and swap light and shadow where the turning demands it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TabsAreTurnedTowardsTheirSide()
    {
        var topDrawing = Render(new() { BorderStyle = ClassicBorderStyle.TabTop, Background = Brushes.Transparent, BorderBrush = Brushes.Blue });
        var top = Flatten(topDrawing);
        var leftDrawing = Render(new() { BorderStyle = ClassicBorderStyle.TabLeft });
        var left = Flatten(leftDrawing);
        var right = Flatten(Render(new() { BorderStyle = ClassicBorderStyle.TabRight }));
        var bottomDrawing = Render(new() { BorderStyle = ClassicBorderStyle.TabBottom, Background = Brushes.Transparent });
        var bottom = Flatten(bottomDrawing);
        var tiny = Flatten(Render(new() { BorderStyle = ClassicBorderStyle.TabTop }, TinyTab, TinyTab));
        Brush?[] upright = [top[0].Brush, top[1].Brush, top[PairSize].Brush, top[TabParts - 1].Brush];
        Brush?[] turned = [bottom[0].Brush, bottom[1].Brush, bottom[PairSize].Brush, bottom[TabParts - 1].Brush];

        await Assert.That(top.Count).IsEqualTo(TabParts + 1);
        await Assert.That(AreSame(upright, SystemColors.ControlLightLightBrush, SystemColors.ControlDarkDarkBrush, SystemColors.ControlLightBrush, SystemColors.ControlDarkBrush)).IsTrue();
        await Assert.That(BoundsOf(top[0]).TopLeft).IsEqualTo(default(Point));
        await Assert.That(BoundsOf(top[0]).Bottom).IsEqualTo(Height - 1);
        await Assert.That(BoundsOf(top[1]).Right).IsEqualTo(Width);
        await Assert.That(BoundsOf(top[^1])).IsEqualTo(new(TwoLines, TwoLines, Width - FourLines, Height - TwoLines));
        await Assert.That(FindTransform(topDrawing)).IsNull();
        await Assert.That(left.Count).IsEqualTo(TabParts);
        await Assert.That(left[0].Brush).IsSameReferenceAs(SystemColors.ControlLightLightBrush);
        await Assert.That(FindTransform(leftDrawing)).IsEqualTo(new Matrix(0, 1, 1, 0, 0, 0));
        await Assert.That(right[0].Brush).IsSameReferenceAs(SystemColors.ControlDarkDarkBrush);
        await Assert.That(AreSame(turned, SystemColors.ControlDarkDarkBrush, SystemColors.ControlLightLightBrush, SystemColors.ControlDarkBrush, SystemColors.ControlLightBrush)).IsTrue();
        await Assert.That(FindTransform(bottomDrawing)).IsEqualTo(new Matrix(-1, 0, 0, -1, Width, Height));
        await Assert.That(BoundsOf(bottom[^1])).IsEqualTo(new(TwoLines, 0, Width - FourLines, Height - TwoLines));
        await Assert.That(tiny.Count).IsEqualTo(0);
    }

    /// <summary>Verifies the radio button style draws a sunken ring and a round face, and nothing when it is too small.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RadioButtonIsARingWithARoundFace()
    {
        var radio = Flatten(Render(new() { BorderStyle = ClassicBorderStyle.RadioButton, Background = Brushes.White }, RadioSize, RadioSize));
        var tiny = Flatten(Render(new() { BorderStyle = ClassicBorderStyle.RadioButton, Background = Brushes.White }, TinyRadio, TinyRadio));

        await Assert.That(radio.Count).IsEqualTo(RadioParts);
        await Assert.That(radio[0].Brush).IsSameReferenceAs(SystemColors.ControlDarkDarkBrush);
        await Assert.That(radio[0].Pen?.Brush).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(radio[1].Brush).IsSameReferenceAs(SystemColors.ControlLightBrush);
        await Assert.That(radio[1].Pen?.Brush).IsSameReferenceAs(SystemColors.ControlLightLightBrush);
        await Assert.That(radio[PairSize].Brush).IsSameReferenceAs(Brushes.White);
        await Assert.That(BoundsOf(radio[PairSize])).IsEqualTo(new(TwoLines, TwoLines, EightEdges, EightEdges));
        await Assert.That(tiny.Count).IsEqualTo(0);
    }

    /// <summary>
    /// Verifies drawing leaves guidelines at the edges of the lines of the border, and a change of the style clears them. As in WPF, the element
    /// then moves the last guideline to its extent (UIElement.updatePixelSnappingGuidelines), which replaces the innermost far edge.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task GuidelinesFollowTheLinesOfTheBorder()
    {
        var decorator = new ClassicBorderDecorator { BorderThickness = new(ButtonBorder) };
        _ = Render(decorator);
        double[] horizontal = [.. VisualTreeHelper.GetXSnappingGuidelines(decorator)];
        double[] vertical = [.. VisualTreeHelper.GetYSnappingGuidelines(decorator)];
        decorator.BorderStyle = ClassicBorderStyle.Sunken;

        await Assert.That(horizontal).IsEquivalentTo([0, Width, 1, Width - 1, TwoLines, Width - TwoLines, ButtonBorder, Width]);
        await Assert.That(vertical).IsEquivalentTo([0, Height, 1, Height - 1, TwoLines, Height - TwoLines, ButtonBorder, Height]);
        await Assert.That(VisualTreeHelper.GetXSnappingGuidelines(decorator)).IsNull();
    }

    /// <summary>Determines whether brushes are the expected ones, in order.</summary>
    /// <param name="actual">The brushes that were used.</param>
    /// <param name="expected">The brushes that are expected.</param>
    /// <returns>Whether each brush is the very brush expected at its place.</returns>
    private static bool AreSame(Brush?[] actual, params ReadOnlySpan<Brush> expected)
    {
        if (actual.Length != expected.Length)
        {
            return false;
        }

        for (var index = 0; index < actual.Length; index++)
        {
            if (!ReferenceEquals(actual[index], expected[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Creates a child with a fixed size.</summary>
    /// <returns>The child.</returns>
    private static Border NewChild() => new() { Width = ChildWidth, Height = ChildHeight };

    /// <summary>Arranges a decorator and records its drawing.</summary>
    /// <param name="decorator">The decorator to render.</param>
    /// <param name="width">The arranged width.</param>
    /// <param name="height">The arranged height.</param>
    /// <returns>The recorded drawing, or null when nothing was drawn.</returns>
    private static DrawingGroup? Render(ClassicBorderDecorator decorator, double width = Width, double height = Height)
    {
        decorator.Measure(new(width, height));
        decorator.Arrange(new(0, 0, width, height));
        using var recorder = new DrawingRecorder();
        decorator.RenderDrawing(recorder);
        return VisualTreeHelper.GetDrawing(decorator);
    }

    /// <summary>Lists the geometry drawings of a drawing in the order they were drawn.</summary>
    /// <param name="drawing">The drawing; may be null.</param>
    /// <returns>The geometry drawings.</returns>
    private static List<GeometryDrawing> Flatten(Drawing? drawing)
    {
        List<GeometryDrawing> found = [];
        Collect(drawing, found);
        return found;
    }

    /// <summary>Adds the geometry drawings of a drawing to a list.</summary>
    /// <param name="drawing">The drawing; may be null.</param>
    /// <param name="found">The list.</param>
    private static void Collect(Drawing? drawing, List<GeometryDrawing> found)
    {
        if (drawing is GeometryDrawing geometry)
        {
            found.Add(geometry);
            return;
        }

        if (drawing is not DrawingGroup group)
        {
            return;
        }

        foreach (var child in group.Children)
        {
            Collect(child, found);
        }
    }

    /// <summary>Finds the first transform inside a drawing.</summary>
    /// <param name="drawing">The drawing; may be null.</param>
    /// <returns>The matrix of the transform; null when nothing is transformed.</returns>
    private static Matrix? FindTransform(Drawing? drawing)
    {
        if (drawing is not DrawingGroup group)
        {
            return null;
        }

        if (group.Transform is { } transform)
        {
            return transform.Value;
        }

        foreach (var child in group.Children)
        {
            if (FindTransform(child) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Gets the bounds of the shape of a drawing.</summary>
    /// <param name="drawing">The drawing.</param>
    /// <returns>The bounds; empty when the drawing has no shape.</returns>
    private static Rect BoundsOf(GeometryDrawing drawing) => drawing.Geometry?.Bounds ?? default;

    /// <summary>Gets the color a drawing is filled with.</summary>
    /// <param name="drawing">The drawing.</param>
    /// <returns>The color; transparent when the fill is no solid brush.</returns>
    private static Color ColorOf(GeometryDrawing drawing) => drawing.Brush is SolidColorBrush fill ? fill.Color : Colors.Transparent;
}

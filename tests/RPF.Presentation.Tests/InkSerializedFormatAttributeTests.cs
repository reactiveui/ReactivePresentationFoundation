// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks that the drawing attributes of strokes survive a save and a load, and how the reader maps the drawing attributes of the first version of the format.</summary>
public sealed class InkSerializedFormatAttributeTests
{
    /// <summary>The alpha channel of a half transparent color.</summary>
    private const byte HalfAlpha = 128;

    /// <summary>The red channel of the colors that the checks use.</summary>
    private const byte RedChannel = 200;

    /// <summary>The green channel of the colors that the checks use.</summary>
    private const byte GreenChannel = 100;

    /// <summary>The blue channel of the colors that the checks use.</summary>
    private const byte BlueChannel = 50;

    /// <summary>A width with a fraction in HIMETRIC units.</summary>
    private const double FractionalWidth = 5.3;

    /// <summary>A height with a fraction in HIMETRIC units.</summary>
    private const double FractionalHeight = 7.1;

    /// <summary>A width that is a whole number of HIMETRIC units.</summary>
    private const double LargeWidth = 1234.5678;

    /// <summary>The scale of the stylus tip transform.</summary>
    private const double TipScale = 2.5;

    /// <summary>The shear of the stylus tip transform.</summary>
    private const double TipShear = 0.25;

    /// <summary>The number of steps of the fraction that a size keeps, per HIMETRIC unit.</summary>
    private const double FractionSteps = 1000;

    /// <summary>The relative error that the conversion of a size may add.</summary>
    private const double RelativeError = 1e-12;

    /// <summary>The number of different drawing attributes in the collection that shares them.</summary>
    private const int Variants = 3;

    /// <summary>The number of strokes of the collection that shares attributes.</summary>
    private const int SharingStrokes = 9;

    /// <summary>The step between the points of the strokes in HIMETRIC units.</summary>
    private const int Step = 17;

    /// <summary>The identifier of the custom property data of the drawing attributes.</summary>
    private static readonly Guid CustomId = new("7a7a7a7a-1111-2222-3333-444444444444");

    /// <summary>The bytes of the stylus width of 53 HIMETRIC units, as the first version of the format stores it: a tag and a number.</summary>
    private static readonly byte[] WidthOnly = [0x48, 0x10, 0x45, 0x35];

    /// <summary>The bytes of the width and the height of 53 HIMETRIC units.</summary>
    private static readonly byte[] WidthAndHeight = [0x48, 0x10, 0x45, 0x35, 0x46, 0x35];

    /// <summary>The bytes of a raster operation that marks a highlighter, between the flags and the sizes.</summary>
    private static readonly byte[] HighlighterOperation = [0x48, 0x10, 0x57, 0x09, 0x00, 0x00, 0x00, 0x45, 0x35, 0x46, 0x35];

    /// <summary>The bytes of a transparency of 127, which makes the alpha channel 128.</summary>
    private static readonly byte[] HalfTransparency = [0x48, 0x10, 0x50, 0x7F, 0x45, 0x35, 0x46, 0x35];

    /// <summary>The bytes of a rectangular pen tip.</summary>
    private static readonly byte[] RectanglePenTip = [0x48, 0x10, 0x47, 0x01, 0x45, 0x35, 0x46, 0x35];

    /// <summary>The bytes of a stroke of two points, which every first version fixture uses.</summary>
    private static readonly byte[] FixtureStroke =
    [
        0x11, 0x00, 0x00, 0x80, 0x3F,
        0x1F, 0x09, 0x11, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xF0, 0x3F,
        0x0A, 0x08, 0x02, 0x08, 0x00, 0x64, 0x09, 0x00, 0x32, 0x00,
    ];

    /// <summary>The compression choices of the round trips.</summary>
    private static readonly bool[] CompressChoices = [true, false];

    /// <summary>Colors with every alpha value that matters survive a round trip.</summary>
    /// <param name="compress">Whether the data is compressed.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ColorsSurviveARoundTrip(bool compress)
    {
        Color[] colors =
        [
            Colors.Black,
            Colors.Red,
            Color.FromRgb(RedChannel, GreenChannel, BlueChannel),
            Color.FromArgb(HalfAlpha, RedChannel, GreenChannel, BlueChannel),
            Color.FromArgb(0, 0, 0, 0),
            Color.FromArgb(1, 0, 0, 0),
            Color.FromArgb(byte.MaxValue - 1, byte.MaxValue, byte.MaxValue, byte.MaxValue),
        ];
        var strokes = new StrokeCollection();
        foreach (var color in colors)
        {
            var stroke = InkSerializedFormatTestData.HimetricStroke(0, 0, Step, Step);
            stroke.DrawingAttributes.Color = color;
            strokes.Add(stroke);
        }

        var loaded = InkSerializedFormatTestData.RoundTrip(strokes, compress);
        for (var index = 0; index < colors.Length; index++)
        {
            await Assert.That(loaded[index].DrawingAttributes.Color).IsEqualTo(colors[index]);
        }
    }

    /// <summary>Widths and heights, with and without fractions, survive a round trip to a precision of a thousandth of a HIMETRIC unit.</summary>
    /// <param name="compress">Whether the data is compressed.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task SizesSurviveARoundTrip(bool compress)
    {
        (double Width, double Height)[] sizes =
        [
            (FractionalWidth, FractionalHeight),
            (FractionalWidth, FractionalWidth),
            (LargeWidth, 1),
            (DrawingAttributes.MinWidth, DrawingAttributes.MinHeight),
            (DrawingAttributes.MaxWidth, DrawingAttributes.MaxHeight),
            (1, DrawingAttributes.MaxHeight),
        ];
        var strokes = new StrokeCollection();
        foreach (var (width, height) in sizes)
        {
            var stroke = InkSerializedFormatTestData.HimetricStroke(0, 0, Step, Step);
            stroke.DrawingAttributes.Width = width;
            stroke.DrawingAttributes.Height = height;
            strokes.Add(stroke);
        }

        var loaded = InkSerializedFormatTestData.RoundTrip(strokes, compress);
        for (var index = 0; index < sizes.Length; index++)
        {
            var attributes = loaded[index].DrawingAttributes;
            await Assert.That(attributes.Width).IsEqualTo(sizes[index].Width).Within(Tolerance(sizes[index].Width));
            await Assert.That(attributes.Height).IsEqualTo(sizes[index].Height).Within(Tolerance(sizes[index].Height));
        }
    }

    /// <summary>The stylus tip, its transform, the highlighter flag and the pressure and curve flags survive a round trip.</summary>
    /// <param name="compress">Whether the data is compressed.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task TipAndFlagsSurviveARoundTrip(bool compress)
    {
        var rectangle = InkSerializedFormatTestData.HimetricStroke(0, 0, Step, Step);
        rectangle.DrawingAttributes.StylusTip = StylusTip.Rectangle;
        rectangle.DrawingAttributes.StylusTipTransform = new(TipScale, TipShear, 0, TipScale, 0, 0);
        var highlighter = InkSerializedFormatTestData.HimetricStroke(0, 0, Step, Step);
        highlighter.DrawingAttributes.IsHighlighter = true;
        highlighter.DrawingAttributes.Color = Color.FromArgb(HalfAlpha, RedChannel, GreenChannel, BlueChannel);
        var flags = InkSerializedFormatTestData.HimetricStroke(0, 0, Step, Step);
        flags.DrawingAttributes.IgnorePressure = true;
        flags.DrawingAttributes.FitToCurve = true;
        var strokes = new StrokeCollection { rectangle, highlighter, flags };
        var loaded = InkSerializedFormatTestData.RoundTrip(strokes, compress);
        await Assert.That(loaded[0].DrawingAttributes.StylusTip).IsEqualTo(StylusTip.Rectangle);
        await Assert.That(loaded[0].DrawingAttributes.StylusTipTransform).IsEqualTo(rectangle.DrawingAttributes.StylusTipTransform);
        await Assert.That(loaded[1].DrawingAttributes.IsHighlighter).IsTrue();
        await Assert.That(loaded[1].DrawingAttributes.Color).IsEqualTo(highlighter.DrawingAttributes.Color);
        await Assert.That(loaded[1].DrawingAttributes.StylusTip).IsEqualTo(StylusTip.Ellipse);
        await Assert.That(loaded[2].DrawingAttributes.IgnorePressure).IsTrue();
        await Assert.That(loaded[2].DrawingAttributes.FitToCurve).IsTrue();
        await Assert.That(loaded[2].DrawingAttributes.IsHighlighter).IsFalse();
        for (var index = 0; index < strokes.Count; index++)
        {
            await Assert.That(InkSerializedFormatTestData.Describe(loaded[index])).IsEqualTo(InkSerializedFormatTestData.Describe(strokes[index]));
        }
    }

    /// <summary>The curve and pressure flags are stored separately, and a stroke that has neither loads with neither.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlagsAreStoredSeparately()
    {
        foreach (var fit in CompressChoices)
        {
            foreach (var ignore in CompressChoices)
            {
                var stroke = InkSerializedFormatTestData.HimetricStroke(0, 0, Step, Step);
                stroke.DrawingAttributes.FitToCurve = fit;
                stroke.DrawingAttributes.IgnorePressure = ignore;
                var loaded = InkSerializedFormatTestData.RoundTrip(new StrokeCollection { stroke }, true);
                await Assert.That(loaded[0].DrawingAttributes.FitToCurve).IsEqualTo(fit);
                await Assert.That(loaded[0].DrawingAttributes.IgnorePressure).IsEqualTo(ignore);
            }
        }
    }

    /// <summary>Custom property data of drawing attributes survives a round trip.</summary>
    /// <param name="compress">Whether the data is compressed.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task CustomPropertyDataOfAttributesSurvives(bool compress)
    {
        var stroke = InkSerializedFormatTestData.HimetricStroke(0, 0, Step, Step);
        stroke.DrawingAttributes.AddPropertyData(CustomId, "custom");
        var loaded = InkSerializedFormatTestData.RoundTrip(new StrokeCollection { stroke }, compress);
        await Assert.That(loaded[0].DrawingAttributes.ContainsPropertyData(CustomId)).IsTrue();
        await Assert.That(loaded[0].DrawingAttributes.GetPropertyData(CustomId)).IsEqualTo("custom");
        await Assert.That(loaded[0].DrawingAttributes.GetPropertyDataIds().Length).IsEqualTo(1);
    }

    /// <summary>Strokes with equal drawing attributes load with attributes of their own, and different attributes stay different.</summary>
    /// <param name="compress">Whether the data is compressed.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task EqualAttributesAreNotShared(bool compress)
    {
        var strokes = new StrokeCollection();
        for (var index = 0; index < SharingStrokes; index++)
        {
            var stroke = InkSerializedFormatTestData.HimetricStroke(index, 0, index + Step, Step);
            stroke.DrawingAttributes.Width = FractionalWidth + (index % Variants);
            stroke.DrawingAttributes.Color = index % Variants == 0 ? Colors.Black : Colors.Blue;
            strokes.Add(stroke);
        }

        var loaded = InkSerializedFormatTestData.RoundTrip(strokes, compress);
        for (var index = 0; index < SharingStrokes; index++)
        {
            await Assert.That(InkSerializedFormatTestData.Describe(loaded[index])).IsEqualTo(InkSerializedFormatTestData.Describe(strokes[index]));
            await Assert.That(ReferenceEquals(loaded[index].DrawingAttributes, loaded[(index + Variants) % SharingStrokes].DrawingAttributes)).IsFalse();
        }
    }

    /// <summary>A stream of the first version that stores only a width gives the stylus an ellipse that is as high as it is wide, and writes the same bytes back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WidthWithoutHeightMakesACircle()
    {
        var bytes = Build(WidthOnly);
        var loaded = InkSerializedFormatTestData.Load(bytes);
        var attributes = loaded[0].DrawingAttributes;
        await Assert.That(attributes.StylusTip).IsEqualTo(StylusTip.Ellipse);
        await Assert.That(attributes.Height).IsEqualTo(attributes.Width);
        await Assert.That(InkSerializedFormatTestData.Hex(InkSerializedFormatTestData.Save(loaded, false))).IsEqualTo(InkSerializedFormatTestData.Hex(bytes));
    }

    /// <summary>A raster operation that marks a highlighter makes the attributes a highlighter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HighlighterRasterOperationIsRead()
    {
        var loaded = InkSerializedFormatTestData.Load(Build(HighlighterOperation));
        await Assert.That(loaded[0].DrawingAttributes.IsHighlighter).IsTrue();
        var resaved = InkSerializedFormatTestData.RoundTrip(loaded, false);
        await Assert.That(resaved[0].DrawingAttributes.IsHighlighter).IsTrue();
        await Assert.That(InkSerializedFormatTestData.Load(Build(WidthAndHeight))[0].DrawingAttributes.IsHighlighter).IsFalse();
    }

    /// <summary>A transparency turns into the opposite alpha channel, and a rectangular pen tip into a rectangular stylus tip.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransparencyAndPenTipAreRead()
    {
        var transparent = InkSerializedFormatTestData.Load(Build(HalfTransparency))[0].DrawingAttributes;
        await Assert.That(transparent.Color.A).IsEqualTo(HalfAlpha);
        var rectangle = InkSerializedFormatTestData.Load(Build(RectanglePenTip))[0].DrawingAttributes;
        await Assert.That(rectangle.StylusTip).IsEqualTo(StylusTip.Rectangle);
    }

    /// <summary>Builds a stream of the first version around drawing attributes, with the stroke of two points.</summary>
    /// <param name="attributes">The bytes of the drawing attributes.</param>
    /// <returns>The stream.</returns>
    private static byte[] Build(byte[] attributes)
    {
        List<byte> body = [0x03, (byte)attributes.Length];
        body.AddRange(attributes);
        body.AddRange(FixtureStroke);
        List<byte> bytes = [0x00, (byte)body.Count];
        bytes.AddRange(body);
        return bytes.ToArray();
    }

    /// <summary>Gets how far a size may differ after a round trip, which is a thousandth of a HIMETRIC unit.</summary>
    /// <param name="size">The size in device independent units.</param>
    /// <returns>The tolerance.</returns>
    private static double Tolerance(double size) => (InkSerializedFormatTestData.HimetricToAvalon / FractionSteps) + (size * RelativeError);
}

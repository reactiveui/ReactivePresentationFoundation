// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks that the points of strokes, their pressure, and their other packet properties survive a save and a load.</summary>
public sealed class InkSerializedFormatRoundTripTests
{
    /// <summary>The number of points of the strokes with many points.</summary>
    private const int ManyPoints = 5000;

    /// <summary>The number of strokes of the collections with many strokes.</summary>
    private const int ManyStrokes = 40;

    /// <summary>A large position in HIMETRIC units, which is near the limit of what a point can hold.</summary>
    private const int LargePosition = 2_000_000_000;

    /// <summary>A negative position in HIMETRIC units.</summary>
    private const int NegativePosition = -1_999_999_999;

    /// <summary>The step between the points of a stroke in HIMETRIC units.</summary>
    private const int Step = 13;

    /// <summary>The pressure of a point that is pressed as hard as possible.</summary>
    private const float FullPressure = 1.0F;

    /// <summary>The pressure of a point that is pressed lightly.</summary>
    private const float LightPressure = 0.1F;

    /// <summary>The number of points of a short stroke.</summary>
    private const int TwoPoints = 2;

    /// <summary>The pressure that a point has by default.</summary>
    private const float HalfPressure = 0.5F;

    /// <summary>The resolution of the custom property.</summary>
    private const float CustomResolution = 2.5F;

    /// <summary>The number of points of the stroke with a few points.</summary>
    private const int FewPoints = 3;

    /// <summary>The modulus of the tilt values of the points.</summary>
    private const int TiltRange = 3600;

    /// <summary>The seed of the generator of the values of the points.</summary>
    private const uint Seed = 11;

    /// <summary>The factor of the generator of the values of the points.</summary>
    private const uint GeneratorFactor = 1_664_525;

    /// <summary>The increment of the generator of the values of the points.</summary>
    private const uint GeneratorIncrement = 1_013_904_223;

    /// <summary>The identifier of the property that the point descriptions use besides the known properties.</summary>
    private static readonly Guid CustomPropertyId = new("0f0f0f0f-1111-2222-3333-444444444444");

    /// <summary>The identifier of the second property that the point descriptions use besides the known properties.</summary>
    private static readonly Guid SecondCustomPropertyId = new("0f0f0f0f-5555-6666-7777-888888888888");

    /// <summary>No strokes, one stroke and many strokes survive a save and a load, with and without compression.</summary>
    /// <param name="compress">Whether the data is compressed.</param>
    /// <param name="count">The number of strokes.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, 0)]
    [Arguments(false, 0)]
    [Arguments(true, 1)]
    [Arguments(false, 1)]
    [Arguments(true, ManyStrokes)]
    [Arguments(false, ManyStrokes)]
    public async Task StrokesSurviveARoundTrip(bool compress, int count)
    {
        var strokes = new StrokeCollection();
        for (var index = 0; index < count; index++)
        {
            strokes.Add(InkSerializedFormatTestData.HimetricStroke(index, -index, index * Step, index + 1, Step, index));
        }

        var loaded = InkSerializedFormatTestData.RoundTrip(strokes, compress);
        await Assert.That(loaded.Count).IsEqualTo(count);
        for (var index = 0; index < count; index++)
        {
            await Assert.That(InkSerializedFormatTestData.Describe(loaded[index])).IsEqualTo(InkSerializedFormatTestData.Describe(strokes[index]));
        }
    }

    /// <summary>Strokes with thousands of points, with large and negative positions, survive a round trip.</summary>
    /// <param name="compress">Whether the data is compressed.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ManyPointsAndExtremePositionsSurviveARoundTrip(bool compress)
    {
        var steady = new int[ManyPoints * InkSerializedFormatTestData.ValuesPerPosition];
        var scattered = new int[steady.Length];
        var state = Seed;
        for (var index = 0; index < ManyPoints; index++)
        {
            state = unchecked((state * GeneratorFactor) + GeneratorIncrement);
            steady[index * InkSerializedFormatTestData.ValuesPerPosition] = index * Step;
            steady[(index * InkSerializedFormatTestData.ValuesPerPosition) + 1] = NegativePosition + index;
            scattered[index * InkSerializedFormatTestData.ValuesPerPosition] = (int)(state >> 1) - (int.MaxValue >> 1);
            scattered[(index * InkSerializedFormatTestData.ValuesPerPosition) + 1] = index % TwoPoints == 0 ? LargePosition - index : NegativePosition;
        }

        var strokes = new StrokeCollection { InkSerializedFormatTestData.HimetricStroke(steady), InkSerializedFormatTestData.HimetricStroke(scattered) };
        var loaded = InkSerializedFormatTestData.RoundTrip(strokes, compress);
        await Assert.That(loaded.Count).IsEqualTo(TwoPoints);
        await Assert.That(InkSerializedFormatTestData.Join(InkSerializedFormatTestData.Positions(loaded[0]))).IsEqualTo(InkSerializedFormatTestData.Join(steady));
        await Assert.That(InkSerializedFormatTestData.Join(InkSerializedFormatTestData.Positions(loaded[1]))).IsEqualTo(InkSerializedFormatTestData.Join(scattered));
    }

    /// <summary>A stroke whose points all have the default pressure is saved without pressure, and its points still have the default pressure afterwards.</summary>
    /// <param name="compress">Whether the data is compressed.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task DefaultPressureIsNotStored(bool compress)
    {
        var strokes = new StrokeCollection { InkSerializedFormatTestData.HimetricStroke(0, 0, Step, Step, Step * TwoPoints, Step) };
        var bytes = InkSerializedFormatTestData.Save(strokes, compress);
        var loaded = InkSerializedFormatTestData.Load(bytes);
        await Assert.That(loaded[0].StylusPoints.Description.PropertyCount).IsEqualTo(FewPoints);
        foreach (var point in loaded[0].StylusPoints)
        {
            await Assert.That(point.PressureFactor).IsEqualTo(HalfPressure);
        }

        var pressured = InkSerializedFormatTestData.HimetricStroke(0, 0, Step, Step, Step * TwoPoints, Step);
        pressured.StylusPoints[1] = new(pressured.StylusPoints[1].X, pressured.StylusPoints[1].Y, FullPressure);
        var withPressure = InkSerializedFormatTestData.Save(new StrokeCollection { pressured }, compress);
        await Assert.That(withPressure.Length).IsGreaterThan(bytes.Length);
    }

    /// <summary>The pressure of every point survives a round trip when any point has a pressure other than the default.</summary>
    /// <param name="compress">Whether the data is compressed.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task PressureSurvivesARoundTrip(bool compress)
    {
        var stroke = InkSerializedFormatTestData.HimetricStroke(0, 0, Step, Step, Step * TwoPoints, Step, Step * FewPoints, Step);
        var pressures = new[] { 0.0F, LightPressure, FullPressure, HalfPressure };
        for (var index = 0; index < pressures.Length; index++)
        {
            stroke.StylusPoints[index] = new(stroke.StylusPoints[index].X, stroke.StylusPoints[index].Y, pressures[index]);
        }

        var loaded = InkSerializedFormatTestData.RoundTrip(new StrokeCollection { stroke }, compress);
        await Assert.That(InkSerializedFormatTestData.Describe(loaded[0])).IsEqualTo(InkSerializedFormatTestData.Describe(stroke));
        await Assert.That(loaded[0].StylusPoints[2].PressureFactor).IsEqualTo(FullPressure);
        await Assert.That(loaded[0].StylusPoints[0].PressureFactor).IsEqualTo(0.0F);
    }

    /// <summary>Additional packet properties, with their ranges, units and resolutions, survive a round trip, also when the pressure is stored.</summary>
    /// <param name="compress">Whether the data is compressed.</param>
    /// <param name="withPressure">Whether the stroke has pressure other than the default.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, true)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(false, false)]
    public async Task AdditionalPropertiesSurviveARoundTrip(bool compress, bool withPressure)
    {
        var stroke = CreateTiltedStroke(withPressure);
        var loaded = InkSerializedFormatTestData.RoundTrip(new StrokeCollection { stroke }, compress);
        await Assert.That(InkSerializedFormatTestData.Describe(loaded[0])).IsEqualTo(InkSerializedFormatTestData.Describe(stroke));
        var description = loaded[0].StylusPoints.Description;
        await Assert.That(description.HasProperty(StylusPointProperties.XTiltOrientation)).IsTrue();
        await Assert.That(description.HasProperty(new(CustomPropertyId, false))).IsTrue();
        var custom = description.GetPropertyInfo(new(CustomPropertyId, false));
        await Assert.That(custom.Minimum).IsEqualTo(-FewPoints);
        await Assert.That(custom.Maximum).IsEqualTo(ManyStrokes);
        await Assert.That(custom.Unit).IsEqualTo(StylusPointPropertyUnit.Centimeters);
        await Assert.That(custom.Resolution).IsEqualTo(CustomResolution);
    }

    /// <summary>Strokes with different point descriptions in one collection each keep their own description.</summary>
    /// <param name="compress">Whether the data is compressed.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task StrokesWithDifferentDescriptionsKeepTheirOwn(bool compress)
    {
        var strokes = new StrokeCollection
        {
            InkSerializedFormatTestData.HimetricStroke(0, 0, Step, Step),
            CreateTiltedStroke(true),
            InkSerializedFormatTestData.HimetricStroke(Step, Step, Step * TwoPoints, Step),
            CreateTiltedStroke(false),
            CreateCustomStroke(),
        };
        var loaded = InkSerializedFormatTestData.RoundTrip(strokes, compress);
        await Assert.That(loaded.Count).IsEqualTo(strokes.Count);
        for (var index = 0; index < strokes.Count; index++)
        {
            await Assert.That(InkSerializedFormatTestData.Describe(loaded[index])).IsEqualTo(InkSerializedFormatTestData.Describe(strokes[index]));
        }
    }

    /// <summary>Buttons of the points are not written, as in WPF, so a stroke whose points have buttons loads without them.</summary>
    /// <param name="compress">Whether the data is compressed.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ButtonsAreNotWritten(bool compress)
    {
        var description = new StylusPointDescription(
        [
            new StylusPointPropertyInfo(StylusPointProperties.X),
            new StylusPointPropertyInfo(StylusPointProperties.Y),
            new StylusPointPropertyInfo(StylusPointProperties.NormalPressure),
            new StylusPointPropertyInfo(StylusPointProperties.TipButton),
        ]);
        var points = new StylusPointCollection(description)
        {
            new StylusPoint(0, 0, HalfPressure, description, [1]),
            new StylusPoint(Step, Step, HalfPressure, description, [0]),
        };
        var loaded = InkSerializedFormatTestData.RoundTrip(new StrokeCollection { new Stroke(points) }, compress);
        await Assert.That(loaded[0].StylusPoints.Description.PropertyCount).IsEqualTo(FewPoints);
        await Assert.That(loaded[0].StylusPoints.Count).IsEqualTo(TwoPoints);
    }

    /// <summary>Creates a stroke whose points have tilt values and a custom property, and optionally pressure.</summary>
    /// <param name="withPressure">Whether the points have pressure other than the default.</param>
    /// <returns>The stroke.</returns>
    private static Stroke CreateTiltedStroke(bool withPressure)
    {
        var description = new StylusPointDescription(
        [
            new StylusPointPropertyInfo(StylusPointProperties.X),
            new StylusPointPropertyInfo(StylusPointProperties.Y),
            new StylusPointPropertyInfo(StylusPointProperties.NormalPressure),
            new StylusPointPropertyInfo(StylusPointProperties.XTiltOrientation),
            new StylusPointPropertyInfo(new StylusPointProperty(CustomPropertyId, false), -FewPoints, ManyStrokes, StylusPointPropertyUnit.Centimeters, CustomResolution),
        ]);
        var points = new StylusPointCollection(description);
        var state = Seed;
        for (var index = 0; index < ManyStrokes; index++)
        {
            state = unchecked((state * GeneratorFactor) + GeneratorIncrement);
            var tilt = (int)(state % TiltRange);
            var pressure = withPressure ? (index % ManyStrokes) / (float)ManyStrokes : HalfPressure;
            var x = index * Step * InkSerializedFormatTestData.HimetricToAvalon;
            var y = index * InkSerializedFormatTestData.HimetricToAvalon;
            points.Add(new StylusPoint(x, y, pressure, description, [tilt, (index % FewPoints) - FewPoints + 1]));
        }

        return new(points);
    }

    /// <summary>Creates a stroke whose points have two custom properties, one of which has the default metrics.</summary>
    /// <returns>The stroke.</returns>
    private static Stroke CreateCustomStroke()
    {
        var description = new StylusPointDescription(
        [
            new StylusPointPropertyInfo(StylusPointProperties.X),
            new StylusPointPropertyInfo(StylusPointProperties.Y),
            new StylusPointPropertyInfo(StylusPointProperties.NormalPressure),
            new StylusPointPropertyInfo(new StylusPointProperty(CustomPropertyId, false)),
            new StylusPointPropertyInfo(new StylusPointProperty(SecondCustomPropertyId, false), int.MinValue, int.MaxValue, StylusPointPropertyUnit.None, 1.0F),
        ]);
        var points = new StylusPointCollection(description);
        for (var index = 0; index < FewPoints; index++)
        {
            points.Add(new StylusPoint(index * InkSerializedFormatTestData.HimetricToAvalon, index * InkSerializedFormatTestData.HimetricToAvalon, HalfPressure, description, [index, -index]));
        }

        return new(points);
    }
}

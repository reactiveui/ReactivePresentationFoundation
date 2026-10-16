// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises the operational contracts of two-dimensional vectors.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Globalization", "CA1305", Justification = "Tests deliberately exercise the canonical invariant Parse overload and default ToString contract.")]
public sealed class VectorContractsTests
{
    /// <summary>The invariant serialized vector.</summary>
    private const string InvariantText = "1.5,-2.25";

    /// <summary>The SecondHorizontalComponent fixture value.</summary>
    private const double SecondHorizontalComponent = -2;

    /// <summary>The TextVerticalComponent fixture value.</summary>
    private const double TextVerticalComponent = -2.25;

    /// <summary>The ReciprocalNormalizedHorizontal fixture value.</summary>
    private const double ReciprocalNormalizedHorizontal = 0.6000000000000001;

    /// <summary>The TextHorizontalComponent fixture value.</summary>
    private const double TextHorizontalComponent = 1.5;

    /// <summary>The PointHorizontal fixture value.</summary>
    private const double PointHorizontal = 10;

    /// <summary>The SignedArea fixture value.</summary>
    private const double SignedArea = 11;

    /// <summary>The TranslatedHorizontal fixture value.</summary>
    private const double TranslatedHorizontal = 13;

    /// <summary>The NormalizationTolerance fixture value.</summary>
    private const double NormalizationTolerance = 1e-14;

    /// <summary>The ScaleFactor fixture value.</summary>
    private const double ScaleFactor = 2;

    /// <summary>The PointVertical fixture value.</summary>
    private const double PointVertical = 20;

    /// <summary>The TranslatedVertical fixture value.</summary>
    private const double TranslatedVertical = 24;

    /// <summary>The MagnitudeSquared fixture value.</summary>
    private const double MagnitudeSquared = 25;

    /// <summary>The HorizontalComponent fixture value.</summary>
    private const double HorizontalComponent = 3;

    /// <summary>The VerticalComponent fixture value.</summary>
    private const double VerticalComponent = 4;

    /// <summary>The Magnitude fixture value.</summary>
    private const double Magnitude = 5;

    /// <summary>The QuarterTurnDegrees fixture value.</summary>
    private const double QuarterTurnDegrees = 90;

    /// <summary>Displacements compose with points and support the canonical algebra operations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AlgebraComposesDisplacementsAndPreservesOrientation()
    {
        var first = new Vector(HorizontalComponent, VerticalComponent);
        var second = new Vector(SecondHorizontalComponent, 1);
        await Assert.That(first.Length).IsEqualTo(Magnitude);
        await Assert.That(first.LengthSquared).IsEqualTo(MagnitudeSquared);
        await Assert.That(first + second).IsEqualTo(new(1, Magnitude));
        await Assert.That(first - second).IsEqualTo(new(Magnitude, HorizontalComponent));
        await Assert.That(first * second).IsEqualTo(SecondHorizontalComponent);
        await Assert.That(Vector.CrossProduct(first, second)).IsEqualTo(SignedArea);
        await Assert.That(Vector.Determinant(first, second)).IsEqualTo(SignedArea);
        await Assert.That(first * ScaleFactor).IsEqualTo(ScaleFactor * first);
        await Assert.That(first / ScaleFactor).IsEqualTo(new(TextHorizontalComponent, ScaleFactor));
        await Assert.That(first + new Point(PointHorizontal, PointVertical)).IsEqualTo(new(TranslatedHorizontal, TranslatedVertical));
        await Assert.That(Vector.AngleBetween(new(1, 0), new(0, 1))).IsEqualTo(QuarterTurnDegrees);
        await Assert.That(Vector.AngleBetween(new(0, 1), new(1, 0))).IsEqualTo(-QuarterTurnDegrees);
        first.Negate();
        await Assert.That(first).IsEqualTo(new(-HorizontalComponent, -VerticalComponent));
        await Assert.That((Point)first).IsEqualTo(new(-HorizontalComponent, -VerticalComponent));
        await Assert.That((Size)first).IsEqualTo(new(HorizontalComponent, VerticalComponent));
    }

    /// <summary>Matrix transformation applies linear components and ignores translation for vectors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MatrixTransformationIgnoresTranslation()
    {
        var vector = new Vector(HorizontalComponent, VerticalComponent);
        var matrix = new System.Windows.Media.Matrix(ScaleFactor, 0, 0, 1, PointHorizontal, PointVertical);
        await Assert.That(vector * matrix).IsEqualTo(new(HorizontalComponent * ScaleFactor, VerticalComponent));
        await Assert.That(Vector.Multiply(vector, matrix)).IsEqualTo(vector * matrix);
    }

    /// <summary>Normalization preserves WPF reciprocal rounding and subnormal behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NormalizeUsesReciprocalScaling()
    {
        var huge = new Vector(double.MaxValue, double.MaxValue);
        var tiny = new Vector(double.Epsilon, 0);
        var zero = default(Vector);
        huge.Normalize();
        tiny.Normalize();
        zero.Normalize();
        await Assert.That(Math.Abs(huge.Length - 1) < NormalizationTolerance).IsTrue();
        await Assert.That(double.IsNaN(tiny.X) && double.IsNaN(tiny.Y)).IsTrue();
        await Assert.That(double.IsNaN(zero.X) && double.IsNaN(zero.Y)).IsTrue();
        var ordinary = new Vector(HorizontalComponent, VerticalComponent);
        ordinary.Normalize();
        await Assert.That(BitConverter.DoubleToInt64Bits(ordinary.X)).IsEqualTo(BitConverter.DoubleToInt64Bits(ReciprocalNormalizedHorizontal));
    }

    /// <summary>Value equality and operators intentionally differ for NaN components.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NaNValueEqualityDiffersFromOperatorEquality()
    {
        var first = new Vector(double.NaN, -0.0);
        var second = new Vector(double.NaN, 0.0);
        await Assert.That(first.Equals(second)).IsTrue();
        await Assert.That(Vector.Equals(first, second)).IsTrue();
        await Assert.That(first == second).IsFalse();
        await Assert.That(first != second).IsTrue();
        await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
    }

    /// <summary>Formatting selects an unambiguous culture separator and Parse remains invariant.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NumericTextRoundTripsAcrossCultures()
    {
        var value = new Vector(TextHorizontalComponent, TextVerticalComponent);
        var french = CultureInfo.GetCultureInfo("fr-FR");
        var converter = TypeDescriptor.GetConverter(typeof(Vector));
        await Assert.That(value.ToString(french)).IsEqualTo("1,5;-2,25");
        await Assert.That(((IFormattable)value).ToString("F1", CultureInfo.InvariantCulture)).IsEqualTo("1.5,-2.2");
        await Assert.That(Vector.Parse(" 1.5, -2.25 ")).IsEqualTo(value);
        await Assert.That(Vector.Parse("1.5 -2.25")).IsEqualTo(value);
        await Assert.That((Vector)converter.ConvertFrom(null, french, InvariantText)!).IsEqualTo(value);
        await Assert.That((string)converter.ConvertTo(null, french, value, typeof(string))!).IsEqualTo("1,5;-2,25");
    }

    /// <summary>XAML serialization is discovered through metadata and remains invariant.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValueSerializerUsesInvariantText()
    {
        var serializer = System.Windows.Markup.ValueSerializer.GetSerializerFor(typeof(Vector));
        await Assert.That(serializer is System.Windows.Converters.VectorValueSerializer).IsTrue();
        await Assert.That(serializer!.CanConvertToString(new Vector(1, ScaleFactor), null)).IsTrue();
        await Assert.That(serializer.CanConvertToString("1,2", null)).IsFalse();
        await Assert.That(serializer.ConvertToString(new Vector(TextHorizontalComponent, TextVerticalComponent), null)).IsEqualTo(InvariantText);
        await Assert.That((Vector)serializer.ConvertFromString(InvariantText, null)).IsEqualTo(new(TextHorizontalComponent, TextVerticalComponent));
    }

    /// <summary>Custom formatting receives numeric format strings and the separator as a character.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomFormatterReceivesNumbersAndSeparator()
    {
        var provider = new GeometryFormattingProvider();
        var vector = new Vector(TextHorizontalComponent, TextVerticalComponent);
        await Assert.That(((IFormattable)vector).ToString("F1", provider)).IsEqualTo("<1.5><;><-2.2>");
        await Assert.That(string.Join(',', provider.Calls)).IsEqualTo("Double:F1,Char:(null),Double:F1");
    }

    /// <summary>Parsing rejects missing and surplus components and malformed separators.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NumericTextRejectsMalformedVectors()
    {
        var rejected = true;
        foreach (var source in new[] { string.Empty, "1", ",1", "1,,2", "1,2,", "1,2,3", "1 2 3" })
        {
            try
            {
                _ = Vector.Parse(source);
                rejected = false;
            }
            catch (InvalidOperationException)
            {
            }
        }

        await Assert.That(rejected).IsTrue();
    }
}

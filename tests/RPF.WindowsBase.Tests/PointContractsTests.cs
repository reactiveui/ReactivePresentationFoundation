// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Media;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises mutable coordinates, affine transformation and text/component-model contracts.</summary>
public sealed class PointContractsTests
{
    /// <summary>The invariant serialized coordinate pair.</summary>
    private const string InvariantText = "1.5,-2.25";

    /// <summary>The PairCoordinate fixture coordinate.</summary>
    private const double PairCoordinate = 2;

    /// <summary>The InitialHorizontal fixture coordinate.</summary>
    private const double InitialHorizontal = 3;

    /// <summary>The InitialVertical fixture coordinate.</summary>
    private const double InitialVertical = 4;

    /// <summary>The TranslatedCoordinate fixture coordinate.</summary>
    private const double TranslatedCoordinate = 5;

    /// <summary>The TransformedVertical fixture coordinate.</summary>
    private const double TransformedVertical = 10;

    /// <summary>The TransformedHorizontal fixture coordinate.</summary>
    private const double TransformedHorizontal = 11;

    /// <summary>The NegativeOffset fixture coordinate.</summary>
    private const double NegativeOffset = -2;

    /// <summary>The NegativeHorizontal fixture coordinate.</summary>
    private const double NegativeHorizontal = -3;

    /// <summary>The NegativeVertical fixture coordinate.</summary>
    private const double NegativeVertical = -4;

    /// <summary>The TextHorizontal fixture coordinate.</summary>
    private const double TextHorizontal = 1.5;

    /// <summary>The TextVertical fixture coordinate.</summary>
    private const double TextVertical = -2.25;

    /// <summary>Coordinate mutations, value copying and additive deconstruction remain coherent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoordinatesAreMutableValues()
    {
        var point = new Point(x: InitialHorizontal, y: InitialVertical);
        var copy = point;
        copy.X = NegativeOffset;
        copy.Y = 1;
        point.Offset(offsetX: 1, offsetY: NegativeOffset);
        await Assert.That(point).IsEqualTo(new(InitialVertical, PairCoordinate));
        await Assert.That(copy).IsEqualTo(new(NegativeOffset, 1));
        var (horizontal, vertical) = point;
        await Assert.That(horizontal).IsEqualTo(point.X);
        await Assert.That(vertical).IsEqualTo(point.Y);
        point.Deconstruct(X: out horizontal, Y: out vertical);
        await Assert.That(horizontal).IsEqualTo(point.X);
        await Assert.That(vertical).IsEqualTo(point.Y);
        await Assert.That(default(Point)).IsEqualTo(new(0, 0));
    }

    /// <summary>Points compose with displacements and convert to components or nonnegative dimensions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArithmeticPreservesCoordinateAndDisplacementRoles()
    {
        var point = new Point(InitialHorizontal, InitialVertical);
        var vector = new Vector(NegativeOffset, 1);
        await Assert.That(point + vector).IsEqualTo(new(1, TranslatedCoordinate));
        await Assert.That(Point.Add(point, vector)).IsEqualTo(point + vector);
        await Assert.That(point - vector).IsEqualTo(new(TranslatedCoordinate, InitialHorizontal));
        await Assert.That(Point.Subtract(point, vector)).IsEqualTo(point - vector);
        await Assert.That(point - new Point(1, PairCoordinate)).IsEqualTo(new(PairCoordinate, PairCoordinate));
        await Assert.That(Point.Subtract(point, new Point(1, PairCoordinate))).IsEqualTo(new(PairCoordinate, PairCoordinate));
        await Assert.That((Vector)new Point(NegativeHorizontal, NegativeVertical)).IsEqualTo(new(NegativeHorizontal, NegativeVertical));
        await Assert.That((Size)new Point(NegativeHorizontal, NegativeVertical)).IsEqualTo(new(InitialHorizontal, InitialVertical));
    }

    /// <summary>Affine translation and nonfinite identity transformations use Matrix's canonical path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AffineTransformationUsesMatrixSemantics()
    {
        var point = new Point(InitialHorizontal, InitialVertical);
        var matrix = new Matrix(PairCoordinate, 0, 0, InitialHorizontal, TranslatedCoordinate, NegativeOffset);
        await Assert.That(point * matrix).IsEqualTo(new(TransformedHorizontal, TransformedVertical));
        await Assert.That(Point.Multiply(point, matrix)).IsEqualTo(point * matrix);
        var nonfinite = new Point(double.NaN, double.PositiveInfinity);
        await Assert.That((nonfinite * Matrix.Identity).Equals(nonfinite)).IsTrue();
    }

    /// <summary>NaN value equality differs from operators, with equal-value hashing and mutable setters.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NaNEqualityMatchesCanonicalValueAndOperatorPolicies()
    {
        var first = new Point(double.NaN, -0.0);
        var second = new Point(double.NaN, 0.0);
        await Assert.That(first.Equals(second)).IsTrue();
        await Assert.That(Point.Equals(first, second)).IsTrue();
        await Assert.That(first.Equals((object)second)).IsTrue();
        await Assert.That(first == second).IsFalse();
        await Assert.That(first != second).IsTrue();
        await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
        await Assert.That(first.Equals(null)).IsFalse();
    }

    /// <summary>Invariant parsing and converter input are distinct from culture-aware formatting.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextAndConverterRespectCanonicalCulturePolicies()
    {
        var point = new Point(TextHorizontal, TextVertical);
        var french = CultureInfo.GetCultureInfo("fr-FR");
        var converter = new PointConverter();
        await Assert.That(Point.Parse(" 1.5, -2.25 ")).IsEqualTo(point);
        await Assert.That(Point.Parse("1.5 -2.25")).IsEqualTo(point);
        await Assert.That(point.ToString(french)).IsEqualTo("1,5;-2,25");
        await Assert.That(((IFormattable)point).ToString("F1", CultureInfo.InvariantCulture)).IsEqualTo("1.5,-2.2");
        await Assert.That((Point)converter.ConvertFrom(null, french, InvariantText)).IsEqualTo(point);
        await Assert.That((string)converter.ConvertTo(null, french, point, typeof(string))).IsEqualTo("1,5;-2,25");
        await Assert.That(converter.CanConvertFrom(typeof(InstanceDescriptor))).IsTrue();
        var descriptor = new InstanceDescriptor(typeof(Point).GetConstructor([typeof(double), typeof(double)]), new object[] { point.X, point.Y });
        await Assert.That((Point)converter.ConvertFrom(descriptor)!).IsEqualTo(point);
        await Assert.That((string)converter.ConvertTo(null, CultureInfo.InvariantCulture, null, typeof(string))).IsEqualTo(string.Empty);
    }

    /// <summary>Composite formatting passes numeric formats and the separator through the custom formatter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomFormatterReceivesCoordinatesAndSeparatorInOrder()
    {
        var provider = new FormattingProvider();
        var point = new Point(TextHorizontal, TextVertical);
        await Assert.That(((IFormattable)point).ToString("F1", provider)).IsEqualTo("<1.5><;><-2.2>");
        await Assert.That(string.Join('|', provider.Calls)).IsEqualTo(
            "provider:NumberFormatInfo|provider:ICustomFormatter|format:Double:F1|format:Char:<null>|format:Double:F1");
    }

    /// <summary>Metadata discovery supplies a converter and invariant XAML serializer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetadataDiscoveryAndValueSerializationWork()
    {
        var serializer = System.Windows.Markup.ValueSerializer.GetSerializerFor(typeof(Point));
        await Assert.That(serializer is System.Windows.Converters.PointValueSerializer).IsTrue();
        await Assert.That(TypeDescriptor.GetConverter(typeof(Point)) is PointConverter).IsTrue();
        await Assert.That(serializer!.CanConvertFromString(null, null)).IsTrue();
        await Assert.That(serializer.CanConvertToString(new Point(1, PairCoordinate), null)).IsTrue();
        await Assert.That(serializer.CanConvertToString("1,2", null)).IsFalse();
        await Assert.That(serializer.ConvertToString(new Point(TextHorizontal, TextVertical), null)).IsEqualTo(InvariantText);
        await Assert.That((Point)serializer.ConvertFromString(InvariantText, null)).IsEqualTo(new(TextHorizontal, TextVertical));
        var nullable = new NullabilityInfoContext();
        await Assert.That(nullable.Create(typeof(Point).GetMethod(nameof(Point.Parse))!.GetParameters()[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Missing components and malformed separators fail while invalid numeric tokens preserve FormatException.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MalformedTextAndNullSerializationFailWithCanonicalTypes()
    {
        foreach (var source in new string?[] { null, string.Empty, "1", ",1", "1,,2", "1,2,", "1,2,3", "1 2 3" })
        {
            var rejected = false;
            try
            {
                _ = Point.Parse(source);
            }
            catch (InvalidOperationException)
            {
                rejected = true;
            }

            await Assert.That(rejected).IsTrue();
        }

        var invalidNumber = false;
        try
        {
            _ = Point.Parse("word,2");
        }
        catch (FormatException)
        {
            invalidNumber = true;
        }

        await Assert.That(invalidNumber).IsTrue();
        var unsupportedNull = false;
        try
        {
            _ = new System.Windows.Converters.PointValueSerializer().ConvertFromString(null, null);
        }
        catch (NotSupportedException)
        {
            unsupportedNull = true;
        }

        await Assert.That(unsupportedNull).IsTrue();
    }

    /// <summary>Observes custom formatting while supplying French numeric separators.</summary>
    private sealed class FormattingProvider : IFormatProvider, ICustomFormatter
    {
        /// <summary>Gets the provider and formatter calls in order.</summary>
        public List<string> Calls { get; } = [];

        /// <inheritdoc/>
        public object? GetFormat(Type? formatType)
        {
            Calls.Add($"provider:{formatType?.Name}");
            if (formatType == typeof(ICustomFormatter))
            {
                return this;
            }

            return formatType == typeof(NumberFormatInfo) ? CultureInfo.GetCultureInfo("fr-FR").NumberFormat : null;
        }

        /// <inheritdoc/>
        public string Format(string? format, object? arg, IFormatProvider? formatProvider)
        {
            Calls.Add($"format:{arg?.GetType().Name}:{format ?? "<null>"}");
            var text = arg is IFormattable formatted ? formatted.ToString(format, CultureInfo.InvariantCulture) : arg?.ToString();
            return $"<{text}>";
        }
    }
}

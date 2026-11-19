// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises inclusive bounds, mutation, empty sentinels, and formatting.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Globalization", "CA1305", Justification = "The public Parse(string) contract is invariant and is the contract under test.")]
public sealed class RectContractsTests
{
    /// <summary>The invariant rectangle fixture text.</summary>
    private const string InvariantRectText = "1.5,2,3,4";

    /// <summary>A distinguishable geometry fixture component.</summary>
    private const double Five = 5;

    /// <summary>A distinguishable geometry fixture component.</summary>
    private const double Seven = 7;

    /// <summary>A distinguishable geometry fixture component.</summary>
    private const double Two = 2;

    /// <summary>A distinguishable geometry fixture component.</summary>
    private const double Four = 4;

    /// <summary>A distinguishable geometry fixture component.</summary>
    private const double NegativeFour = -4;

    /// <summary>A distinguishable geometry fixture component.</summary>
    private const double NegativeFive = -5;

    /// <summary>A distinguishable geometry fixture component.</summary>
    private const double Three = 3;

    /// <summary>A distinguishable geometry fixture component.</summary>
    private const double Nine = 9;

    /// <summary>A distinguishable geometry fixture component.</summary>
    private const double NegativeTwo = -2;

    /// <summary>The amount that reduces a unit dimension to zero when applied twice.</summary>
    private const double NegativeHalf = -0.5;

    /// <summary>A distinguishable geometry fixture component.</summary>
    private const double NegativeThree = -3;

    /// <summary>A distinguishable geometry fixture component.</summary>
    private const double NegativeEight = -8;

    /// <summary>A distinguishable geometry fixture component.</summary>
    private const double NegativeEighteen = -18;

    /// <summary>A distinguishable geometry fixture component.</summary>
    private const double Six = 6;

    /// <summary>A distinguishable geometry fixture component.</summary>
    private const double Twelve = 12;

    /// <summary>A distinguishable geometry fixture component.</summary>
    private const double NegativeSeven = -7;

    /// <summary>A distinguishable geometry fixture component.</summary>
    private const double NegativeSeventeen = -17;

    /// <summary>A distinguishable geometry fixture component.</summary>
    private const double Eight = 8;

    /// <summary>A distinguishable geometry fixture component.</summary>
    private const double Sixteen = 16;

    /// <summary>A distinguishable geometry fixture component.</summary>
    private const double Fractional = 1.5;

    /// <summary>A distinguishable geometry fixture component.</summary>
    private const double Ten = 10;

    /// <summary>Constructors normalize point order and signed vectors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorsNormalizeEndpoints()
    {
        await Assert.That(new Rect(new Point(Five, Seven), new Point(1, Two))).IsEqualTo(new(1, Two, Four, Five));
        await Assert.That(new Rect(new Point(Five, Seven), new Vector(NegativeFour, NegativeFive))).IsEqualTo(new(1, Two, Four, Five));
        await Assert.That(new Rect(Size.Empty).IsEmpty).IsTrue();
    }

    /// <summary>Containment and intersection include shared edges and zero-area bounds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EdgesAndDegenerateBoundsAreInclusive()
    {
        var rect = new Rect(1, Two, Four, Five);
        await Assert.That(rect.Contains(new Point(Five, Seven))).IsTrue();
        await Assert.That(rect.Contains(new Rect(Five, Seven, 0, 0))).IsTrue();
        await Assert.That(rect.IntersectsWith(new(Five, Seven, Two, Three))).IsTrue();
        await Assert.That(Rect.Intersect(rect, new(Five, Seven, Two, Three))).IsEqualTo(new(Five, Seven, 0, 0));
        await Assert.That(rect.Contains(Rect.Empty)).IsFalse();
    }

    /// <summary>Empty uses infinite sentinels and union adopts the other operand.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyBoundsHaveCanonicalBehavior()
    {
        var empty = Rect.Empty;
        await Assert.That(empty.Left).IsEqualTo(double.PositiveInfinity);
        await Assert.That(empty.Right).IsEqualTo(double.NegativeInfinity);
        await Assert.That(empty.Size).IsEqualTo(Size.Empty);
        await Assert.That(empty.Contains(0, 0)).IsFalse();
        empty.Union(new Point(Three, Four));
        await Assert.That(empty).IsEqualTo(new(Three, Four, 0, 0));
        await Assert.That(Rect.Intersect(empty, new(Nine, Nine, 1, 1)).IsEmpty).IsTrue();
    }

    /// <summary>Mutations operate on independent struct copies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MutationAndNegativeScalePreserveValueSemantics()
    {
        var original = new Rect(1, Two, Three, Four);
        var changed = original;
        changed.Scale(NegativeTwo, NegativeThree);
        await Assert.That(changed).IsEqualTo(new(NegativeEight, NegativeEighteen, Six, Twelve));
        changed.Offset(new(Two, Three));
        changed.Inflate(1, Two);
        await Assert.That(changed).IsEqualTo(new(NegativeSeven, NegativeSeventeen, Eight, Sixteen));
        await Assert.That(original).IsEqualTo(new(1, Two, Three, Four));
    }

    /// <summary>Contraction beyond one dimension produces empty bounds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OverContractionBecomesEmpty()
    {
        await Assert.That(Rect.Inflate(new(0, 0, Four, Four), NegativeTwo, NegativeTwo)).IsEqualTo(new(Two, Two, 0, 0));
        await Assert.That(Rect.Inflate(new(0, 0, Four, Four), NegativeThree, 0).IsEmpty).IsTrue();
    }

    /// <summary>Floating-point NaNs distinguish operator and value equality.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NaNValueEqualityDiffersFromNumericEquality()
    {
        var first = new Rect(double.NaN, 0, 1, 1);
        var second = first;
        await Assert.That(first == second).IsFalse();
        await Assert.That(first.Equals(second)).IsTrue();
        await Assert.That(Rect.Empty.GetHashCode()).IsEqualTo(0);
        var dimensions = new Rect(0, 0, double.NaN, 1);
        dimensions.Inflate(1, 1);
        await Assert.That(dimensions.IsEmpty).IsTrue();
    }

    /// <summary>Inflation produces empty bounds when either resulting dimension is NaN.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InflationWithNaNDimensionsProducesEmpty()
    {
        var source = new Rect(0, 0, 1, 1);
        await Assert.That(Rect.Inflate(source, double.NaN, 0).IsEmpty).IsTrue();
        await Assert.That(Rect.Inflate(source, 0, double.NaN).IsEmpty).IsTrue();
        var infinite = new Rect(0, 0, double.PositiveInfinity, 1);
        infinite.Inflate(double.NegativeInfinity, 0);
        await Assert.That(infinite.IsEmpty).IsTrue();
        var point = Rect.Inflate(source, NegativeHalf, NegativeHalf);
        await Assert.That(point.IsEmpty).IsFalse();
        await Assert.That(point.Width).IsEqualTo(0);
        await Assert.That(point.Height).IsEqualTo(0);
    }

    /// <summary>Invariant parsing and culture-aware formatting round-trip ordinary bounds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParsingAndFormattingHonorCulture()
    {
        var value = Rect.Parse("1.5, 2, 3, 4");
        await Assert.That(value).IsEqualTo(new(Fractional, Two, Three, Four));
        await Assert.That(value.ToString(CultureInfo.GetCultureInfo("fr-FR"))).IsEqualTo("1,5;2;3;4");
        await Assert.That(((IFormattable)value).ToString("F1", CultureInfo.InvariantCulture)).IsEqualTo("1.5,2.0,3.0,4.0");
        await Assert.That(Rect.Parse("Empty").IsEmpty).IsTrue();
    }

    /// <summary>Setters, union, and static operations retain geometric meaning.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SettersAndUnionRecomputeBounds()
    {
        var rect = new Rect(1, Two, Three, Four) { Location = new(Three, Four), Size = new(Five, Six) };
        await Assert.That(rect.BottomRight).IsEqualTo(new(Eight, Ten));
        await Assert.That(Rect.Union(rect, new Rect(-1, NegativeTwo, 1, 1))).IsEqualTo(new(-1, NegativeTwo, Nine, Twelve));
        rect.Size = Size.Empty;
        await Assert.That(rect.IsEmpty).IsTrue();
    }

    /// <summary>Negative dimensions and malformed separators are rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidDimensionsAndTextAreRejected()
    {
        await Assert.That(static () => new Rect(0, 0, -1, 1)).Throws<ArgumentException>();
        await Assert.That(static () => Rect.Parse("1,,2,3,4")).Throws<InvalidOperationException>();
        await Assert.That(static () => Rect.Parse("1,2,3,4,")).Throws<InvalidOperationException>();
        await Assert.That(static () => Rect.Parse("1,2,3")).Throws<InvalidOperationException>();
        await Assert.That(static () => Rect.Parse(null!)).Throws<InvalidOperationException>();
        await Assert.That(static () => Rect.Empty.Offset(1, 1)).Throws<InvalidOperationException>();
        await Assert.That(static () => Rect.Empty.Inflate(1, 1)).Throws<InvalidOperationException>();
    }

    /// <summary>Converters read invariant input and format localized output.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConversionAttributesProvideOperationalTextContracts()
    {
        var converter = System.ComponentModel.TypeDescriptor.GetConverter(typeof(Rect));
        var value = new Rect(Fractional, Two, Three, Four);
        var culture = CultureInfo.GetCultureInfo("fr-FR");
        await Assert.That(converter.ConvertFromString(null, culture, InvariantRectText)).IsEqualTo(value);
        await Assert.That(converter.ConvertToString(null, culture, value)).IsEqualTo("1,5;2;3;4");
        var serializer = new System.Windows.Converters.RectValueSerializer();
        await Assert.That(serializer.ConvertToString(value, null)).IsEqualTo(InvariantRectText);
        await Assert.That(serializer.ConvertFromString(InvariantRectText, null)).IsEqualTo(value);
    }
}

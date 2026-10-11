// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Resources;

namespace RPF.Presentation.Tests;

/// <summary>Exercises the complete device-font metric parser and value contract.</summary>
[NotInParallel]
public sealed class CharacterMetricsTests
{
    /// <summary>The required width and height field count.</summary>
    private const int RequiredFieldCount = 2;

    /// <summary>The left-side-bearing field index.</summary>
    private const int LeftSideBearingIndex = 3;

    /// <summary>The right-side-bearing field index.</summary>
    private const int RightSideBearingIndex = 4;

    /// <summary>The top-side-bearing field index.</summary>
    private const int TopSideBearingIndex = 5;

    /// <summary>The bottom-side-bearing field index.</summary>
    private const int BottomSideBearingIndex = 6;

    /// <summary>The complete canonical metric field count.</summary>
    private const int MetricFieldCount = 7;

    /// <summary>The eight declared metric properties, including their serialized representation.</summary>
    private const int PublicPropertyCount = 8;

    /// <summary>The two canonical public constructors.</summary>
    private const int PublicConstructorCount = 2;

    /// <summary>The canonical hash accumulation factor.</summary>
    private const int HashMultiplier = 101;

    /// <summary>The canonical conversion factor for hash inputs.</summary>
    private const int IdealUnitsPerRealUnit = 300;

    /// <summary>The digit count needed to exercise overflow to infinity.</summary>
    private const int OverflowDigitCount = 400;

    /// <summary>A width sample that requires an invariant decimal point.</summary>
    private const double SampleWidth = 1.25;

    /// <summary>A height sample that requires an invariant decimal point.</summary>
    private const double SampleHeight = 2.5;

    /// <summary>A signed quarter-em baseline sample.</summary>
    private const double NegativeQuarter = -0.25;

    /// <summary>A half-em side-bearing sample.</summary>
    private const double Half = 0.5;

    /// <summary>A signed three-quarter-em side-bearing sample.</summary>
    private const double NegativeThreeQuarters = -0.75;

    /// <summary>A signed two-em bottom-bearing sample.</summary>
    private const double NegativeTwo = -2;

    /// <summary>An eighth-em sample for invariant numeric formatting.</summary>
    private const double Eighth = 0.125;

    /// <summary>The metric representation used to check failed assignment atomicity.</summary>
    private const string FullMetrics = "1,2,3,4,5,6,7";

    /// <summary>Construction and optional fields preserve all seven canonical values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructionAndOptionalFieldsRoundTrip()
    {
        var empty = new CharacterMetrics();
        await Assert.That(empty.Metrics).IsEqualTo("0,0");
        await AssertValues(empty, [0, 0, 0, 0, 0, 0, 0]);
        var all = new CharacterMetrics(" 1.25 , +2.5 , -.25 , .5 , -.75 , 1 , -2 ");
        await AssertValues(all, [SampleWidth, SampleHeight, NegativeQuarter, Half, NegativeThreeQuarters, 1, NegativeTwo]);
        await Assert.That(all.Metrics).IsEqualTo("1.25,2.5,-0.25,0.5,-0.75,1,-2");
        foreach (var input in new[] { "1,2", "1,2,", "1,2,,,,,", " 1 , 2 , , , , , " })
        {
            all.Metrics = input;
            await Assert.That(all.Metrics).IsEqualTo("1,2");
            double[] expectedRequired = [1, 2, 0, 0, 0, 0, 0];
            await AssertValues(all, expectedRequired);
        }

        for (var index = RequiredFieldCount; index < MetricFieldCount; ++index)
        {
            var fields = new[] { "1", "2", string.Empty, string.Empty, string.Empty, string.Empty, string.Empty };
            fields[index] = "0.5";
            all.Metrics = string.Join(",", fields);
            await Assert.That(all.Metrics).IsEqualTo($"1,2{new string(',', index - 1)}0.5");
            await Assert.That(new CharacterMetrics(all.Metrics).Equals(all)).IsTrue();
        }
    }

    /// <summary>The parser accepts only its precise comma, sign and decimal grammar.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GrammarFailuresAndNullEntryPointsPreserveState()
    {
        var metrics = new CharacterMetrics(FullMetrics);
        foreach (var input in new[]
        {
            string.Empty, " ", "1", "1,", ",2", "1,2,3,4,5,6,7,", "1,2,3,4,5,6,7,8", "1e0,2", "1,2e0", "1;2", "1,2,wat",
            "\t1,2", "1,2\t", "1,2,\n", "1,2,1 2", "1,2,1+", "1,2,+", "1,2,.",
        })
        {
            var error = Capture(() => metrics.Metrics = input);
            await Assert.That(error is ArgumentException { ParamName: null }).IsTrue();
            await Assert.That(metrics.Metrics).IsEqualTo(FullMetrics);
        }

        await Assert.That(Capture(static () => _ = new CharacterMetrics(null!)) is ArgumentNullException { ParamName: "metrics" }).IsTrue();
        await Assert.That(Capture(() => metrics.Metrics = null!) is NullReferenceException).IsTrue();
        await Assert.That(metrics.Metrics).IsEqualTo(FullMetrics);
    }

    /// <summary>Every field is checked before mutation, including NaN and advance constraints.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidationIsAtomicAcrossAllFields()
    {
        var metrics = new CharacterMetrics(FullMetrics);
        for (var index = 0; index < MetricFieldCount; ++index)
        {
            var fields = new[] { "1", "2", "3", "4", "5", "6", "7" };
            fields[index] = "NaN";
            await Assert.That(Capture(() => metrics.Metrics = string.Join(",", fields)) is ArgumentException { ParamName: null }).IsTrue();
            await Assert.That(metrics.Metrics).IsEqualTo(FullMetrics);
        }

        foreach (var input in new[] { "-1,2", "1,-2", "-Infinity,2", "1,-Infinity", "1,2,0,-2", "1,2,0,0,-2", "1,2,0,0,0,-3", "1,2,0,0,0,0,-3" })
        {
            await Assert.That(Capture(() => metrics.Metrics = input) is ArgumentException { ParamName: null }).IsTrue();
            await Assert.That(metrics.Metrics).IsEqualTo(FullMetrics);
        }

        metrics.Metrics = "1,2,-3,-1,0,-2,0";
        double[] expectedBoundary = [1, 2, -3, -1, 0, -2, 0];
        await AssertValues(metrics, expectedBoundary);
    }

    /// <summary>Finite excess and infinities clamp to one hundred em before advance checks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClampingAndSignedZeroFollowCanonicalRules()
    {
        foreach (var value in new[] { "100", "101", "Infinity", new string('9', OverflowDigitCount) })
        {
            var fields = new[] { value, value, value, value, value, value, value };
            var positive = new CharacterMetrics(string.Join(",", fields));
            double[] expectedPositive = [100, 100, 100, 100, 100, 100, 100];
            await AssertValues(positive, expectedPositive);
        }

        foreach (var value in new[] { "-100", "-101", "-Infinity", $"-{new string('9', OverflowDigitCount)}" })
        {
            var negative = new CharacterMetrics($"100,100,{value},{value},100,{value},100");
            double[] expectedNegative = [100, 100, -100, -100, 100, -100, 100];
            await AssertValues(negative, expectedNegative);
            negative.Metrics = $"100,100,0,100,{value},100,{value}";
            double[] expectedOpposite = [100, 100, 0, 100, -100, 100, -100];
            await AssertValues(negative, expectedOpposite);
        }

        var zero = new CharacterMetrics("-0,-0,-0,-0,-0,-0,-0");
        await Assert.That(BitConverter.DoubleToInt64Bits(zero.BlackBoxWidth)).IsEqualTo(long.MinValue);
        await Assert.That(BitConverter.DoubleToInt64Bits(zero.Baseline)).IsEqualTo(long.MinValue);
        await Assert.That(zero.Metrics).IsEqualTo("-0,-0");
        await Assert.That(zero.Equals(new CharacterMetrics())).IsTrue();
        await Assert.That(zero.GetHashCode()).IsEqualTo(0);
    }

    /// <summary>Equality deliberately omits baseline while canonical hashing includes it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EqualityAndHashPreserveCanonicalBaselineAsymmetry()
    {
        var item = new CharacterMetrics(FullMetrics);
        await Assert.That(EqualsNullable(item, null)).IsFalse();
        await Assert.That(item.Equals(FullMetrics)).IsFalse();
        await Assert.That(item.Equals(item)).IsTrue();
        await Assert.That(item.Equals(new DerivedMetrics { Metrics = item.Metrics })).IsTrue();
        foreach (var index in new[] { 0, 1, LeftSideBearingIndex, RightSideBearingIndex, TopSideBearingIndex, BottomSideBearingIndex })
        {
            var fields = new[] { "1", "2", "3", "4", "5", "6", "7" };
            fields[index] = "9";
            await Assert.That(item.Equals(new CharacterMetrics(string.Join(",", fields)))).IsFalse();
        }

        var baselineOnly = new CharacterMetrics("0,0,1");
        await Assert.That(baselineOnly.Equals(new CharacterMetrics())).IsTrue();
        await Assert.That(baselineOnly.GetHashCode()).IsEqualTo(unchecked(IdealUnitsPerRealUnit * HashMultiplier * HashMultiplier * HashMultiplier * HashMultiplier));
        await Assert.That(new CharacterMetrics().GetHashCode()).IsEqualTo(0);
        foreach (var input in new[] { FullMetrics, "100,100,100,100,100,100,100", "1,2,-0.12345,-.25,.75,-.5,1.5", ".001,.002,.003,.004,.005,.006,.007" })
        {
            var value = new CharacterMetrics(input);
            var expected = 0;
            foreach (var part in new[] { value.BlackBoxWidth, value.BlackBoxHeight, value.Baseline, value.LeftSideBearing, value.RightSideBearing, value.TopSideBearing, value.BottomSideBearing })
            {
                expected = unchecked((expected * HashMultiplier) + (int)(part * IdealUnitsPerRealUnit));
            }

            await Assert.That(value.GetHashCode()).IsEqualTo(expected);
        }
    }

    /// <summary>Numeric parsing and output remain invariant under caller culture changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NumericCultureIsInvariant()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            foreach (var culture in new[] { "en-US", "fr-FR", "tr-TR", "ar-SA" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                var item = new CharacterMetrics("1.25,2.5,,0.125");
                await Assert.That(item.Metrics).IsEqualTo("1.25,2.5,,0.125");
                await AssertValues(item, [SampleWidth, SampleHeight, 0, Eighth, 0, 0, 0]);
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    /// <summary>All seven diagnostics are emitted from neutral and every retained satellite resource.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CanonicalDiagnosticsUseEveryRetainedCulture()
    {
        var previous = CultureInfo.CurrentUICulture;
        var resources = new ResourceManager("System.Windows.Media.CharacterMetricsResources", typeof(CharacterMetrics).Assembly);
        var cases = new (string Input, string Key, object[] Arguments)[]
        {
            ("bad,2", "CannotConvertStringToType", ["bad", "double"]),
            ("1", "CharacterMetrics_MissingRequiredField", []),
            ("1,2,0,-2", "CharacterMetrics_NegativeHorizontalAdvance", []),
            ("1,2,0,0,0,-3", "CharacterMetrics_NegativeVerticalAdvance", []),
            ("1,2,3,4,5,6,7,8", "CharacterMetrics_TooManyFields", []),
            ("-1,2", "PropertyCannotBeNegative", ["BlackBoxWidth"]),
            ("1,2,NaN", "PropertyValueCannotBeNaN", ["Baseline"]),
        };
        try
        {
            foreach (var name in new[] { string.Empty, "cs", "de", "es", "fr", "it", "ja", "ko", "pl", "pt-BR", "ru", "tr", "zh-Hans", "zh-Hant" })
            {
                var culture = CultureInfo.GetCultureInfo(name);
                CultureInfo.CurrentUICulture = culture;
                var resourceSet = resources.GetResourceSet(culture, true, false);
                await Assert.That(resourceSet is not null).IsTrue();
                foreach (var item in cases)
                {
                    var format = resourceSet!.GetString(item.Key);
                    await Assert.That(format is not null).IsTrue();
                    var error = Capture(() => _ = new CharacterMetrics(item.Input));
                    await Assert.That(error is ArgumentException { ParamName: null }).IsTrue();
                    await Assert.That(error!.Message).IsEqualTo(string.Format(CultureInfo.CurrentCulture, format!, item.Arguments));
                }
            }

            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            await Assert.That(Capture(static () => _ = new CharacterMetrics("1"))!.Message).IsEqualTo("The Metrics property of CharacterMetrics is missing a required field.");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-FR");
            await Assert.That(Capture(static () => _ = new CharacterMetrics("1"))!.Message).IsEqualTo("Absence d'un champ obligatoire dans la propriété Metrics de CharacterMetrics.");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    /// <summary>The declaration remains derivable with precisely the canonical two constructors and eight properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicShapeKeepsTheGenuineSurface()
    {
        var type = typeof(CharacterMetrics);
        await Assert.That(type.IsPublic && !type.IsSealed && !type.IsAbstract).IsTrue();
        await Assert.That(type.GetConstructors().Length).IsEqualTo(PublicConstructorCount);
        await Assert.That(type.GetConstructor([typeof(string)])!.GetParameters()[0].Name).IsEqualTo("metrics");
        var properties = type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
        await Assert.That(properties.Length).IsEqualTo(PublicPropertyCount);
        foreach (var property in properties)
        {
            await Assert.That(property.GetMethod is { IsPublic: true, IsVirtual: false }).IsTrue();
            await Assert.That(property.CanWrite).IsEqualTo(property.Name == "Metrics");
        }

        await Assert.That(type.GetInterfaces().Length).IsEqualTo(0);
        await Assert.That(type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Length).IsEqualTo(0);
    }

    /// <summary>Checks each of the seven public metric values.</summary>
    /// <param name="item">The metrics under test.</param>
    /// <param name="expected">The expected values in canonical field order.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertValues(CharacterMetrics item, double[] expected)
    {
        var actual = new[] { item.BlackBoxWidth, item.BlackBoxHeight, item.Baseline, item.LeftSideBearing, item.RightSideBearing, item.TopSideBearing, item.BottomSideBearing };
        for (var index = 0; index < actual.Length; ++index)
        {
            await Assert.That(actual[index]).IsEqualTo(expected[index]);
        }
    }

    /// <summary>Captures an exception for precise type, parameter and message assertions.</summary>
    /// <param name="action">The operation to inspect.</param>
    /// <returns>The thrown exception, or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    /// <summary>Calls equality through a nullable argument to exercise its null input.</summary>
    /// <param name="item">The metrics under test.</param>
    /// <param name="other">The object to compare, including null.</param>
    /// <returns>Whether the object compares equal.</returns>
    private static bool EqualsNullable(CharacterMetrics item, object? other) => item.Equals(other);

    /// <summary>Exercises the public derivation contract.</summary>
    private sealed class DerivedMetrics : CharacterMetrics;
}

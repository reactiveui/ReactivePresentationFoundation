// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Exercises genuine managed stylus property metrics without a device pipeline.</summary>
[NotInParallel]
public sealed partial class StylusPointPropertyInfoTests
{
    /// <summary>Checks all enum values and full signed ranges without normalizing caller data.</summary>
    /// <returns>A task representing the asynchronous assertion checks.</returns>
    [Test]
    public async Task ExplicitMetricsPreserveCallerValues()
    {
        foreach (var unit in Enum.GetValues<StylusPointPropertyUnit>())
        {
            foreach (var button in new[] { false, true })
            {
                var property = new StylusPointProperty(Guid.Empty, button);
                var info = new StylusPointPropertyInfo(property, int.MinValue, int.MaxValue, unit, float.MaxValue);
                await Assert.That((info.Id, info.IsButton)).IsEqualTo((property.Id, button));
                CheckMetrics(info, int.MinValue, int.MaxValue, unit, float.MaxValue);
                Check(!ReferenceEquals(property, info), "New metadata object");
            }
        }

        foreach (var bound in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
        {
            CheckMetrics(
                new(StylusPointProperties.TipButton, bound, bound, StylusPointPropertyUnit.Grams, 0),
                bound,
                bound,
                StylusPointPropertyUnit.Grams,
                0);
        }
    }

    /// <summary>Comparison-based resolution validation retains NaN, infinity, signed zero and subnormal values.</summary>
    /// <returns>A task representing the asynchronous assertion checks.</returns>
    [Test]
    public async Task ResolutionRetainsAllAcceptedBitPatterns()
    {
        foreach (var bits in new[] { 0, int.MinValue, 1, 0x007F_FFFF, 0x3F80_0000, 0x7F7F_FFFF, 0x7F80_0000, 0x7FC0_0001, unchecked((int)0xFFC0_0042) })
        {
            var resolution = BitConverter.Int32BitsToSingle(bits);
            var info = new StylusPointPropertyInfo(StylusPointProperties.X, -1, 1, StylusPointPropertyUnit.None, resolution);
            await Assert.That(BitConverter.SingleToInt32Bits(info.Resolution)).IsEqualTo(bits);
        }
    }

    /// <summary>Rejects invalid enums, reversed bounds and negative resolutions with exact parameters and neutral text.</summary>
    /// <returns>A task representing the asynchronous assertion checks.</returns>
    [Test]
    public async Task ValidationRejectsOnlyThePinnedInvalidCases()
    {
        const int firstInvalidUnitAboveRange = 8;
        const string maximumParameter = "maximum";

        foreach (var value in new[] { int.MinValue, -1, firstInvalidUnitAboveRange, int.MaxValue })
        {
            var unit = (StylusPointPropertyUnit)value;
            var exception = Capture<InvalidEnumArgumentException>(() =>
                _ = new StylusPointPropertyInfo(StylusPointProperties.X, 0, 0, unit, 0));
            await Assert.That(exception.ParamName).IsEqualTo(nameof(unit));
            Check(exception.Message == new InvalidEnumArgumentException(nameof(unit), value, typeof(StylusPointPropertyUnit)).Message, "BCL enum diagnostic");
        }

        foreach (var bounds in new[] { (int.MaxValue, int.MinValue), (1, 0), (0, -1), (int.MinValue + 1, int.MinValue) })
        {
            var exception = Capture<ArgumentException>(() =>
                _ = new StylusPointPropertyInfo(StylusPointProperties.X, bounds.Item1, bounds.Item2, StylusPointPropertyUnit.None, 0));
            Check(exception.ParamName == maximumParameter, "Invalid bounds parameter");
            Check(exception.Message == new ArgumentException("'{0}' must be greater than or equal to '{1}'.", maximumParameter).Message, "Unformatted neutral maximum diagnostic");
        }

        foreach (var resolution in new[] { -float.Epsilon, -1, float.MinValue, float.NegativeInfinity })
        {
            var exception = Capture<ArgumentException>(() =>
                _ = new StylusPointPropertyInfo(StylusPointProperties.X, 0, 0, StylusPointPropertyUnit.None, resolution));
            Check(exception.ParamName == nameof(resolution), "Negative resolution parameter");
            Check(exception.Message == new ArgumentException("Resolution must be at least 0.0f.", nameof(resolution)).Message, "Neutral resolution diagnostic");
        }
    }

    /// <summary>Preserves base-null, unit, maximum and resolution validation precedence.</summary>
    /// <returns>A task representing the asynchronous assertion checks.</returns>
    [Test]
    public async Task ValidationOrderMatchesTheSource()
    {
        const string maximumParameter = "maximum";
        var nullOnly = Capture<ArgumentNullException>(static () => _ = new StylusPointPropertyInfo(null!));
        await Assert.That(nullOnly.ParamName).IsEqualTo("stylusPointProperty");

        var nullBeforeMetrics = Capture<ArgumentNullException>(static () =>
            _ = new StylusPointPropertyInfo(null!, 1, 0, (StylusPointPropertyUnit)(-1), -1));
        Check(nullBeforeMetrics.ParamName == "stylusPointProperty", "Base before metrics");

        var unitBeforeRange = Capture<InvalidEnumArgumentException>(static () =>
            _ = new StylusPointPropertyInfo(StylusPointProperties.X, 1, 0, (StylusPointPropertyUnit)(-1), -1));
        Check(unitBeforeRange.ParamName == "unit", "Unit before range");

        var rangeBeforeResolution = Capture<ArgumentException>(static () =>
            _ = new StylusPointPropertyInfo(StylusPointProperties.X, 1, 0, StylusPointPropertyUnit.None, -1));
        Check(rangeBeforeResolution.ParamName == maximumParameter, "Range before resolution");
    }

    /// <summary>The genuine internal setter stores values without repeating constructor validation.</summary>
    /// <returns>A task representing the asynchronous assertion checks.</returns>
    [Test]
    public async Task InternalResolutionUpdateDoesNotValidateOrNormalize()
    {
        const int defaultPressureMaximum = 1023;
        var info = new StylusPointPropertyInfo(StylusPointProperties.NormalPressure);
        var setter = typeof(StylusPointPropertyInfo).GetProperty(nameof(StylusPointPropertyInfo.Resolution))!.GetSetMethod(nonPublic: true)!;
        foreach (var value in new[] { -1, float.NegativeInfinity, float.NaN, -0.0F, float.PositiveInfinity })
        {
            _ = setter.Invoke(info, [value]);
            await Assert.That(BitConverter.SingleToInt32Bits(info.Resolution)).IsEqualTo(BitConverter.SingleToInt32Bits(value));
            Check(info.Minimum == 0 && info.Maximum == defaultPressureMaximum && info.Unit == StylusPointPropertyUnit.None, "Other metrics unchanged");
        }
    }

    /// <summary>Checks the independently specified expected metrics.</summary>
    /// <param name="info">The metadata to inspect.</param>
    /// <param name="minimum">The expected minimum.</param>
    /// <param name="maximum">The expected maximum.</param>
    /// <param name="unit">The expected unit.</param>
    /// <param name="resolution">The expected resolution.</param>
    private static void CheckMetrics(StylusPointPropertyInfo info, int minimum, int maximum, StylusPointPropertyUnit unit, float resolution)
    {
        Check(info.Minimum == minimum && info.Maximum == maximum, "Metric range");
        Check(info.Unit == unit && BitConverter.SingleToInt32Bits(info.Resolution) == BitConverter.SingleToInt32Bits(resolution), "Metric unit and resolution");
    }

    /// <summary>Captures the exact expected runtime exception type.</summary>
    /// <typeparam name="T">The expected exception type.</typeparam>
    /// <param name="action">The operation expected to fail.</param>
    /// <returns>The captured exception.</returns>
    private static T Capture<T>(Action action)
        where T : Exception
    {
        try
        {
            action();
        }
        catch (T exception)
        {
            Check(exception.GetType() == typeof(T), "Exact exception type");
            return exception;
        }

        throw new InvalidOperationException($"Expected {typeof(T).Name}");
    }

    /// <summary>Requires a behavior independently specified from the pinned source.</summary>
    /// <param name="condition">The condition to require.</param>
    /// <param name="message">The diagnostic context.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media.Imaging;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the passive WPF bitmap size option factory contract.</summary>
public sealed class BitmapSizeOptionsTests
{
    /// <summary>The first invalid rotation ordinal and public property count.</summary>
    private const int PropertyCount = 4;

    /// <summary>A quarter turn expressed in degrees, rather than the accepted ordinal.</summary>
    private const int QuarterTurnDegrees = 90;

    /// <summary>A half turn expressed in degrees.</summary>
    private const int HalfTurnDegrees = 180;

    /// <summary>A three-quarter turn expressed in degrees.</summary>
    private const int ThreeQuarterTurnDegrees = 270;

    /// <summary>The dimension parameter name.</summary>
    private const string WidthParameter = "pixelWidth";

    /// <summary>Checks defaults, dimension limits, and allocation independence.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FactoriesPreserveRequestedValuesAndReturnFreshOptions()
    {
        await AssertOptions(BitmapSizeOptions.FromEmptyOptions(), 0, 0, true, Rotation.Rotate0);
        await AssertOptions(BitmapSizeOptions.FromWidth(1), 1, 0, true, Rotation.Rotate0);
        await AssertOptions(BitmapSizeOptions.FromHeight(1), 0, 1, true, Rotation.Rotate0);
        await AssertOptions(BitmapSizeOptions.FromWidth(int.MaxValue), int.MaxValue, 0, true, Rotation.Rotate0);
        await AssertOptions(BitmapSizeOptions.FromHeight(int.MaxValue), 0, int.MaxValue, true, Rotation.Rotate0);
        await AssertOptions(BitmapSizeOptions.FromWidthAndHeight(1, int.MaxValue), 1, int.MaxValue, false, Rotation.Rotate0);
        await AssertOptions(BitmapSizeOptions.FromWidthAndHeight(int.MaxValue, 1), int.MaxValue, 1, false, Rotation.Rotate0);
        await AssertOptions(BitmapSizeOptions.FromWidthAndHeight(int.MaxValue, int.MaxValue), int.MaxValue, int.MaxValue, false, Rotation.Rotate0);
        await Assert.That(BitmapSizeOptions.FromEmptyOptions()).IsNotSameReferenceAs(BitmapSizeOptions.FromEmptyOptions());
        await Assert.That(BitmapSizeOptions.FromWidth(1)).IsNotSameReferenceAs(BitmapSizeOptions.FromWidth(1));
        await Assert.That(BitmapSizeOptions.FromHeight(1)).IsNotSameReferenceAs(BitmapSizeOptions.FromHeight(1));
        await Assert.That(BitmapSizeOptions.FromWidthAndHeight(1, 1)).IsNotSameReferenceAs(BitmapSizeOptions.FromWidthAndHeight(1, 1));
        await Assert.That(BitmapSizeOptions.FromRotation(Rotation.Rotate0)).IsNotSameReferenceAs(BitmapSizeOptions.FromRotation(Rotation.Rotate0));
    }

    /// <summary>Checks invalid dimension diagnostics and width-first validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DimensionsRejectNonpositiveValuesWithCanonicalParameters()
    {
        foreach (var invalid in new[] { int.MinValue, -1, 0 })
        {
            await AssertRange(() => BitmapSizeOptions.FromWidth(invalid), WidthParameter, invalid);
            await AssertRange(() => BitmapSizeOptions.FromHeight(invalid), "pixelHeight", invalid);
            await AssertRange(() => BitmapSizeOptions.FromWidthAndHeight(invalid, 1), WidthParameter, invalid);
            await AssertRange(() => BitmapSizeOptions.FromWidthAndHeight(1, invalid), "pixelHeight", invalid);
            await AssertRange(() => BitmapSizeOptions.FromWidthAndHeight(invalid, invalid), WidthParameter, invalid);
        }
    }

    /// <summary>Checks ordinal rotation values and WPF's plain argument exception quirk.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RotationAcceptsEnumOrdinalsAndRejectsDegreeNumbers()
    {
        foreach (var rotation in Enum.GetValues<Rotation>())
        {
            await AssertOptions(BitmapSizeOptions.FromRotation(rotation), 0, 0, true, rotation);
        }

        foreach (var invalid in new[] { int.MinValue, -1, PropertyCount, QuarterTurnDegrees, HalfTurnDegrees, ThreeQuarterTurnDegrees, int.MaxValue })
        {
            var error = Capture(() => BitmapSizeOptions.FromRotation((Rotation)invalid));
            await Assert.That(error.GetType()).IsEqualTo(typeof(ArgumentException));
            await Assert.That(error.ParamName).IsEqualTo("rotation");
        }

        var ordinal = 0;
        foreach (var rotation in Enum.GetValues<Rotation>())
        {
            await Assert.That((int)rotation).IsEqualTo(ordinal);
            ordinal++;
        }

        await Assert.That(ordinal).IsEqualTo(PropertyCount);
    }

    /// <summary>Checks constructor visibility, inheritance shape, and getter-only properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OptionsExposeOnlyFactoriesAndReadonlyProperties()
    {
        const BindingFlags Constructors = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var type = typeof(BitmapSizeOptions);
        var constructors = type.GetConstructors(Constructors);
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.BaseType).IsEqualTo(typeof(object));
        await Assert.That(constructors.Length).IsEqualTo(1);
        await Assert.That(constructors[0].IsPublic || constructors[0].IsFamily || constructors[0].IsFamilyOrAssembly).IsFalse();
        await Assert.That(constructors[0].GetParameters().Length).IsEqualTo(0);
        foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            await Assert.That(property.GetMethod!.IsPublic).IsTrue();
            await Assert.That(property.GetSetMethod(true)).IsNull();
            await Assert.That(property.GetMethod.IsVirtual).IsFalse();
        }

        await Assert.That(type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length).IsEqualTo(PropertyCount);
    }

    /// <summary>Asserts all publicly observable option values.</summary>
    /// <param name="options">The options to inspect.</param>
    /// <param name="width">The expected width.</param>
    /// <param name="height">The expected height.</param>
    /// <param name="preserve">The expected aspect ratio policy.</param>
    /// <param name="rotation">The expected rotation.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertOptions(BitmapSizeOptions options, int width, int height, bool preserve, Rotation rotation)
    {
        await Assert.That(options.PixelWidth).IsEqualTo(width);
        await Assert.That(options.PixelHeight).IsEqualTo(height);
        await Assert.That(options.PreservesAspectRatio).IsEqualTo(preserve);
        await Assert.That(options.Rotation).IsEqualTo(rotation);
    }

    /// <summary>Checks the precise range exception parameter and rejected value.</summary>
    /// <param name="action">The invalid factory call.</param>
    /// <param name="parameter">The expected parameter name.</param>
    /// <param name="actual">The rejected value.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertRange(Action action, string parameter, int actual)
    {
        var error = Capture(action);
        await Assert.That(error.GetType()).IsEqualTo(typeof(ArgumentOutOfRangeException));
        var range = (ArgumentOutOfRangeException)error;
        await Assert.That(range.ParamName).IsEqualTo(parameter);
        await Assert.That(range.ActualValue).IsEqualTo((object)actual);
    }

    /// <summary>Captures an expected factory exception.</summary>
    /// <param name="action">The invalid factory call.</param>
    /// <returns>The thrown exception.</returns>
    private static ArgumentException Capture(Action action)
    {
        try
        {
            action();
        }
        catch (ArgumentException error)
        {
            return error;
        }

        throw new InvalidOperationException("The factory accepted an invalid argument.");
    }
}

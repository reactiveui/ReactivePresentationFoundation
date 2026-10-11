// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel.Design.Serialization;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies which type converters offer an instance descriptor. The list follows WPF 11.0.0: the converters that generate one are listed in
/// <see cref="ConvertersWithADescriptor"/>, and the converters of points, sizes, rectangles, geometries, transforms and input gestures do not.
/// </summary>
public sealed class InstanceDescriptorConverterParityTests
{
    /// <summary>The alpha channel of the color in the round trip test.</summary>
    private const byte Alpha = 1;

    /// <summary>The red channel of the color in the round trip test.</summary>
    private const byte Red = 2;

    /// <summary>The green channel of the color in the round trip test.</summary>
    private const byte Green = 3;

    /// <summary>The blue channel of the color in the round trip test.</summary>
    private const byte Blue = 4;

    /// <summary>The star weight of the grid length in the round trip test.</summary>
    private const double StarWeight = 2D;

    /// <summary>Gets the converters that WPF lets convert to an instance descriptor.</summary>
    /// <returns>The converters.</returns>
    public static IEnumerable<Func<TypeConverter>> ConvertersWithADescriptor()
    {
        yield return static () => new GridLengthConverter();
        yield return static () => new LengthConverter();
        yield return static () => new FontSizeConverter();
        yield return static () => new FigureLengthConverter();
        yield return static () => new ThicknessConverter();
        yield return static () => new CornerRadiusConverter();
        yield return static () => new DurationConverter();
        yield return static () => new FontStyleConverter();
        yield return static () => new FontWeightConverter();
        yield return static () => new FontStretchConverter();
        yield return static () => new ColorConverter();
        yield return static () => new XmlLanguageConverter();
        yield return static () => new CultureInfoIetfLanguageTagConverter();
        yield return static () => new VirtualizationCacheLengthConverter();
        yield return static () => new DataGridLengthConverter();
        yield return static () => new DynamicResourceExtensionConverter();
        yield return static () => new TemplateBindingExtensionConverter();
        yield return static () => new PixelFormatConverter();
        yield return static () => new TextDecorationCollectionConverter();
        yield return static () => new StrokeCollectionConverter();
        yield return static () => new RepeatBehaviorConverter();
    }

    /// <summary>Gets the converters that WPF does not let convert to an instance descriptor.</summary>
    /// <returns>The converters.</returns>
    public static IEnumerable<Func<TypeConverter>> ConvertersWithoutADescriptor()
    {
        yield return static () => new PointConverter();
        yield return static () => new SizeConverter();
        yield return static () => new RectConverter();
        yield return static () => new VectorConverter();
        yield return static () => new Int32RectConverter();
        yield return static () => new MatrixConverter();
        yield return static () => new PointCollectionConverter();
        yield return static () => new GeometryConverter();
        yield return static () => new TransformConverter();
        yield return static () => new KeyGestureConverter();
        yield return static () => new MouseGestureConverter();
        yield return static () => new MouseActionConverter();
    }

    /// <summary>The converter offers an instance descriptor, as it does in WPF.</summary>
    /// <param name="converter">The converter.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(ConvertersWithADescriptor))]
    public async Task ConverterOffersAnInstanceDescriptor(TypeConverter converter)
    {
        await Assert.That(converter.CanConvertTo(null, typeof(InstanceDescriptor))).IsTrue();
    }

    /// <summary>The converter does not offer an instance descriptor, as in WPF.</summary>
    /// <param name="converter">The converter.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(ConvertersWithoutADescriptor))]
    public async Task ConverterDoesNotOfferAnInstanceDescriptor(TypeConverter converter)
    {
        await Assert.That(converter.CanConvertTo(null, typeof(InstanceDescriptor))).IsFalse();
    }

    /// <summary>A grid length converts to an instance descriptor that builds an equal grid length.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task GridLengthRoundTripsThroughItsInstanceDescriptor()
    {
        var original = new GridLength(StarWeight, GridUnitType.Star);

        var descriptor = (InstanceDescriptor)new GridLengthConverter().ConvertTo(null, null, original, typeof(InstanceDescriptor))!;

        await Assert.That(descriptor.Invoke()).IsEqualTo(original);
    }

    /// <summary>A color converts to an instance descriptor that builds an equal color.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ColorRoundTripsThroughItsInstanceDescriptor()
    {
        var original = Color.FromArgb(Alpha, Red, Green, Blue);

        var descriptor = (InstanceDescriptor)new ColorConverter().ConvertTo(null, null, original, typeof(InstanceDescriptor))!;

        await Assert.That(descriptor.Invoke()).IsEqualTo(original);
    }

    /// <summary>A culture converts to an instance descriptor that builds the same culture.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task CultureRoundTripsThroughItsInstanceDescriptor()
    {
        var original = System.Globalization.CultureInfo.GetCultureInfo("de-DE");

        var descriptor = (InstanceDescriptor)new CultureInfoIetfLanguageTagConverter().ConvertTo(null, null, original, typeof(InstanceDescriptor))!;

        await Assert.That(descriptor.Invoke()).IsSameReferenceAs(original);
    }
}

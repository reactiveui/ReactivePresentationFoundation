// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks functional geometry string conversion and real converter discovery.</summary>
public sealed class GeometryConverterTests
{
    /// <summary>The first distinct component.</summary>
    private const double First = 1;

    /// <summary>The second distinct component.</summary>
    private const double Second = 2;

    /// <summary>The third distinct component.</summary>
    private const double Third = 3;

    /// <summary>The fourth distinct component.</summary>
    private const double Fourth = 4;

    /// <summary>A uniform value distinct from the four-component case.</summary>
    private const double Uniform = 5;

    /// <summary>The number of device-independent pixels in an inch.</summary>
    private const double Inch = 96;

    /// <summary>The number of device-independent pixels in half an inch.</summary>
    private const double HalfInch = 48;

    /// <summary>The tolerance for documented unit multiplication.</summary>
    private const double UnitTolerance = 1e-12;

    /// <summary>The first fractional value used to distinguish supplied cultures.</summary>
    private const double FirstFraction = 1.25;

    /// <summary>The second fractional value used to distinguish supplied cultures.</summary>
    private const double SecondFraction = 2.5;

    /// <summary>The third fractional value used to distinguish supplied cultures.</summary>
    private const double ThirdFraction = 3.75;

    /// <summary>The documented four-component numeric form.</summary>
    private const string FourComponents = "1,2,3,4";

    /// <summary>Thickness strings support the three documented cardinalities.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThicknessParsesUniformPairAndFourComponents()
    {
        var converter = new ThicknessConverter();
        await Assert.That(converter.CanConvertFrom(typeDescriptorContext: null, sourceType: typeof(string))).IsTrue();
        await Assert.That((Thickness)converter.ConvertFromInvariantString("5")!).IsEqualTo(new(Uniform));
        await Assert.That((Thickness)converter.ConvertFromInvariantString("1,2")!).IsEqualTo(new(First, Second, First, Second));
        await Assert.That((Thickness)converter.ConvertFromInvariantString(FourComponents)!).IsEqualTo(new(First, Second, Third, Fourth));
    }

    /// <summary>Documented unit forms convert each independent component and a symmetric pair.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThicknessParsesAllDocumentedLengthUnits()
    {
        var converter = new ThicknessConverter();
        var value = (Thickness)converter.ConvertFromInvariantString("1in,2.54cm,72pt,96px")!;
        await Assert.That(Math.Abs(value.Left - Inch) <= UnitTolerance).IsTrue();
        await Assert.That(Math.Abs(value.Top - Inch) <= UnitTolerance).IsTrue();
        await Assert.That(Math.Abs(value.Right - Inch) <= UnitTolerance).IsTrue();
        await Assert.That(Math.Abs(value.Bottom - Inch) <= UnitTolerance).IsTrue();
        await Assert.That((Thickness)converter.ConvertFromInvariantString("0.5in,36pt")!).IsEqualTo(new(HalfInch));
    }

    /// <summary>Corner radius strings support uniform values and four independent values, separated by commas, white space or both as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CornerRadiusParsesUniformAndFourComponents()
    {
        var converter = new CornerRadiusConverter();
        await Assert.That(converter.CanConvertFrom(typeDescriptorContext: null, sourceType: typeof(string))).IsTrue();
        await Assert.That((CornerRadius)converter.ConvertFromInvariantString("5")!).IsEqualTo(new(Uniform));
        await Assert.That((CornerRadius)converter.ConvertFromInvariantString(FourComponents)!).IsEqualTo(new(First, Second, Third, Fourth));
        await Assert.That((CornerRadius)converter.ConvertFromInvariantString(" 1 2, 3  4 ")!).IsEqualTo(new(First, Second, Third, Fourth));
    }

    /// <summary>String attributes find the real canonical classes and produce usable values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypeDescriptorResolvesCanonicalFunctionalConverters()
    {
        var thickness = TypeDescriptor.GetConverter(typeof(Thickness));
        var radius = TypeDescriptor.GetConverter(typeof(CornerRadius));
        await Assert.That(thickness.GetType()).IsEqualTo(typeof(ThicknessConverter));
        await Assert.That(radius.GetType()).IsEqualTo(typeof(CornerRadiusConverter));
        await Assert.That(thickness.GetType().Assembly.GetName().Name).IsEqualTo("PresentationFramework");
        await Assert.That(radius.GetType().Assembly.GetName().Name).IsEqualTo("PresentationFramework");
        await Assert.That((Thickness)thickness.ConvertFromInvariantString("1,2")!).IsEqualTo(new(First, Second, First, Second));
        await Assert.That((CornerRadius)radius.ConvertFromInvariantString(FourComponents)!).IsEqualTo(new(First, Second, Third, Fourth));
    }

    /// <summary>The supplied comma-decimal culture controls parsing and finite roundtrips.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SuppliedCultureControlsFiniteStringConversions()
    {
        var culture = CultureInfo.GetCultureInfo("de-DE");
        var thickness = new ThicknessConverter();
        var radius = new CornerRadiusConverter();
        var expectedThickness = new Thickness(FirstFraction, SecondFraction, ThirdFraction, Fourth);
        var expectedRadius = new CornerRadius(FirstFraction, SecondFraction, ThirdFraction, Fourth);
        var parsedThickness = thickness.ConvertFrom(typeDescriptorContext: null, cultureInfo: culture, source: "1,25;2,5;3,75;4");
        var parsedRadius = radius.ConvertFrom(typeDescriptorContext: null, cultureInfo: culture, source: "1,25;2,5;3,75;4");
        await Assert.That((Thickness)parsedThickness!).IsEqualTo(expectedThickness);
        await Assert.That((CornerRadius)parsedRadius!).IsEqualTo(expectedRadius);
        await Assert.That(thickness.CanConvertTo(typeDescriptorContext: null, destinationType: typeof(string))).IsTrue();
        await Assert.That(radius.CanConvertTo(typeDescriptorContext: null, destinationType: typeof(string))).IsTrue();
        var thicknessText = (string)thickness.ConvertTo(typeDescriptorContext: null, cultureInfo: culture, value: parsedThickness, destinationType: typeof(string))!;
        var radiusText = (string)radius.ConvertTo(typeDescriptorContext: null, cultureInfo: culture, value: parsedRadius, destinationType: typeof(string))!;
        await Assert.That(thicknessText.Contains("1,25", StringComparison.Ordinal)).IsTrue();
        await Assert.That(radiusText.Contains("1,25", StringComparison.Ordinal)).IsTrue();
        await Assert.That((Thickness)thickness.ConvertFrom(typeDescriptorContext: null, cultureInfo: culture, source: thicknessText)!).IsEqualTo(expectedThickness);
        await Assert.That((CornerRadius)radius.ConvertFrom(typeDescriptorContext: null, cultureInfo: culture, source: radiusText)!).IsEqualTo(expectedRadius);
    }

    /// <summary>Invalid thickness cardinalities and missing components are rejected.</summary>
    /// <param name="text">The malformed input.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("")]
    [Arguments("1,2,3")]
    [Arguments("1,2,3,4,5")]
    [Arguments("1,,2")]
    [Arguments("1 ,")]
    [Arguments("1,")]
    public async Task ThicknessRejectsMalformedForms(string text) =>
        await Assert.That(() => new ThicknessConverter().ConvertFromInvariantString(text)).ThrowsException();

    /// <summary>Invalid radius cardinalities and unsupported unit strings are rejected.</summary>
    /// <param name="text">The malformed input.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("1,2")]
    [Arguments("1,2,3")]
    [Arguments("1,2,3,4,5")]
    [Arguments("1in")]
    public async Task CornerRadiusRejectsMalformedForms(string text) =>
        await Assert.That(() => new CornerRadiusConverter().ConvertFromInvariantString(text)).ThrowsException();
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks application derivation and the optional text-run property contracts.</summary>
public sealed class TextRunContractTests
{
    /// <summary>The public getter count and test character count.</summary>
    private const int RunLength = 3;

    /// <summary>A fractional device-pixel scale.</summary>
    private const double FractionalScale = 1.5;

    /// <summary>Abstract getters dispatch to the application's retained buffer and properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivedRunPreservesDataIdentity()
    {
        CharacterBufferReference buffer = new("hello", 1);
        TestProperties properties = new();
        TextRun run = new TestRun(buffer, RunLength, properties);
        var declared = typeof(TextRun).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var property = typeof(TextRun).GetProperty(nameof(TextRun.Properties))!;
        await Assert.That(run.CharacterBufferReference).IsEqualTo(buffer);
        await Assert.That(run.Length).IsEqualTo(RunLength);
        await Assert.That(run.Properties).IsSameReferenceAs(properties);
        await Assert.That(declared.Length).IsEqualTo(RunLength);
        await Assert.That(new NullabilityInfoContext().Create(property).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Optional properties retain WPF defaults without introducing layout services.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OptionalPropertiesHaveCanonicalDefaults()
    {
        TextRunProperties properties = new TestProperties();
        var dpiProperty = typeof(TextRunProperties).GetProperty(nameof(TextRunProperties.PixelsPerDip))!;
        var generated = dpiProperty.GetMethod!.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false)
            || dpiProperty.SetMethod!.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false);
        await Assert.That(properties.BaselineAlignment).IsEqualTo(BaselineAlignment.Baseline);
        await Assert.That(properties.TypographyProperties is null).IsTrue();
        await Assert.That(properties.NumberSubstitution is null).IsTrue();
        await Assert.That(properties.PixelsPerDip).IsEqualTo(1);
        await Assert.That(properties.Typeface.FontFamily.Source).IsEqualTo("Example");
        await Assert.That(properties.CultureInfo).IsSameReferenceAs(CultureInfo.InvariantCulture);
        await Assert.That(generated).IsFalse();
    }

    /// <summary>PixelsPerDip stores caller values without normalization or validation.</summary>
    /// <param name="value">The supplied pixel scale.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(FractionalScale)]
    [Arguments(-1)]
    [Arguments(0)]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    public async Task PixelsPerDipRetainsUnrestrictedValues(double value)
    {
        TextRunProperties properties = new TestProperties { PixelsPerDip = value };
        await Assert.That(BitConverter.DoubleToInt64Bits(properties.PixelsPerDip)).IsEqualTo(BitConverter.DoubleToInt64Bits(value));
    }

    /// <summary>Optional virtual getters dispatch through the canonical base type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OptionalOverridesDispatchThroughBase()
    {
        NumberSubstitution substitution = new();
        TextRunProperties properties = new OptionalProperties(substitution);
        await Assert.That(properties.BaselineAlignment).IsEqualTo(BaselineAlignment.Superscript);
        await Assert.That(properties.NumberSubstitution).IsSameReferenceAs(substitution);
    }

    /// <summary>Supplies an ordinary application-defined run.</summary>
    /// <param name="buffer">The retained character reference.</param>
    /// <param name="length">The supplied character count.</param>
    /// <param name="properties">The retained properties.</param>
    private sealed class TestRun(CharacterBufferReference buffer, int length, TextRunProperties properties) : TextRun
    {
        /// <inheritdoc/>
        public override CharacterBufferReference CharacterBufferReference => buffer;

        /// <inheritdoc/>
        public override int Length => length;

        /// <inheritdoc/>
        public override TextRunProperties Properties => properties;
    }

    /// <summary>Supplies application-level abstract formatting properties.</summary>
    private class TestProperties : TextRunProperties
    {
        /// <summary>The test font's em size.</summary>
        private const double EmSize = 12;

        /// <inheritdoc/>
        public override Typeface Typeface { get; } = new("Example");

        /// <inheritdoc/>
        public override double FontRenderingEmSize => EmSize;

        /// <inheritdoc/>
        public override double FontHintingEmSize => EmSize;

        /// <inheritdoc/>
        public override TextDecorationCollection TextDecorations { get; } = new();

        /// <inheritdoc/>
        public override Brush ForegroundBrush => Brushes.Black;

        /// <inheritdoc/>
        public override Brush BackgroundBrush => Brushes.Transparent;

        /// <inheritdoc/>
        public override CultureInfo CultureInfo => CultureInfo.InvariantCulture;

        /// <inheritdoc/>
        public override TextEffectCollection TextEffects { get; } = new();
    }

    /// <summary>Supplies optional virtual values from an application subclass.</summary>
    /// <param name="substitution">The application's retained substitution options.</param>
    private sealed class OptionalProperties(NumberSubstitution substitution) : TestProperties
    {
        /// <inheritdoc/>
        public override BaselineAlignment BaselineAlignment => BaselineAlignment.Superscript;

        /// <inheritdoc/>
        public override NumberSubstitution NumberSubstitution => substitution;
    }
}

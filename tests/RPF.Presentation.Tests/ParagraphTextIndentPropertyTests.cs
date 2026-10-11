// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks native first-line indentation admission independently of paragraph rendering.</summary>
public sealed class ParagraphTextIndentPropertyTests
{
    /// <summary>Defines the inclusive native minimum indentation.</summary>
    private const double MinimumIndent = -1_000_000D;

    /// <summary>Defines the inclusive native maximum indentation.</summary>
    private const double MaximumIndent = 1_000_000D;

    /// <summary>Defines the accepted local indentation retained after rejection.</summary>
    private const double LocalIndent = 7D;

    /// <summary>Defines a distinct surrounding section indentation.</summary>
    private const double ParentIndent = 12D;

    /// <summary>Gets nonfinite values and the exact first doubles beyond each boundary.</summary>
    /// <returns>The invalid native indentation requests.</returns>
    public static IEnumerable<double> InvalidValues() =>
        [double.NaN, double.NegativeInfinity, double.PositiveInfinity, Math.BitDecrement(MinimumIndent), Math.BitIncrement(MaximumIndent)];

    /// <summary>Checks the declared API and exact native metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MatchesNativeMetadata()
    {
        var property = Paragraph.TextIndentProperty;
        var metadata = (FrameworkPropertyMetadata)property.GetMetadata(typeof(Paragraph));
        var member = typeof(Paragraph).GetProperty(nameof(Paragraph.TextIndent), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        var field = typeof(Paragraph).GetField(nameof(Paragraph.TextIndentProperty), BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)!;
        await Assert.That(member.PropertyType).IsEqualTo(typeof(double));
        await Assert.That(member.GetMethod!.IsVirtual).IsFalse();
        await Assert.That(member.SetMethod!.IsVirtual).IsFalse();
        await Assert.That(field.IsInitOnly).IsTrue();
        await Assert.That(property.OwnerType).IsEqualTo(typeof(Paragraph));
        await Assert.That(property.PropertyType).IsEqualTo(typeof(double));
        await Assert.That(property.ReadOnly).IsFalse();
        await Assert.That(metadata.DefaultValue).IsEqualTo((object)0D);
        await Assert.That(metadata.AffectsMeasure).IsTrue();
        await Assert.That(metadata.AffectsRender).IsTrue();
        await Assert.That(metadata.AffectsArrange).IsFalse();
        await Assert.That(metadata.AffectsParentMeasure).IsFalse();
        await Assert.That(metadata.AffectsParentArrange).IsFalse();
        await Assert.That(metadata.Inherits).IsFalse();
        await Assert.That(metadata.BindsTwoWayByDefault).IsFalse();
        await Assert.That(metadata.SubPropertiesDoNotAffectRender).IsFalse();
        var converter = member.GetCustomAttribute<TypeConverterAttribute>();
        await Assert.That(converter).IsNotNull();
        await Assert.That(converter!.ConverterTypeName).IsEqualTo(typeof(LengthConverter).AssemblyQualifiedName);
        await Assert.That(TypeDescriptor.GetProperties(typeof(Paragraph))[nameof(Paragraph.TextIndent)]!.Converter.GetType()).IsEqualTo(typeof(LengthConverter));
    }

    /// <summary>Accepts both inclusive boundaries and ordinary signed indentation.</summary>
    /// <param name="value">The accepted indentation.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(-1_000_000D)]
    [Arguments(-1D)]
    [Arguments(0D)]
    [Arguments(1D)]
    [Arguments(1_000_000D)]
    public async Task AcceptsNativeRange(double value)
    {
        Paragraph paragraph = new() { TextIndent = value };
        await Assert.That(paragraph.TextIndent).IsEqualTo(value);
        await Assert.That(paragraph.ReadLocalValue(Paragraph.TextIndentProperty)).IsEqualTo((object)value);
    }

    /// <summary>Preserves prior indentation when native validation rejects a request.</summary>
    /// <param name="value">The rejected indentation.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MethodDataSource(nameof(InvalidValues))]
    public async Task RejectsOutsideNativeRange(double value)
    {
        Paragraph paragraph = new() { TextIndent = LocalIndent };
        var failure = await Assert.That(() => paragraph.TextIndent = value).Throws<ArgumentException>();
        ArgumentNullException.ThrowIfNull(failure);
        await Assert.That(failure.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That(failure.ParamName).IsNull();
        await Assert.That(paragraph.TextIndent).IsEqualTo(LocalIndent);
        await Assert.That(paragraph.ReadLocalValue(Paragraph.TextIndentProperty)).IsEqualTo((object)LocalIndent);
    }

    /// <summary>Clears to the default instead of inheriting a section's local value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClearingRestoresNoninheritedDefault()
    {
        Paragraph paragraph = new() { TextIndent = LocalIndent };
        Section section = new(paragraph);
        section.SetValue(Paragraph.TextIndentProperty, ParentIndent);
        paragraph.ClearValue(Paragraph.TextIndentProperty);
        await Assert.That(section.GetValue(Paragraph.TextIndentProperty)).IsEqualTo((object)ParentIndent);
        await Assert.That(paragraph.TextIndent).IsEqualTo(0D);
        await Assert.That(paragraph.ReadLocalValue(Paragraph.TextIndentProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }
}

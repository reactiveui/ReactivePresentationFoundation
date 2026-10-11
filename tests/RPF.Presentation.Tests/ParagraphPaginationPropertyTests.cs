// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks paragraph pagination preferences independently of pagination rendering.</summary>
public sealed class ParagraphPaginationPropertyTests
{
    /// <summary>Defines the inclusive native line-count maximum.</summary>
    private const int MaximumLines = 1_000_000;

    /// <summary>Checks native declarations, metadata and defaults.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="type">The property type.</param>
    /// <param name="initial">The native default.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(nameof(Paragraph.KeepTogether), typeof(bool), false)]
    [Arguments(nameof(Paragraph.KeepWithNext), typeof(bool), false)]
    [Arguments(nameof(Paragraph.MinOrphanLines), typeof(int), 0)]
    [Arguments(nameof(Paragraph.MinWidowLines), typeof(int), 0)]
    public async Task MatchesNativeDeclarationAndMetadata(string name, Type type, object initial)
    {
        const BindingFlags Flags = BindingFlags.Public | BindingFlags.DeclaredOnly;
        var member = typeof(Paragraph).GetProperty(name, Flags | BindingFlags.Instance)!;
        var field = typeof(Paragraph).GetField($"{name}Property", Flags | BindingFlags.Static)!;
        var property = (DependencyProperty)field.GetValue(null)!;
        var metadata = (FrameworkPropertyMetadata)property.GetMetadata(typeof(Paragraph));
        await Assert.That(member.PropertyType).IsEqualTo(type);
        await Assert.That(member.GetMethod!.IsVirtual).IsFalse();
        await Assert.That(member.SetMethod!.IsVirtual).IsFalse();
        await Assert.That(member.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(field.IsInitOnly).IsTrue();
        await Assert.That(property.OwnerType).IsEqualTo(typeof(Paragraph));
        await Assert.That(property.PropertyType).IsEqualTo(type);
        await Assert.That(property.ReadOnly).IsFalse();
        await Assert.That(metadata.DefaultValue).IsEqualTo(initial);
        await Assert.That(metadata.AffectsParentMeasure).IsTrue();
        await Assert.That(metadata.Inherits).IsFalse();
        await Assert.That(metadata.AffectsMeasure).IsFalse();
        await Assert.That(metadata.AffectsRender).IsFalse();
        await Assert.That(metadata.AffectsArrange).IsFalse();
        await Assert.That(metadata.AffectsParentArrange).IsFalse();
        await Assert.That(metadata.BindsTwoWayByDefault).IsFalse();
    }

    /// <summary>Shares bool preferences with local dependency-property values.</summary>
    /// <param name="value">The requested preference.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RoundTripsBooleanPreferences(bool value)
    {
        Paragraph paragraph = new() { KeepTogether = value, KeepWithNext = value };
        await Assert.That(paragraph.GetValue(Paragraph.KeepTogetherProperty)).IsEqualTo((object)value);
        await Assert.That(paragraph.GetValue(Paragraph.KeepWithNextProperty)).IsEqualTo((object)value);
        paragraph.ClearValue(Paragraph.KeepTogetherProperty);
        paragraph.ClearValue(Paragraph.KeepWithNextProperty);
        await Assert.That(paragraph.KeepTogether).IsFalse();
        await Assert.That(paragraph.KeepWithNext).IsFalse();
    }

    /// <summary>Accepts both native line-count boundaries and ordinary values.</summary>
    /// <param name="count">The accepted count.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(MaximumLines)]
    public async Task AcceptsNativeLineCounts(int count)
    {
        Paragraph paragraph = new() { MinOrphanLines = count, MinWidowLines = count };
        await Assert.That(paragraph.MinOrphanLines).IsEqualTo(count);
        await Assert.That(paragraph.MinWidowLines).IsEqualTo(count);
        await Assert.That(paragraph.ReadLocalValue(Paragraph.MinOrphanLinesProperty)).IsEqualTo((object)count);
        await Assert.That(paragraph.ReadLocalValue(Paragraph.MinWidowLinesProperty)).IsEqualTo((object)count);
    }

    /// <summary>Rejects invalid counts without replacing the prior value.</summary>
    /// <param name="count">The rejected count.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(int.MinValue)]
    [Arguments(-1)]
    [Arguments(MaximumLines + 1)]
    [Arguments(int.MaxValue)]
    public async Task RejectsInvalidLineCounts(int count)
    {
        Paragraph paragraph = new() { MinOrphanLines = 1, MinWidowLines = 1 };
        var orphan = await Assert.That(() => paragraph.MinOrphanLines = count).Throws<ArgumentException>();
        var widow = await Assert.That(() => paragraph.MinWidowLines = count).Throws<ArgumentException>();
        await Assert.That(orphan!.ParamName).IsNull();
        await Assert.That(widow!.ParamName).IsNull();
        await Assert.That(paragraph.MinOrphanLines).IsEqualTo(1);
        await Assert.That(paragraph.MinWidowLines).IsEqualTo(1);
    }
}

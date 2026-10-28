// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks native block clearing preferences independently of floating-content layout.</summary>
public sealed class BlockClearFloatersPropertyTests
{
    /// <summary>Checks the declared native API and dependency-property metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MatchesNativeMetadata()
    {
        var property = Block.ClearFloatersProperty;
        var metadata = (FrameworkPropertyMetadata)property.GetMetadata(typeof(Block));
        var member = typeof(Block).GetProperty(nameof(Block.ClearFloaters), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        var field = typeof(Block).GetField(nameof(Block.ClearFloatersProperty), BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)!;
        await Assert.That(member.PropertyType).IsEqualTo(typeof(WrapDirection));
        await Assert.That(member.GetMethod!.IsVirtual).IsFalse();
        await Assert.That(member.SetMethod!.IsVirtual).IsFalse();
        await Assert.That(field.IsInitOnly).IsTrue();
        await Assert.That(property.OwnerType).IsEqualTo(typeof(Block));
        await Assert.That(property.PropertyType).IsEqualTo(typeof(WrapDirection));
        await Assert.That(property.ReadOnly).IsFalse();
        await Assert.That(metadata.DefaultValue).IsEqualTo((object)WrapDirection.None);
        await Assert.That(metadata.AffectsParentMeasure).IsTrue();
        await Assert.That(metadata.AffectsMeasure).IsFalse();
        await Assert.That(metadata.AffectsArrange).IsFalse();
        await Assert.That(metadata.AffectsRender).IsFalse();
        await Assert.That(metadata.AffectsParentArrange).IsFalse();
        await Assert.That(metadata.Inherits).IsFalse();
        await Assert.That(metadata.BindsTwoWayByDefault).IsFalse();
        await Assert.That(metadata.SubPropertiesDoNotAffectRender).IsFalse();
    }

    /// <summary>Accepts exactly the four native directions as local dependency-property values.</summary>
    /// <param name="value">The accepted clearing direction.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(WrapDirection.None)]
    [Arguments(WrapDirection.Left)]
    [Arguments(WrapDirection.Right)]
    [Arguments(WrapDirection.Both)]
    public async Task AcceptsNativeDirections(WrapDirection value)
    {
        Paragraph paragraph = new() { ClearFloaters = value };
        await Assert.That(paragraph.ClearFloaters).IsEqualTo(value);
        await Assert.That(paragraph.ReadLocalValue(Block.ClearFloatersProperty)).IsEqualTo((object)value);
    }

    /// <summary>Rejects unnamed enum values while preserving an accepted direction.</summary>
    /// <param name="value">The unnamed enum representation.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(-1)]
    [Arguments(4)]
    [Arguments(int.MaxValue)]
    public async Task RejectsUnnamedDirections(int value)
    {
        Paragraph paragraph = new() { ClearFloaters = WrapDirection.Both };
        var failure = await Assert.That(() => paragraph.ClearFloaters = (WrapDirection)value).Throws<ArgumentException>();
        ArgumentNullException.ThrowIfNull(failure);
        await Assert.That(failure.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That(failure.ParamName).IsNull();
        await Assert.That(paragraph.ClearFloaters).IsEqualTo(WrapDirection.Both);
        await Assert.That(paragraph.ReadLocalValue(Block.ClearFloatersProperty)).IsEqualTo((object)WrapDirection.Both);
    }

    /// <summary>Clears to None without inheriting a containing section's clearing preference.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClearingRestoresNoninheritedDefault()
    {
        Paragraph paragraph = new() { ClearFloaters = WrapDirection.Left };
        Section section = new(paragraph) { ClearFloaters = WrapDirection.Both };
        paragraph.ClearValue(Block.ClearFloatersProperty);
        await Assert.That(section.ClearFloaters).IsEqualTo(WrapDirection.Both);
        await Assert.That(paragraph.ClearFloaters).IsEqualTo(WrapDirection.None);
        await Assert.That(paragraph.ReadLocalValue(Block.ClearFloatersProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }
}

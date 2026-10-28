// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks the native column-break property contract independently of pagination rendering.</summary>
public sealed class BlockColumnBreakPropertyTests
{
    /// <summary>Matches native metadata on the declaring class and its flow blocks.</summary>
    /// <param name="owner">The metadata owner.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(typeof(Block))]
    [Arguments(typeof(Paragraph))]
    [Arguments(typeof(Section))]
    public async Task UsesNativeMetadata(Type owner)
    {
        var property = Block.BreakColumnBeforeProperty;
        var metadata = (FrameworkPropertyMetadata)property.GetMetadata(owner);
        await Assert.That(property.Name).IsEqualTo(nameof(Block.BreakColumnBefore));
        await Assert.That(property.PropertyType).IsEqualTo(typeof(bool));
        await Assert.That(property.OwnerType).IsEqualTo(typeof(Block));
        await Assert.That(property.ReadOnly).IsFalse();
        await Assert.That(property.ValidateValueCallback).IsNull();
        await Assert.That((bool)metadata.DefaultValue!).IsFalse();
        await Assert.That(metadata.AffectsParentMeasure).IsTrue();
        await Assert.That(metadata.Inherits).IsFalse();
        await Assert.That(metadata.AffectsMeasure).IsFalse();
        await Assert.That(metadata.AffectsRender).IsFalse();
        await Assert.That(metadata.AffectsArrange).IsFalse();
        await Assert.That(metadata.AffectsParentArrange).IsFalse();
        await Assert.That(metadata.BindsTwoWayByDefault).IsFalse();
    }

    /// <summary>Shares local dependency-property state with the CLR property.</summary>
    /// <param name="value">The requested preference.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SharesLocalValueAndClear(bool value)
    {
        Paragraph block = new();
        await Assert.That(block.BreakColumnBefore).IsFalse();
        await Assert.That(block.ReadLocalValue(Block.BreakColumnBeforeProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        block.BreakColumnBefore = value;
        await Assert.That(block.GetValue(Block.BreakColumnBeforeProperty)).IsEqualTo((object)value);
        block.SetValue(Block.BreakColumnBeforeProperty, !value);
        await Assert.That(block.BreakColumnBefore).IsEqualTo(!value);
        block.ClearValue(Block.BreakColumnBeforeProperty);
        await Assert.That(block.BreakColumnBefore).IsFalse();
        await Assert.That(block.ReadLocalValue(Block.BreakColumnBeforeProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Does not inherit a surrounding section's column-break preference.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DoesNotInheritParentPreference()
    {
        Section parent = new() { BreakColumnBefore = true };
        Paragraph child = new();
        parent.Blocks.Add(child);
        await Assert.That(child.BreakColumnBefore).IsFalse();
        child.BreakColumnBefore = true;
        parent.BreakColumnBefore = false;
        await Assert.That(child.BreakColumnBefore).IsTrue();
        child.ClearValue(Block.BreakColumnBeforeProperty);
        await Assert.That(child.BreakColumnBefore).IsFalse();
    }

    /// <summary>Declares the native field and nonvirtual instance property.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeclaresNativePublicShape()
    {
        const BindingFlags Flags = BindingFlags.Public | BindingFlags.DeclaredOnly;
        var property = typeof(Block).GetProperty(nameof(Block.BreakColumnBefore), Flags | BindingFlags.Instance)!;
        var field = typeof(Block).GetField(nameof(Block.BreakColumnBeforeProperty), Flags | BindingFlags.Static)!;
        await Assert.That(property.PropertyType).IsEqualTo(typeof(bool));
        await Assert.That(property.GetMethod!.IsVirtual).IsFalse();
        await Assert.That(property.SetMethod!.IsVirtual).IsFalse();
        await Assert.That(property.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(field.FieldType).IsEqualTo(typeof(DependencyProperty));
        await Assert.That(field.IsInitOnly).IsTrue();
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks native block flow direction independently of bidirectional rendering.</summary>
public sealed class BlockFlowDirectionPropertyTests
{
    /// <summary>Checks shared identity and block-specific native metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MatchesNativeIdentityAndMetadata()
    {
        var property = Block.FlowDirectionProperty;
        var metadata = (FrameworkPropertyMetadata)property.GetMetadata(typeof(Block));
        var member = typeof(Block).GetProperty(nameof(Block.FlowDirection), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        var field = typeof(Block).GetField(nameof(Block.FlowDirectionProperty), BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)!;
        await Assert.That(property).IsSameReferenceAs(FrameworkElement.FlowDirectionProperty);
        await Assert.That(property.OwnerType).IsEqualTo(typeof(FrameworkElement));
        await Assert.That(property.PropertyType).IsEqualTo(typeof(FlowDirection));
        await Assert.That(member.PropertyType).IsEqualTo(typeof(FlowDirection));
        await Assert.That(member.GetMethod!.IsVirtual).IsFalse();
        await Assert.That(member.SetMethod!.IsVirtual).IsFalse();
        await Assert.That(field.IsInitOnly).IsTrue();
        await Assert.That(metadata.DefaultValue).IsEqualTo((object)FlowDirection.LeftToRight);
        await Assert.That(metadata.Inherits).IsTrue();
        await Assert.That(metadata.AffectsParentArrange).IsTrue();
        await Assert.That(metadata.AffectsParentMeasure).IsFalse();
        await Assert.That(metadata.AffectsMeasure).IsFalse();
        await Assert.That(metadata.AffectsArrange).IsFalse();
        await Assert.That(metadata.AffectsRender).IsFalse();
        await Assert.That(metadata.BindsTwoWayByDefault).IsFalse();
        await Assert.That(metadata.SubPropertiesDoNotAffectRender).IsFalse();
        await Assert.That(new Paragraph().FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
    }

    /// <summary>Stores both native directions through the shared dependency property.</summary>
    /// <param name="value">The accepted direction.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(FlowDirection.LeftToRight)]
    [Arguments(FlowDirection.RightToLeft)]
    public async Task AcceptsDefinedDirections(FlowDirection value)
    {
        Paragraph paragraph = new() { FlowDirection = value };
        await Assert.That(paragraph.FlowDirection).IsEqualTo(value);
        await Assert.That(paragraph.ReadLocalValue(FrameworkElement.FlowDirectionProperty)).IsEqualTo((object)value);
    }

    /// <summary>Rejects invalid enum values while preserving the previously accepted direction.</summary>
    /// <param name="value">The unnamed enum value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(-1)]
    [Arguments(2)]
    [Arguments(int.MaxValue)]
    public async Task RejectsUnnamedDirections(int value)
    {
        Paragraph paragraph = new() { FlowDirection = FlowDirection.RightToLeft };
        var failure = await Assert.That(() => paragraph.FlowDirection = (FlowDirection)value).Throws<ArgumentException>();
        ArgumentNullException.ThrowIfNull(failure);
        await Assert.That(failure.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That(failure.ParamName).IsNull();
        await Assert.That(paragraph.FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
        await Assert.That(paragraph.ReadLocalValue(Block.FlowDirectionProperty)).IsEqualTo((object)FlowDirection.RightToLeft);
    }

    /// <summary>Inherits direction and restores inheritance after clearing a local override.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InheritsThroughSectionAndClearsLocalOverride()
    {
        Paragraph paragraph = new();
        Section section = new(paragraph) { FlowDirection = FlowDirection.RightToLeft };
        await Assert.That(paragraph.FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
        await Assert.That(paragraph.ReadLocalValue(Block.FlowDirectionProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        paragraph.FlowDirection = FlowDirection.LeftToRight;
        await Assert.That(paragraph.FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
        paragraph.ClearValue(Block.FlowDirectionProperty);
        await Assert.That(paragraph.FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
        section.FlowDirection = FlowDirection.LeftToRight;
        await Assert.That(paragraph.FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
    }
}

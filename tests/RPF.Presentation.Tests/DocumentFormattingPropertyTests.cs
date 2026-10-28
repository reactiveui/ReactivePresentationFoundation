// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks native inline and paragraph formatting ownership and defaults.</summary>
public sealed class DocumentFormattingPropertyTests
{
    /// <summary>Checks declared public members, dependency-property identity and metadata.</summary>
    /// <param name="owner">The native formatting owner.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(typeof(Inline))]
    [Arguments(typeof(Paragraph))]
    public async Task DecorationsHaveNativeOwnershipAndMetadata(Type owner)
    {
        var property = owner.GetProperty(nameof(Inline.TextDecorations), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        var field = owner.GetField(nameof(Inline.TextDecorationsProperty), BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)!;
        var dependencyProperty = (DependencyProperty)field.GetValue(null)!;
        var metadata = (FrameworkPropertyMetadata)dependencyProperty.GetMetadata(owner);
        await Assert.That(property.PropertyType).IsEqualTo(typeof(TextDecorationCollection));
        await Assert.That(property.GetMethod!.IsVirtual).IsFalse();
        await Assert.That(property.SetMethod!.IsVirtual).IsFalse();
        await Assert.That(field.IsInitOnly).IsTrue();
        await Assert.That(dependencyProperty).IsSameReferenceAs(Inline.TextDecorationsProperty);
        await Assert.That(dependencyProperty).IsSameReferenceAs(TextBlock.TextDecorationsProperty);
        await Assert.That(dependencyProperty.OwnerType).IsEqualTo(typeof(Inline));
        await Assert.That(metadata.AffectsRender).IsTrue();
        await Assert.That(metadata.AffectsMeasure).IsFalse();
        await Assert.That(metadata.Inherits).IsFalse();
        await Assert.That(((TextDecorationCollection)metadata.DefaultValue!).IsFrozen).IsTrue();
    }

    /// <summary>Promotes each owner's mutable default independently and permits null replacement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DecorationsUseIndependentMutableDefaults()
    {
        Run first = new();
        Run second = new();
        Paragraph paragraph = new();
        var firstCollection = first.TextDecorations;
        var secondCollection = second.TextDecorations;
        var paragraphCollection = paragraph.TextDecorations;
        await Assert.That(firstCollection.IsFrozen).IsFalse();
        await Assert.That(paragraphCollection.IsFrozen).IsFalse();
        await Assert.That(firstCollection).IsNotSameReferenceAs(secondCollection);
        await Assert.That(firstCollection).IsNotSameReferenceAs(paragraphCollection);
        firstCollection.Add(new TextDecoration());
        paragraphCollection.Add(new TextDecoration());
        await Assert.That(first.TextDecorations.Count).IsEqualTo(1);
        await Assert.That(paragraph.TextDecorations.Count).IsEqualTo(1);
        await Assert.That(second.TextDecorations.Count).IsEqualTo(0);
        first.TextDecorations = null!;
        paragraph.TextDecorations = null!;
        await Assert.That(first.TextDecorations).IsNull();
        await Assert.That(paragraph.TextDecorations).IsNull();
    }

    /// <summary>Shares direction identity and inherits the containing paragraph's effective value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InlineFlowDirectionSharesNativePropertyAndInherits()
    {
        var property = typeof(Inline).GetProperty(nameof(Inline.FlowDirection), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        var field = typeof(Inline).GetField(nameof(Inline.FlowDirectionProperty), BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)!;
        await Assert.That(property.PropertyType).IsEqualTo(typeof(FlowDirection));
        await Assert.That(field.IsInitOnly).IsTrue();
        await Assert.That(Inline.FlowDirectionProperty).IsSameReferenceAs(FrameworkElement.FlowDirectionProperty);
        Run run = new();
        Paragraph paragraph = new(run) { FlowDirection = FlowDirection.RightToLeft };
        await Assert.That(run.FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
        run.FlowDirection = FlowDirection.LeftToRight;
        await Assert.That(run.FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
        run.ClearValue(Inline.FlowDirectionProperty);
        await Assert.That(run.FlowDirection).IsEqualTo(paragraph.FlowDirection);
    }
}

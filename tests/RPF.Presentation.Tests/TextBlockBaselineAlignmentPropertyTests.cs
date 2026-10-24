// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks Inline baseline alignment's WPF property contract without asserting layout behavior.</summary>
public sealed class TextBlockBaselineAlignmentPropertyTests
{
    /// <summary>Checks the declaring owner, property type, default and non-inherited parent-measure metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PropertyHasCanonicalOwnerDefaultAndMetadata()
    {
        var property = Inline.BaselineAlignmentProperty;
        var metadata = (FrameworkPropertyMetadata)property.GetMetadata(typeof(Inline));
        await Assert.That(property.OwnerType).IsEqualTo(typeof(Inline));
        await Assert.That(property.PropertyType).IsEqualTo(typeof(BaselineAlignment));
        await Assert.That(property.Name).IsEqualTo(nameof(Inline.BaselineAlignment));
        await Assert.That(metadata.DefaultValue).IsEqualTo(BaselineAlignment.Baseline);
        await Assert.That(metadata.AffectsParentMeasure).IsTrue();
        await Assert.That(metadata.AffectsMeasure).IsFalse();
        await Assert.That(metadata.AffectsArrange).IsFalse();
        await Assert.That(metadata.AffectsParentArrange).IsFalse();
        await Assert.That(metadata.AffectsRender).IsFalse();
        await Assert.That(metadata.Inherits).IsFalse();
        await Assert.That(new Run().BaselineAlignment).IsEqualTo(BaselineAlignment.Baseline);
        await Assert.That(new Span().BaselineAlignment).IsEqualTo(BaselineAlignment.Baseline);
        await Assert.That(new InlineUIContainer().BaselineAlignment).IsEqualTo(BaselineAlignment.Baseline);
    }

    /// <summary>Accepts every canonical WPF baseline alignment.</summary>
    /// <param name="alignment">The alignment to store.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BaselineAlignment.Baseline)]
    [Arguments(BaselineAlignment.Bottom)]
    [Arguments(BaselineAlignment.Center)]
    [Arguments(BaselineAlignment.Subscript)]
    [Arguments(BaselineAlignment.Superscript)]
    [Arguments(BaselineAlignment.TextBottom)]
    [Arguments(BaselineAlignment.TextTop)]
    [Arguments(BaselineAlignment.Top)]
    public async Task EveryDefinedAlignmentRoundTrips(BaselineAlignment alignment)
    {
        var run = new Run { BaselineAlignment = alignment };
        await Assert.That(run.BaselineAlignment).IsEqualTo(alignment);
        await Assert.That(run.GetValue(Inline.BaselineAlignmentProperty)).IsEqualTo(alignment);
    }

    /// <summary>Rejects undefined enum values through both setters without changing the previous value.</summary>
    /// <param name="invalidValue">The undefined enum value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(-1)]
    [Arguments(8)]
    [Arguments(int.MinValue)]
    [Arguments(int.MaxValue)]
    public async Task InvalidAlignmentPreservesExistingValue(int invalidValue)
    {
        var run = new Run { BaselineAlignment = BaselineAlignment.Subscript };
        await Assert.That(() => run.BaselineAlignment = (BaselineAlignment)invalidValue).Throws<ArgumentException>();
        await Assert.That(run.BaselineAlignment).IsEqualTo(BaselineAlignment.Subscript);
        await Assert.That(() => run.SetValue(Inline.BaselineAlignmentProperty, (BaselineAlignment)invalidValue)).Throws<ArgumentException>();
        await Assert.That(run.BaselineAlignment).IsEqualTo(BaselineAlignment.Subscript);
    }

    /// <summary>Keeps parent, child and sibling values independent when nested in a TextBlock.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedInlineValuesDoNotInherit()
    {
        var child = new Run("child");
        var sibling = new Run("sibling") { BaselineAlignment = BaselineAlignment.Subscript };
        var span = new Span(child) { BaselineAlignment = BaselineAlignment.Superscript };
        span.Inlines.Add(sibling);
        var target = new TextBlock(span);
        await Assert.That(child.BaselineAlignment).IsEqualTo(BaselineAlignment.Baseline);
        await Assert.That(sibling.BaselineAlignment).IsEqualTo(BaselineAlignment.Subscript);
        span.BaselineAlignment = BaselineAlignment.Top;
        await Assert.That(child.BaselineAlignment).IsEqualTo(BaselineAlignment.Baseline);
        await Assert.That(sibling.BaselineAlignment).IsEqualTo(BaselineAlignment.Subscript);
        child.BaselineAlignment = BaselineAlignment.Bottom;
        await Assert.That(span.BaselineAlignment).IsEqualTo(BaselineAlignment.Top);
        child.ClearValue(Inline.BaselineAlignmentProperty);
        await Assert.That(child.BaselineAlignment).IsEqualTo(BaselineAlignment.Baseline);
        await Assert.That(target.Inlines.Count).IsEqualTo(1);
    }
}

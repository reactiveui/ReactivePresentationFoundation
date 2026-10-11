// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks Inline's own defaults independently from TextBlock's AddOwner metadata.</summary>
public sealed class TextBlockDecorationDefaultTests
{
    /// <summary>Matches the pinned Inline registration rather than only its host override.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InlineMetadataHasFrozenPrototypeAndRenderOnlyFlags()
    {
        var metadata = (FrameworkPropertyMetadata)Inline.TextDecorationsProperty.GetMetadata(typeof(Inline));
        await Assert.That(Inline.TextDecorationsProperty.OwnerType).IsEqualTo(typeof(Inline));
        await Assert.That(metadata.AffectsRender).IsTrue();
        await Assert.That(metadata.AffectsMeasure).IsFalse();
        await Assert.That(metadata.Inherits).IsFalse();
        await Assert.That(((TextDecorationCollection)metadata.DefaultValue!).IsFrozen).IsTrue();
    }

    /// <summary>Promotes a changed default without sharing it with unrelated or nested owners.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MutableInlineDefaultsRemainIndependentAndPromoteLocally()
    {
        var first = new Run("first");
        var second = new Run("second");
        var firstDecorations = first.TextDecorations!;
        var secondDecorations = second.TextDecorations!;
        await Assert.That(firstDecorations.IsFrozen).IsFalse();
        await Assert.That(secondDecorations.IsFrozen).IsFalse();
        await Assert.That(firstDecorations).IsNotSameReferenceAs(secondDecorations);
        firstDecorations.Add(new TextDecoration());
        await Assert.That(secondDecorations.Count).IsEqualTo(0);
        await Assert.That(first.ReadLocalValue(Inline.TextDecorationsProperty)).IsSameReferenceAs(firstDecorations);
        var span = new Span(second);
        var spanDecorations = span.TextDecorations!;
        spanDecorations.Add(new TextDecoration { Location = TextDecorationLocation.OverLine });
        await Assert.That(secondDecorations.Count).IsEqualTo(0);
        await Assert.That(spanDecorations).IsNotSameReferenceAs(firstDecorations);
    }
}

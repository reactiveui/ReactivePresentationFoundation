// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the text effects members on the three framework owners.</summary>
public sealed class TextEffectsOwnerTests
{
    /// <summary>Verifies shared identity and render-only metadata on every owner.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task OwnersSharePropertyWithRenderOnlyMetadata()
    {
        await Assert.That(ReferenceEquals(TextElement.TextEffectsProperty, TextBlock.TextEffectsProperty)).IsTrue();
        await Assert.That(ReferenceEquals(TextElement.TextEffectsProperty, FlowDocument.TextEffectsProperty)).IsTrue();
        foreach (var type in new[] { typeof(TextElement), typeof(TextBlock), typeof(FlowDocument) })
        {
            var metadata = (FrameworkPropertyMetadata)TextElement.TextEffectsProperty.GetMetadata(type);
            await Assert.That(metadata.AffectsRender).IsTrue();
            await Assert.That(metadata.AffectsMeasure || metadata.AffectsArrange || metadata.Inherits).IsFalse();
            var prototype = (TextEffectCollection)metadata.DefaultValue;
            await Assert.That(prototype.IsFrozen).IsTrue();
            await Assert.That(prototype.Count).IsEqualTo(0);
        }
    }

    /// <summary>Verifies defaults are cached independently and promote on their first mutation.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task MutableDefaultsAreIndependentAndPromoteToLocalValues()
    {
        DependencyObject[] owners = [new Run(), new Run(), new TextBlock(), new TextBlock(), new FlowDocument(), new FlowDocument()];
        foreach (var owner in owners)
        {
            var effects = (TextEffectCollection)owner.GetValue(TextElement.TextEffectsProperty)!;
            await Assert.That(effects.IsFrozen).IsFalse();
            await Assert.That(ReferenceEquals(effects, owner.GetValue(TextElement.TextEffectsProperty))).IsTrue();
            await Assert.That(ReferenceEquals(owner.ReadLocalValue(TextElement.TextEffectsProperty), DependencyProperty.UnsetValue)).IsTrue();
            effects.Add(new());
            await Assert.That(ReferenceEquals(owner.ReadLocalValue(TextElement.TextEffectsProperty), effects)).IsTrue();
        }

        for (var index = 1; index < owners.Length; index++)
        {
            await Assert.That(ReferenceEquals(owners[0].GetValue(TextElement.TextEffectsProperty), owners[index].GetValue(TextElement.TextEffectsProperty))).IsFalse();
        }
    }

    /// <summary>Verifies explicit null survives CLR setters and clears restore fresh defaults.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ExplicitNullIsAcceptedByEachOwner()
    {
        var run = new Run { TextEffects = null };
        var block = new TextBlock { TextEffects = null };
        var document = new FlowDocument { TextEffects = null };
        await Assert.That(run.TextEffects).IsNull();
        await Assert.That(block.TextEffects).IsNull();
        await Assert.That(document.TextEffects).IsNull();
        foreach (var owner in new DependencyObject[] { run, block, document })
        {
            owner.ClearValue(TextElement.TextEffectsProperty);
            await Assert.That(owner.GetValue(TextElement.TextEffectsProperty)).IsTypeOf<TextEffectCollection>();
        }
    }

    /// <summary>Verifies document notifications include collection and child edits without inheritance.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task EffectsNotifyDocumentChangesWithoutFlowingIntoChildren()
    {
        var run = new Run("text");
        var document = new FlowDocument(new Paragraph(run));
        var effect = new TextEffect();
        var revision = document.Revision;
        document.TextEffects.Add(effect);
        await Assert.That(document.Revision > revision).IsTrue();
        await Assert.That(run.TextEffects.Count).IsEqualTo(0);
        revision = document.Revision;
        effect.PositionCount = 1;
        await Assert.That(document.Revision > revision).IsTrue();
        revision = document.Revision;
        run.TextEffects = new TextEffectCollection { new TextEffect() };
        await Assert.That(document.Revision > revision).IsTrue();
    }
}

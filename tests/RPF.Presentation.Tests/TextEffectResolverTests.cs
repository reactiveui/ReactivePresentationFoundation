// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks symbol-aware effect resolution and live target collections.</summary>
public sealed class TextEffectResolverTests
{
    /// <summary>The number of nonempty runs in the nested fixture.</summary>
    private const int TextBlockCount = 3;

    /// <summary>The number of text blocks intersected by the clipped range.</summary>
    private const int ClippedBlockCount = 2;

    /// <summary>Checks that nested text parents and structural boundaries remain separate.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedTextAndStructuralSymbolsResolveInDocumentOrder()
    {
        var first = new Run("ab");
        var second = new Run("cd");
        var third = new Run("ef");
        var nested = new Span(second);
        nested.Inlines.Add(new Span());
        var paragraph = new Paragraph(first);
        paragraph.Inlines.Add(new Run());
        paragraph.Inlines.Add(nested);
        paragraph.Inlines.Add(new LineBreak());
        paragraph.Inlines.Add(new InlineUIContainer(new Button()));
        paragraph.Inlines.Add(third);
        var document = new FlowDocument(paragraph);
        document.Blocks.Add(new Paragraph());
        var source = new TextEffect { PositionStart = int.MaxValue, PositionCount = int.MaxValue };
        var targets = TextEffectResolver.Resolve(document.ContentStart, document.ContentEnd, source);
        await Assert.That(targets.Length).IsEqualTo(TextBlockCount);
        var runs = new[] { first, second, third };
        for (var index = 0; index < targets.Length; index++)
        {
            await Assert.That(targets[index].Element).IsSameReferenceAs(runs[index]);
            await Assert.That(targets[index].TextEffect.PositionStart).IsEqualTo(document.ContentStart.GetOffsetToPosition(runs[index].ContentStart));
            await Assert.That(targets[index].TextEffect.PositionCount).IsEqualTo(runs[index].Text.Length);
            await Assert.That(targets[index].IsEnabled).IsFalse();
            await Assert.That(ReferenceEquals(targets[index].TextEffect, source)).IsFalse();
        }

        await Assert.That(source.PositionStart).IsEqualTo(int.MaxValue);
        await Assert.That(source.PositionCount).IsEqualTo(int.MaxValue);
        await Assert.That(TextEffectResolver.Resolve(document.ContentStart, document.ContentStart, source).Length).IsEqualTo(0);
        var clippedStart = first.ContentStart.GetPositionAtOffset(1)!;
        var clippedEnd = second.ContentStart.GetPositionAtOffset(1)!;
        var clipped = TextEffectResolver.Resolve(clippedStart, clippedEnd, source);
        await Assert.That(clipped.Length).IsEqualTo(ClippedBlockCount);
        await Assert.That(clipped[0].TextEffect.PositionCount).IsEqualTo(1);
        await Assert.That(clipped[1].TextEffect.PositionCount).IsEqualTo(1);
    }

    /// <summary>Checks effect-first validation and parameterless range errors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GuardOrderAndRangeErrorsMatchWpf()
    {
        var document = new FlowDocument(new Paragraph(new Run("a")));
        var other = new FlowDocument();
        await Assert.That(Capture(static () => TextEffectResolver.Resolve(null!, null!, null!)).ParamName).IsEqualTo("effect");
        await Assert.That(Capture(static () => TextEffectResolver.Resolve(null!, null!, new())).ParamName).IsEqualTo("startPosition");
        await Assert.That(Capture(() => TextEffectResolver.Resolve(document.ContentStart, null!, new())).ParamName).IsEqualTo("endPosition");
        await Assert.That(Capture(() => TextEffectResolver.Resolve(document.ContentStart, other.ContentStart, new())).ParamName).IsNull();
        await Assert.That(Capture(() => TextEffectResolver.Resolve(document.ContentEnd, document.ContentStart, new())).ParamName).IsNull();
    }

    /// <summary>Checks identity, duplicate removal, collection replacement, and frozen no-op behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TargetsTrackTheLiveCollectionAndOnlyMutateWhenNecessary()
    {
        var run = new Run("text");
        var document = new FlowDocument(new Paragraph(run));
        var target = TextEffectResolver.Resolve(document.ContentStart, document.ContentEnd, new())[0];
        run.TextEffects = null!;
        target.Disable();
        await Assert.That(target.IsEnabled).IsFalse();
        target.Enable();
        var original = run.TextEffects;
        target.Enable();
        await Assert.That(original.Count).IsEqualTo(1);
        original.Add(target.TextEffect);
        target.Disable();
        await Assert.That(original.Count).IsEqualTo(1);
        await Assert.That(target.IsEnabled).IsTrue();
        original.Freeze();
        target.Enable();
        await Assert.That(target.Disable).Throws<InvalidOperationException>();
        var replacement = new TextEffectCollection { target.TextEffect.Clone() };
        run.TextEffects = replacement;
        await Assert.That(target.IsEnabled).IsFalse();
        target.Disable();
        replacement.Freeze();
        target.Disable();
        await Assert.That(target.Enable).Throws<InvalidOperationException>();
        run.TextEffects = new();
        target.Enable();
        await Assert.That(target.IsEnabled).IsTrue();
        await Assert.That(original.Count).IsEqualTo(1);
    }

    /// <summary>Captures the exact argument exception raised by an operation.</summary>
    /// <param name="operation">The operation expected to fail.</param>
    /// <returns>The argument exception.</returns>
    private static ArgumentException Capture(Action operation)
    {
        try
        {
            operation();
        }
        catch (ArgumentException error)
        {
            return error;
        }

        throw new InvalidOperationException("Expected argument validation to fail.");
    }
}

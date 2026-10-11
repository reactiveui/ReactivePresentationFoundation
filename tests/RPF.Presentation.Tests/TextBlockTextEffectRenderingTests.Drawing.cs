// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks effect drawing scopes, primitive isolation and exception unwinding.</summary>
public sealed partial class TextBlockTextEffectRenderingTests
{
    /// <summary>The first transformation's horizontal translation.</summary>
    private const double TranslationX = 3;

    /// <summary>The first transformation's vertical translation.</summary>
    private const double TranslationY = 4;

    /// <summary>The drawing operation observed by a one-shot callback.</summary>
    public enum CallbackPoint
    {
        /// <summary>A transform push.</summary>
        Transform,

        /// <summary>A clip push.</summary>
        Clip,

        /// <summary>A glyph publication.</summary>
        Glyph,
    }

    /// <summary>Pushes each effect's transform then clip in collection order at the existing glyph origin.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformAndClipScopesFollowCollectionOrderWithoutMovingGlyphOrigin()
    {
        const double SecondScale = 2;
        const double FirstClipTop = 2;
        const int ExpectedScopes = 4;
        const int ExpectedCommands = 10;
        var first = new TextEffect(new TranslateTransform(TranslationX, TranslationY), Brushes.Red, new RectangleGeometry(new(1, FirstClipTop, FontSize, FontSize)), 1, 1);
        var second = new TextEffect(new ScaleTransform(SecondScale, SecondScale), null, new RectangleGeometry(new(0, 0, FontSize, FontSize)), 1, 1);
        var target = new TextBlock { Text = "AB", FontSize = FontSize, TextEffects = [first, second] };
        Layout(target);
        var commands = Draw(target);
        await Assert.That(commands.Count).IsEqualTo(ExpectedCommands);
        await Assert.That(commands[0]).IsTypeOf<FormattedTextDrawCommand>();
        await Assert.That(((TransformDrawCommand)commands[1]).Transform!.Value).IsEqualTo(first.Transform!.Value);
        await Assert.That(((ClipDrawCommand)commands[2]).CurrentRect).IsEqualTo(first.Clip!.Bounds);
        await Assert.That(((TransformDrawCommand)commands[3]).Transform!.Value).IsEqualTo(second.Transform!.Value);
        await Assert.That(((ClipDrawCommand)commands[4]).CurrentRect).IsEqualTo(second.Clip!.Bounds);
        var glyph = (FormattedTextDrawCommand)commands[5];
        await Assert.That(glyph.Text.Text).IsEqualTo("B");
        await Assert.That(glyph.Origin).IsEqualTo(new(FontSize, 0));
        await Assert.That(ColorOf(glyph)).IsEqualTo(Colors.Red);
        await Assert.That(CountCommands<PopDrawCommand>(commands)).IsEqualTo(ExpectedScopes);
        await Assert.That(ScopeDepth(commands)).IsEqualTo(0);
        await Assert.That(target.DesiredSize.Width).IsEqualTo(FontSize + FontSize);
    }

    /// <summary>Leaves character backgrounds and decoration strokes outside the effect scopes and foreground.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EffectsApplyOnlyToGlyphsAndPreserveBackgroundAndDecorationForeground()
    {
        const int ExpectedCommands = 7;
        var run = new Run("A")
        {
            Foreground = Brushes.Green,
            Background = Brushes.Blue,
            TextDecorations = [new TextDecoration()],
            TextEffects = [new(new TranslateTransform(TranslationX, TranslationY), Brushes.Red, new RectangleGeometry(new(0, 0, FontSize, FontSize)), 1, 1)],
        };
        var target = new TextBlock(run) { FontSize = FontSize };
        Layout(target);
        var commands = Draw(target);
        await Assert.That(commands.Count).IsEqualTo(ExpectedCommands);
        await Assert.That(((SolidColorBrush)((RectangleDrawCommand)commands[0]).Brush!).Color).IsEqualTo(Colors.Blue);
        await Assert.That(commands[1]).IsTypeOf<TransformDrawCommand>();
        await Assert.That(commands[2]).IsTypeOf<ClipDrawCommand>();
        await Assert.That(ColorOf((FormattedTextDrawCommand)commands[3])).IsEqualTo(Colors.Red);
        await Assert.That(commands[4]).IsTypeOf<PopDrawCommand>();
        await Assert.That(commands[5]).IsTypeOf<PopDrawCommand>();
        await Assert.That(((SolidColorBrush)((RectangleDrawCommand)commands[6]).Brush!).Color).IsEqualTo(Colors.Green);
        await Assert.That(ScopeDepth(commands)).IsEqualTo(0);
    }

    /// <summary>Does not apply a container's effect collection to its embedded visual.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmbeddedVisualDoesNotReceiveTextEffectScopes()
    {
        var child = new Border { Width = FontSize, Height = FontSize, Background = Brushes.Green };
        var container = new InlineUIContainer(child)
        {
            TextEffects = [new(new TranslateTransform(TranslationX, TranslationY), Brushes.Red, new RectangleGeometry(new(0, 0, FontSize, FontSize)), 0, FullContentCount)],
        };
        var target = new TextBlock(container) { FontSize = FontSize };
        Layout(target);
        var commands = Draw(target);
        await Assert.That(CountCommands<TransformDrawCommand>(commands)).IsEqualTo(0);
        await Assert.That(CountCommands<ClipDrawCommand>(commands)).IsEqualTo(0);
        await Assert.That(Glyphs(commands).Length).IsEqualTo(0);
        await Assert.That(child.IsArrangeValid).IsTrue();
    }

    /// <summary>Restores each committed scope when a push or glyph draw fails on either side of a push commit.</summary>
    /// <param name="failurePoint">The operation that throws.</param>
    /// <param name="beforePush">Whether a push fails before recording its state.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(CallbackPoint.Transform, true)]
    [Arguments(CallbackPoint.Transform, false)]
    [Arguments(CallbackPoint.Clip, true)]
    [Arguments(CallbackPoint.Clip, false)]
    [Arguments(CallbackPoint.Glyph, true)]
    public async Task DrawingFailurePopsPreviouslyCommittedScopes(CallbackPoint failurePoint, bool beforePush)
    {
        var target = CreateProbe();
        Layout(target);
        using var drawing = new EffectCallbackRecorder(failurePoint, static () => throw new InvalidOperationException("Fixture drawing failure."), beforePush);
        await Assert.That(() => target.DrawDirect(drawing)).Throws<InvalidOperationException>();
        var expectedTransforms = failurePoint == CallbackPoint.Transform && beforePush ? 0 : 1;
        var expectedClips = failurePoint == CallbackPoint.Glyph || (failurePoint == CallbackPoint.Clip && !beforePush) ? 1 : 0;
        await Assert.That(Glyphs(drawing.Commands).Length).IsEqualTo(0);
        await Assert.That(CountCommands<TransformDrawCommand>(drawing.Commands)).IsEqualTo(expectedTransforms);
        await Assert.That(CountCommands<ClipDrawCommand>(drawing.Commands)).IsEqualTo(expectedClips);
        await Assert.That(CountCommands<PopDrawCommand>(drawing.Commands)).IsEqualTo(expectedTransforms + expectedClips);
        await Assert.That(ScopeDepth(drawing.Commands)).IsEqualTo(0);
        await Assert.That(drawing.Pop).Throws<InvalidOperationException>();
    }

    /// <summary>Creates a plain-text probe whose first glyph owns two effect scopes.</summary>
    /// <returns>The render probe.</returns>
    private static EffectRenderProbe CreateProbe() => new()
    {
        Text = "AB",
        FontSize = FontSize,
        TextEffects = [new(new TranslateTransform(TranslationX, TranslationY), Brushes.Red, new RectangleGeometry(new(0, 0, FontSize, FontSize)), 0, 1)],
    };

    /// <summary>Counts a single kind of drawing publication.</summary>
    /// <typeparam name="TCommand">The command type.</typeparam>
    /// <param name="commands">The captured commands.</param>
    /// <returns>The matching command count.</returns>
    private static int CountCommands<TCommand>(IReadOnlyList<DrawCommand> commands)
        where TCommand : DrawCommand
    {
        var count = 0;
        foreach (var command in commands)
        {
            if (command is TCommand)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Computes the active effect scope depth before recorder disposal can repair an imbalance.</summary>
    /// <param name="commands">The captured commands.</param>
    /// <returns>The open scope count, or a negative value for an unmatched pop.</returns>
    private static int ScopeDepth(IReadOnlyList<DrawCommand> commands)
    {
        var depth = 0;
        foreach (var command in commands)
        {
            if (command is TransformDrawCommand or ClipDrawCommand)
            {
                depth++;
            }
            else if (command is PopDrawCommand)
            {
                depth--;
                if (depth < 0)
                {
                    return depth;
                }
            }
        }

        return depth;
    }

    /// <summary>Exposes the production render callback independently of retained replay.</summary>
    private sealed class EffectRenderProbe : TextBlock
    {
        /// <summary>Draws through the production override.</summary>
        /// <param name="drawing">The observing drawing context.</param>
        internal void DrawDirect(DrawingContext drawing) => OnRender(drawing);
    }

    /// <summary>Observes one push or glyph publication while leaving pop operations independent.</summary>
    /// <param name="point">The callback boundary.</param>
    /// <param name="callback">The mutation or failure.</param>
    /// <param name="beforePush">Whether to invoke before the selected push commits.</param>
    private sealed class EffectCallbackRecorder(CallbackPoint point, Action callback, bool beforePush = false) : DrawingRecorder
    {
        /// <summary>Prevents structural calls from masquerading as glyph publication.</summary>
        private bool _structural;

        /// <summary>Prevents repeated callback execution.</summary>
        private bool _invoked;

        /// <inheritdoc/>
        public override void PushTransform(Transform? transform) => InScope(CallbackPoint.Transform, () => base.PushTransform(transform));

        /// <inheritdoc/>
        public override void PushClip(Geometry clipGeometry) => InScope(CallbackPoint.Clip, () => base.PushClip(clipGeometry));

        /// <inheritdoc/>
        public override void Pop()
        {
            _structural = true;
            try
            {
                base.Pop();
            }
            finally
            {
                _structural = false;
            }
        }

        /// <inheritdoc/>
        protected override void VerifyApiNonstructuralChange()
        {
            base.VerifyApiNonstructuralChange();
            if (_structural)
            {
                return;
            }

            Invoke(CallbackPoint.Glyph);
        }

        /// <summary>Runs a structural operation with an optional callback on either side of its commit.</summary>
        /// <param name="operationPoint">The structural operation kind.</param>
        /// <param name="operation">The recorder operation.</param>
        private void InScope(CallbackPoint operationPoint, Action operation)
        {
            _structural = true;
            try
            {
                if (beforePush)
                {
                    Invoke(operationPoint);
                }

                operation();
                if (!beforePush)
                {
                    Invoke(operationPoint);
                }
            }
            finally
            {
                _structural = false;
            }
        }

        /// <summary>Invokes the configured one-shot callback at its selected boundary.</summary>
        /// <param name="operationPoint">The current boundary.</param>
        private void Invoke(CallbackPoint operationPoint)
        {
            if (_invoked || operationPoint != point)
            {
                return;
            }

            _invoked = true;
            callback();
        }
    }
}

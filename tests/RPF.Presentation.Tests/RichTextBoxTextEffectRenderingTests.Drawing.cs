// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks glyph-only effects, line-local coordinates and reentrant drawing unwinding.</summary>
public sealed partial class RichTextBoxTextEffectRenderingTests
{
    /// <summary>The drawing boundary observed by a one-shot callback.</summary>
    public enum CallbackPoint
    {
        /// <summary>The effect transform push.</summary>
        Transform,

        /// <summary>The effect clip push.</summary>
        Clip,

        /// <summary>The effected glyph publication.</summary>
        Glyph,
    }

    /// <summary>Effects see line-local glyph positions before the viewport translation is applied.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EffectTransformAndClipUseTheLineFrameBeforeViewportTranslation()
    {
        const double Scale = 2;
        var effect = new TextEffect(new ScaleTransform(Scale, Scale), Brushes.Red, new RectangleGeometry(new(FontSize, 0, FontSize, FontSize)), FirstTextStart + 1, 1);
        var editor = Create(new(new Run("AB") { TextEffects = [effect] }));
        var commands = Draw(editor);
        var glyphs = Glyphs(commands);
        var effectIndex = FindScaleTransformIndex(commands);
        await Assert.That(effectIndex).IsGreaterThan(0);
        await Assert.That(commands[effectIndex - 1]).IsTypeOf<TransformDrawCommand>();
        await Assert.That(((TransformDrawCommand)commands[effectIndex - 1]).Transform!.Value).IsEqualTo(new TranslateTransform(0, 0).Value);
        await Assert.That(commands[effectIndex + 1]).IsTypeOf<ClipDrawCommand>();
        await Assert.That(((ClipDrawCommand)commands[effectIndex + 1]).CurrentRect).IsEqualTo(effect.Clip!.Bounds);
        await Assert.That(glyphs[1].Origin).IsEqualTo(new(FontSize, 0));
        await Assert.That(WorldOrigin(commands, glyphs[1])).IsEqualTo(new(Inset + (FontSize * Scale), Inset));
        await Assert.That(editor.GetCharacterRect(1).X).IsEqualTo(Inset + FontSize);
        await Assert.That(ScopeDepth(commands)).IsEqualTo(0);
    }

    /// <summary>A wrapped line's vertical placement belongs outside its effect coordinate space.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrappedEffectKeepsItsClipInTheNewLineLocalFrame()
    {
        const double ContentWidth = 20;
        const double Scale = 2;
        var editor = Create(
            new(new Run("AV")
            {
                TextEffects = [new(new ScaleTransform(Scale, Scale), Brushes.Red, new RectangleGeometry(new(0, 0, FontSize, FontSize)), FirstTextStart + 1, 1)],
            }),
            ContentWidth + Inset + Inset);
        var commands = Draw(editor);
        var glyph = Glyphs(commands)[1];
        var rectangle = editor.GetCharacterRect(1);
        await Assert.That(glyph.Origin).IsEqualTo(new(0, 0));
        await Assert.That(WorldOrigin(commands, glyph)).IsEqualTo(new(Inset, rectangle.Y));
        await Assert.That(CommandsOfType<ClipDrawCommand>(commands)[^1].CurrentRect).IsEqualTo(new(0, 0, FontSize, FontSize));
        await Assert.That(ScopeDepth(commands)).IsEqualTo(0);
    }

    /// <summary>Right alignment moves the line outside effect space rather than scaling the alignment shift.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AlignedLineTranslationRemainsOutsideTheEffectTransform()
    {
        const double Scale = 2;
        var paragraph = new Paragraph(new Run("AB")
        {
            TextEffects = [new(new ScaleTransform(Scale, Scale), Brushes.Red, new RectangleGeometry(new(FontSize, 0, FontSize, FontSize)), FirstTextStart + 1, 1)],
        }) { TextAlignment = TextAlignment.Right };
        var editor = Create(paragraph);
        var commands = Draw(editor);
        var glyph = Glyphs(commands)[1];
        var first = editor.GetCharacterRect(0);
        await Assert.That(first.X).IsGreaterThan(Inset);
        await Assert.That(glyph.Origin).IsEqualTo(new(FontSize, 0));
        await Assert.That(WorldOrigin(commands, glyph)).IsEqualTo(new(first.X + (FontSize * Scale), first.Y));
        await Assert.That(CommandsOfType<ClipDrawCommand>(commands)[^1].CurrentRect).IsEqualTo(new(FontSize, 0, FontSize, FontSize));
        await Assert.That(ScopeDepth(commands)).IsEqualTo(0);
    }

    /// <summary>Scrolling translates the line visual outside the effect's unchanged local clip.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScrollingTranslatesLineFramesWithoutChangingEffectClipCoordinates()
    {
        const double Scale = 2;
        const int LineCount = 12;
        var text = string.Join("\r\n", Enumerable.Repeat("A", LineCount));
        var clip = new RectangleGeometry(new(0, 0, FontSize, FontSize));
        var editor = Create(new(new Run(text)
        {
            TextEffects = [new(new ScaleTransform(Scale, Scale), Brushes.Red, clip, FirstTextStart, AllSymbols)],
        }));
        var original = Draw(editor);
        var originalGlyph = Glyphs(original)[0];
        editor.ScrollToVerticalOffset(FontSize);
        var current = Draw(editor);
        var currentGlyph = Glyphs(current)[0];
        await Assert.That(editor.VerticalOffset).IsGreaterThan(0);
        await Assert.That(currentGlyph.Origin).IsEqualTo(originalGlyph.Origin);
        await Assert.That(WorldOrigin(current, currentGlyph).Y).IsEqualTo(WorldOrigin(original, originalGlyph).Y - editor.VerticalOffset);
        await Assert.That(CommandsOfType<ClipDrawCommand>(current)[^1].CurrentRect).IsEqualTo(clip.Rect);
        await Assert.That(CommandsOfType<ClipDrawCommand>(original)[^1].CurrentRect).IsEqualTo(clip.Rect);
        await Assert.That(ScopeDepth(current)).IsEqualTo(0);
    }

    /// <summary>Backgrounds, selection and decoration strokes remain outside glyph effect scopes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GlyphEffectsLeaveBackgroundSelectionAndDecorationUntransformed()
    {
        const double Scale = 2;
        var run = new Run("A")
        {
            Background = Brushes.Blue,
            Foreground = Brushes.Green,
            TextDecorations = [new TextDecoration()],
            TextEffects = [new(new ScaleTransform(Scale, Scale), Brushes.Red, new RectangleGeometry(new(0, 0, FontSize, FontSize)), FirstTextStart, 1)],
        };
        var editor = Create(new(run));
        _ = editor.Focus();
        editor.Selection.Select(run.ContentStart, run.ContentEnd);
        var commands = Draw(editor);
        var rectangles = CommandsOfType<RectangleDrawCommand>(commands);
        var selectionColor = Color.Parse("#6E4682E6");
        await Assert.That(HasRectangleColor(rectangles, Colors.Blue)).IsTrue();
        await Assert.That(HasRectangleColor(rectangles, Colors.Green)).IsTrue();
        await Assert.That(HasRectangleColor(rectangles, selectionColor)).IsTrue();
        var effectActive = new Stack<bool>();
        foreach (var command in commands)
        {
            if (command is TransformDrawCommand transform)
            {
                effectActive.Push(transform.Transform is ScaleTransform || IsEffectActive(effectActive));
            }
            else if (command is ClipDrawCommand)
            {
                effectActive.Push(IsEffectActive(effectActive));
            }
            else if (command is PopDrawCommand)
            {
                _ = effectActive.Pop();
            }
            else if (command is RectangleDrawCommand or VisualDrawCommand)
            {
                await Assert.That(IsEffectActive(effectActive)).IsFalse();
            }
        }

        await Assert.That(ColorOf(Glyphs(commands)[0])).IsEqualTo(Colors.Red);
        await Assert.That(ScopeDepth(commands)).IsEqualTo(0);
    }

    /// <summary>An embedded inline owns no glyph effect scopes for its hosted visual.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmbeddedInlineEffectsDoNotTransformTheHostedVisual()
    {
        const double Scale = 2;
        var child = new Border { Width = FontSize, Height = FontSize, Background = Brushes.Green };
        var container = new InlineUIContainer(child)
        {
            TextEffects = [new(new ScaleTransform(Scale, Scale), Brushes.Red, new RectangleGeometry(new(0, 0, FontSize, FontSize)), 0, AllSymbols)],
        };
        var editor = Create(new(container));
        var commands = Draw(editor);
        await Assert.That(FindScaleTransformIndex(commands) >= 0).IsFalse();
        await Assert.That(Glyphs(commands).Length).IsEqualTo(0);
        await Assert.That(CommandsOfType<VisualDrawCommand>(commands).Count).IsEqualTo(1);
        await Assert.That(child.IsArrangeValid).IsTrue();
        await Assert.That(ScopeDepth(commands)).IsEqualTo(0);
    }

    /// <summary>Failures before and after effect push commits unwind every committed scope, including the viewport.</summary>
    /// <param name="point">The failure boundary.</param>
    /// <param name="beforePush">Whether to throw before committing the effect push.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(CallbackPoint.Transform, true)]
    [Arguments(CallbackPoint.Transform, false)]
    [Arguments(CallbackPoint.Clip, true)]
    [Arguments(CallbackPoint.Clip, false)]
    [Arguments(CallbackPoint.Glyph, false)]
    public async Task DrawingFailuresUnwindCommittedEffectAndViewportScopes(CallbackPoint point, bool beforePush)
    {
        var editor = CreateProbe();
        using var drawing = new EffectCallbackRecorder(point, static () => throw new InvalidOperationException("Fixture drawing failure."), beforePush);
        await Assert.That(() => editor.DrawDirect(drawing)).Throws<InvalidOperationException>();
        await Assert.That(Glyphs(drawing.Commands).Length).IsEqualTo(0);
        await Assert.That(ScopeDepth(drawing.Commands)).IsEqualTo(0);
        await Assert.That(drawing.Pop).Throws<InvalidOperationException>();
    }

    /// <summary>Mutations after an effect push cannot resume old chunks, and committed state still unwinds.</summary>
    /// <param name="point">The effect push boundary.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(CallbackPoint.Transform)]
    [Arguments(CallbackPoint.Clip)]
    public async Task PushMutationStopsOldGlyphsAndUnwindsAllScopes(CallbackPoint point)
    {
        var editor = CreateProbe();
        var run = (Run)((Paragraph)editor.Document.Blocks[0]).Inlines[0];
        using var drawing = new EffectCallbackRecorder(point, () => run.TextEffects.Clear());
        editor.DrawDirect(drawing);
        await Assert.That(Glyphs(drawing.Commands).Length).IsEqualTo(0);
        await Assert.That(ScopeDepth(drawing.Commands)).IsEqualTo(0);
        Layout(editor);
        var current = Glyphs(Draw(editor));
        await Assert.That(current.Length).IsEqualTo(1);
        await Assert.That(current[0].Text.Text).IsEqualTo("AB");
        await Assert.That(ColorOf(current[0])).IsEqualTo(Colors.Green);
    }

    /// <summary>An effect mutation during a glyph publication prevents later stale chunks from drawing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GlyphMutationStopsLaterChunksAndPreservesCapturedForeground()
    {
        var editor = CreateProbe();
        var run = (Run)((Paragraph)editor.Document.Blocks[0]).Inlines[0];
        using var drawing = new EffectCallbackRecorder(CallbackPoint.Glyph, () => run.TextEffects[0].Foreground = Brushes.Blue);
        editor.DrawDirect(drawing);
        var glyphs = Glyphs(drawing.Commands);
        await Assert.That(glyphs.Length).IsEqualTo(1);
        await Assert.That(glyphs[0].Text.Text).IsEqualTo("A");
        await Assert.That(ColorOf(glyphs[0])).IsEqualTo(Colors.Red);
        await Assert.That(ScopeDepth(drawing.Commands)).IsEqualTo(0);
        Layout(editor);
        await Assert.That(ColorOf(Glyphs(Draw(editor))[0])).IsEqualTo(Colors.Blue);
    }

    /// <summary>Nested layout and direct drawing may publish new content while the outer draw only unwinds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantLayoutAndDrawingCannotResumeTheOldChunkSequence()
    {
        var editor = CreateProbe();
        var run = (Run)((Paragraph)editor.Document.Blocks[0]).Inlines[0];
        IReadOnlyList<DrawCommand>? nestedCommands = null;
        using var drawing = new EffectCallbackRecorder(CallbackPoint.Glyph, () =>
        {
            run.Text = "Z";
            run.TextEffects.Clear();
            Layout(editor);
            using var nested = new DrawingRecorder();
            editor.DrawDirect(nested);
            nestedCommands = [.. nested.Commands];
        });
        editor.DrawDirect(drawing);
        var outer = Glyphs(drawing.Commands);
        await Assert.That(outer.Length).IsEqualTo(1);
        await Assert.That(outer[0].Text.Text).IsEqualTo("A");
        await Assert.That(ScopeDepth(drawing.Commands)).IsEqualTo(0);
        await Assert.That(nestedCommands).IsNotNull();
        var current = Glyphs(nestedCommands!);
        await Assert.That(current.Length).IsEqualTo(1);
        await Assert.That(current[0].Text.Text).IsEqualTo("Z");
        await Assert.That(ScopeDepth(nestedCommands!)).IsEqualTo(0);
    }

    /// <summary>Creates a direct render probe whose first character owns two effect resources.</summary>
    /// <returns>The arranged editor.</returns>
    private static EffectRenderProbe CreateProbe()
    {
        var run = new Run("AB")
        {
            TextEffects = [new(new TranslateTransform(TranslationX, TranslationY), Brushes.Red, new RectangleGeometry(new(0, 0, FontSize, FontSize)), FirstTextStart, 1)],
        };
        var editor = new EffectRenderProbe(new(new Paragraph(run)))
        {
            FontSize = FontSize,
            Foreground = Brushes.Green,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
        };
        Layout(editor);
        return editor;
    }

    /// <summary>Finds the probe's scale effect independently of outer line translations.</summary>
    /// <param name="commands">The captured drawing.</param>
    /// <returns>The effect transform command index, or minus one.</returns>
    private static int FindScaleTransformIndex(IReadOnlyList<DrawCommand> commands)
    {
        for (var index = 0; index < commands.Count; index++)
        {
            if (commands[index] is TransformDrawCommand { Transform: ScaleTransform })
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Finds an ordinary primitive with the requested captured foreground.</summary>
    /// <param name="rectangles">The captured rectangles.</param>
    /// <param name="expected">The requested color.</param>
    /// <returns>Whether a matching primitive exists.</returns>
    private static bool HasRectangleColor(IReadOnlyList<RectangleDrawCommand> rectangles, Color expected)
    {
        foreach (var rectangle in rectangles)
        {
            if (rectangle.Brush is SolidColorBrush brush && brush.Color == expected)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Reads the current glyph-effect scope state.</summary>
    /// <param name="states">The nested state stack.</param>
    /// <returns>Whether an effect scope is active.</returns>
    private static bool IsEffectActive(Stack<bool> states) => states.Count > 0 && states.Peek();

    /// <summary>Computes a recorded glyph's position through its active transform stack.</summary>
    /// <param name="commands">The drawing commands.</param>
    /// <param name="glyph">The glyph publication.</param>
    /// <returns>The transformed glyph origin.</returns>
    private static Point WorldOrigin(IReadOnlyList<DrawCommand> commands, FormattedTextDrawCommand glyph)
    {
        var transforms = new Stack<Transform?>();
        foreach (var command in commands)
        {
            if (ReferenceEquals(command, glyph))
            {
                var point = glyph.Origin;
                foreach (var transform in transforms)
                {
                    if (transform is not null)
                    {
                        point = transform.Value.Transform(point);
                    }
                }

                return point;
            }

            if (command is TransformDrawCommand transformCommand)
            {
                transforms.Push(transformCommand.Transform);
            }
            else if (command is ClipDrawCommand)
            {
                transforms.Push(null);
            }
            else if (command is PopDrawCommand)
            {
                _ = transforms.Pop();
            }
        }

        throw new InvalidOperationException("Glyph was absent from the recorded commands.");
    }

    /// <summary>Checks state balance before disposal can automatically pop recorder state.</summary>
    /// <param name="commands">The captured commands.</param>
    /// <returns>The final scope depth, or a negative depth after an unmatched pop.</returns>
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

    /// <summary>Exposes the production callback of the view without retained replay.</summary>
    /// <param name="document">The edited document.</param>
    private sealed class EffectRenderProbe(FlowDocument document) : RichTextBox(document)
    {
        /// <summary>Draws the view directly through the production method; the method is internal, so it is bound as an open delegate.</summary>
        private static readonly Action<RichTextBox, DrawingContext> ViewRenderer = (Action<RichTextBox, DrawingContext>)Delegate.CreateDelegate(
            typeof(Action<RichTextBox, DrawingContext>),
            typeof(RichTextBox).GetMethod("DrawView", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!);

        /// <summary>Draws directly through the production method.</summary>
        /// <param name="drawing">The observing context.</param>
        internal void DrawDirect(DrawingContext drawing) => ViewRenderer(this, drawing);
    }

    /// <summary>Observes the selected effect resource or its following glyph publication.</summary>
    /// <param name="point">The selected boundary.</param>
    /// <param name="callback">The mutation or failure.</param>
    /// <param name="beforePush">Whether to invoke before committing the selected push.</param>
    private sealed class EffectCallbackRecorder(CallbackPoint point, Action callback, bool beforePush = false) : DrawingRecorder
    {
        /// <summary>Prevents structural recorder calls from being mistaken for glyph draws.</summary>
        private bool _structural;

        /// <summary>Identifies entry into the probe's effect resources.</summary>
        private bool _effectActive;

        /// <summary>Prevents repeated callback invocation.</summary>
        private bool _invoked;

        /// <inheritdoc/>
        public override void PushTransform(Transform? transform)
        {
            var isEffect = transform is TranslateTransform { X: TranslationX, Y: TranslationY };
            InScope(CallbackPoint.Transform, isEffect, () => base.PushTransform(transform));
            _effectActive |= isEffect;
        }

        /// <inheritdoc/>
        public override void PushClip(Geometry clipGeometry) => InScope(CallbackPoint.Clip, _effectActive, () => base.PushClip(clipGeometry));

        /// <inheritdoc/>
        public override void Pop() => InScope(CallbackPoint.Transform, false, base.Pop);

        /// <inheritdoc/>
        protected override void VerifyApiNonstructuralChange()
        {
            base.VerifyApiNonstructuralChange();
            if (_structural || !_effectActive)
            {
                return;
            }

            Invoke(CallbackPoint.Glyph);
        }

        /// <summary>Observes a push while allowing independent pop operations.</summary>
        /// <param name="operationPoint">The current structural boundary.</param>
        /// <param name="observe">Whether this resource belongs to the probe's effect.</param>
        /// <param name="operation">The recorder operation.</param>
        private void InScope(CallbackPoint operationPoint, bool observe, Action operation)
        {
            _structural = true;
            try
            {
                if (observe && beforePush)
                {
                    Invoke(operationPoint);
                }

                operation();
                if (observe && !beforePush)
                {
                    Invoke(operationPoint);
                }
            }
            finally
            {
                _structural = false;
            }
        }

        /// <summary>Invokes the selected callback once.</summary>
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

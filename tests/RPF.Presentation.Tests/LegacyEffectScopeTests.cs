// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Effects;

namespace RPF.Presentation.Tests;

/// <summary>Checks the retained contract of the retired bitmap effect pipeline.</summary>
public sealed class LegacyEffectScopeTests
{
    /// <summary>The canonical obsolete diagnostic.</summary>
    private const string ObsoleteMessage = "BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.";

    /// <summary>The ink dimensions.</summary>
    private const int Size = 10;

    /// <summary>The two pushes and their matching pops.</summary>
    private const int BalancedCommandCount = 4;

    /// <summary>The unaltered ink rectangle.</summary>
    private static readonly Rect Rectangle = new(0, 0, Size, Size);

    /// <summary>The canonical obsolete API has a single abstract slot and exact parameter names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CanonicalSignatureAndObsoleteMetadata()
    {
        var method = typeof(DrawingContext).GetMethod("PushEffect", [typeof(BitmapEffect), typeof(BitmapEffectInput)])!;
        var obsolete = method.GetCustomAttribute<ObsoleteAttribute>()!;
        var parameters = method.GetParameters();
        await Assert.That(method.IsAbstract && method.IsVirtual && method.ReturnType == typeof(void)).IsTrue();
        await Assert.That(parameters[0].Name).IsEqualTo("effect");
        await Assert.That(parameters[1].Name).IsEqualTo("effectInput");
        await Assert.That(obsolete.Message).IsEqualTo(ObsoleteMessage);
        await Assert.That(obsolete.IsError).IsFalse();
    }

    /// <summary>Each null push creates a distinct input and participates in ordinary stack balancing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullScopesNormalizeOnceAndBalance()
    {
        var recorder = new DrawingRecorder();
        PushLegacy(recorder, null, null);
        PushLegacy(recorder, null, null);
        recorder.Pop();
        recorder.Close();
        var first = (EffectDrawCommand)recorder.Commands[0];
        var second = (EffectDrawCommand)recorder.Commands[1];
        await Assert.That(recorder.Commands.Count).IsEqualTo(BalancedCommandCount);
        await Assert.That(first.Effect).IsNull();
        await Assert.That(ReferenceEquals(first.EffectInput, second.EffectInput)).IsFalse();
        await Assert.That(first.EffectInput.Input).IsSameReferenceAs(BitmapEffectInput.ContextInputSource);
        await Assert.That(recorder.Commands[BalancedCommandCount - 1] is PopDrawCommand).IsTrue();
        await Assert.That(Capture(() => PushLegacy(recorder, null, null)) is ObjectDisposedException).IsTrue();
    }

    /// <summary>Retained query trees share input identity while clips, transforms and hits stay unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QueryPreservesInputAndIdentityScope()
    {
        var input = new BitmapEffectInput { AreaToApplyEffect = Rect.Empty };
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.PushTransform(new TranslateTransform(Rectangle.Width, 0));
            PushLegacy(context, null, input);
            context.DrawRectangle(Brushes.Red, null, Rectangle);
            context.Pop();
            context.Pop();
        }

        var scope = (DrawingGroup)((DrawingGroup)visual.Drawing.Children[0]).Children[0];
        var expected = new Rect(Rectangle.Width, 0, Rectangle.Width, Rectangle.Height);
        await Assert.That(scope.BitmapEffectInput).IsSameReferenceAs(input);
        await Assert.That(scope.BitmapEffect).IsNull();
        await Assert.That(visual.ContentBounds).IsEqualTo(expected);
        await Assert.That(VisualTreeHelper.HitTest(visual, new(Rectangle.Width + 1, 1))?.VisualHit).IsSameReferenceAs(visual);
        await Assert.That(VisualTreeHelper.HitTest(visual, new(1, 1))).IsNull();
    }

    /// <summary>Foreign inputs fail before recording and context access precedes closed-state checks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignResourcesAndContextAccessLeavePairingIntact()
    {
        BitmapEffectInput? foreign = null;
        var worker = new Thread(() => foreign = new());
        worker.Start();
        worker.Join();
        var recorder = new DrawingRecorder();
        var invalidInput = Capture(() => PushLegacy(recorder, null, foreign));
        var underflow = Capture(recorder.Pop);
        PushLegacy(recorder, null, null);
        recorder.Pop();
        recorder.Close();
        Exception? wrongThread = null;
        worker = new(() => wrongThread = Capture(() => PushLegacy(recorder, null, null)));
        worker.Start();
        worker.Join();
        await Assert.That(invalidInput is InvalidOperationException).IsTrue();
        await Assert.That(underflow is InvalidOperationException).IsTrue();
        await Assert.That(wrongThread is InvalidOperationException).IsTrue();
    }

    /// <summary>Retained inputs notify while owned and detach after drawing replacement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InputMutationAndRetirementPreserveInk()
    {
        BitmapEffectInput input = new();
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            PushLegacy(context, null, input);
            context.DrawRectangle(Brushes.Red, null, Rectangle);
        }

        var invalidations = 0;
        visual.Invalidated += (_, _) => invalidations++;
        input.AreaToApplyEffect = Rectangle;
        var observed = invalidations;
        var retainedBounds = visual.ContentBounds;
        visual.RenderOpen().Close();
        invalidations = 0;
        input.AreaToApplyEffect = Rect.Empty;
        var retired = invalidations;
        await Assert.That(observed).IsGreaterThan(0);
        await Assert.That(retainedBounds).IsEqualTo(Rectangle);
        await Assert.That(retired).IsEqualTo(0);
    }

    /// <summary>Calls only the explicitly obsolete compatibility API.</summary>
    /// <param name="context">The recording context.</param>
    /// <param name="effect">The optional effect.</param>
    /// <param name="input">The optional input.</param>
    private static void PushLegacy(DrawingContext context, BitmapEffect? effect, BitmapEffectInput? input)
    {
#pragma warning disable CS0618 // Exercise the canonical obsolete compatibility API.
        context.PushEffect(effect, input);
#pragma warning restore CS0618
    }

    /// <summary>Captures synchronous dispatcher failures.</summary>
    /// <param name="operation">The operation to invoke.</param>
    /// <returns>The observed exception.</returns>
    private static Exception? Capture(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}

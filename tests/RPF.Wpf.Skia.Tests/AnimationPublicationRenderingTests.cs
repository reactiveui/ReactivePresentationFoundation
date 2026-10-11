// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks accepted animation composition reaches retained pixels without obsolete callbacks.</summary>
[NotInParallel]
public sealed class AnimationPublicationRenderingTests
{
    /// <summary>Defines an interior test surface with no boundary sampling.</summary>
    private const int SurfaceSize = 8;

    /// <summary>Identifies an interior opaque rectangle pixel.</summary>
    private const int InteriorPixel = 3;

    /// <summary>Defines the old animation opacity.</summary>
    private const double OldOpacity = .25D;

    /// <summary>Defines the accepted composed opacity.</summary>
    private const double NewOpacity = .8D;

    /// <summary>Defines the unchanged quarter-opacity pixel alpha.</summary>
    private const byte OldAlpha = 64;

    /// <summary>Defines the accepted composed pixel alpha.</summary>
    private const byte NewAlpha = 204;

    /// <summary>Defines a handoff outside the public enum range.</summary>
    private const HandoffBehavior InvalidHandoff = (HandoffBehavior)42;

    /// <summary>Arms one actual custom-animation callback after initial attachment.</summary>
    private static Action? _valueHook;

    /// <summary>Accepted matching composition must repaint; a rejected handoff must preserve the old paint.</summary>
    /// <param name="reject">Whether nested handoff validation rejects the request.</param>
    /// <returns>The asynchronous assertions after all owner-thread rendering and cleanup.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RetainedOpacityConsumesNestedComposition(bool reject)
    {
        var brush = new SolidColorBrush(Colors.Red);
        var clock = Animation(OldOpacity).CreateClock();
        clock.Controller!.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        brush.ApplyAnimationClock(Brush.OpacityProperty, clock);
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawRectangle(brush, null, new(0, 0, SurfaceSize, SurfaceSize));
        }

        var rejected = false;
        SetValueHook(() => rejected = Compose(brush, reject));
        string? outerError = null;
        double cached;
        double fresh;
        SKColor pixel;
        try
        {
            try
            {
                clock.Controller.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
                brush.CoerceValue(Brush.OpacityProperty);
            }
            catch (InvalidOperationException exception)
            {
                outerError = exception.Message;
            }

            cached = brush.Opacity;
            brush.CoerceValue(Brush.OpacityProperty);
            fresh = brush.Opacity;
            using var bitmap = new SKBitmap(SurfaceSize, SurfaceSize);
            using var canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColors.Transparent);
            new SkiaVisualRenderer().Render(visual, canvas);
            pixel = bitmap.GetPixel(InteriorPixel, InteriorPixel);
        }
        finally
        {
            SetValueHook(null);
            brush.BeginAnimation(Brush.OpacityProperty, null);
        }

        var observation = new { reject, rejected, cached, fresh, alpha = pixel.Alpha, red = pixel.Red, outerError, nativeWpfExecuted = false };
        await TestContext.Current!.OutputWriter.WriteLineAsync(System.Text.Json.JsonSerializer.Serialize(observation));
        await Assert.That(outerError).IsNull();
        await Assert.That(cached).IsEqualTo(reject ? OldOpacity : NewOpacity);
        await Assert.That(fresh).IsEqualTo(reject ? OldOpacity : NewOpacity);
        await Assert.That(pixel.Alpha).IsEqualTo(reject ? OldAlpha : NewAlpha);
        await Assert.That(pixel.Red).IsEqualTo(byte.MaxValue);
        await Assert.That(rejected).IsEqualTo(reject);
    }

    /// <summary>Arms or clears the isolated custom-value callback.</summary>
    /// <param name="hook">The callback, or null for cleanup.</param>
    private static void SetValueHook(Action? hook) => _valueHook = hook;

    /// <summary>Attempts the nested public handoff and records only its expected rejection.</summary>
    /// <param name="brush">The actual retained paint resource.</param>
    /// <param name="reject">Whether to request an invalid handoff.</param>
    /// <returns>Whether handoff validation rejected the request.</returns>
    private static bool Compose(SolidColorBrush brush, bool reject)
    {
        try
        {
            var clock = Animation(NewOpacity).CreateClock();
            clock.Controller!.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
            brush.ApplyAnimationClock(Brush.OpacityProperty, clock, reject ? InvalidHandoff : HandoffBehavior.Compose);
            return false;
        }
        catch (ArgumentOutOfRangeException) when (reject)
        {
            return true;
        }
    }

    /// <summary>Creates a custom typed animation using genuine public extension points.</summary>
    /// <param name="opacity">The output to clone into the clock.</param>
    /// <returns>The animation description.</returns>
    private static BrushAnimation Animation(double opacity) => new() { Output = opacity, Duration = TimeSpan.FromSeconds(1) };

    /// <summary>Returns one immutable opacity through DoubleAnimationBase.GetCurrentValueCore.</summary>
    private sealed class BrushAnimation : DoubleAnimationBase
    {
        /// <summary>Identifies the cloned opacity output.</summary>
        private static readonly DependencyProperty OutputProperty = DependencyProperty.Register("AnimationRenderingOutput", typeof(double), typeof(BrushAnimation), new(OldOpacity));

        /// <summary>Gets or sets the cloned opacity.</summary>
        internal double Output { get => (double)GetValue(OutputProperty); set => SetValue(OutputProperty, value); }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new BrushAnimation();

        /// <inheritdoc/>
        protected override double GetCurrentValueCore(double defaultOriginValue, double defaultDestinationValue, AnimationClock animationClock)
        {
            var hook = _valueHook;
            _valueHook = null;
            hook?.Invoke();
            return Output;
        }
    }
}

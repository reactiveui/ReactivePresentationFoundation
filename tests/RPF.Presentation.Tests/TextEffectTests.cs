// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks text effect range validation and resource lifecycle.</summary>
public sealed class TextEffectTests
{
    /// <summary>A valid text range start.</summary>
    private const int Start = 3;

    /// <summary>A valid text range count.</summary>
    private const int Count = 5;

    /// <summary>An invalid text position or count.</summary>
    private const int Negative = -1;

    /// <summary>The geometry extent and translation used by resource checks.</summary>
    private const double Extent = 10;

    /// <summary>Checks defaults and nullable resource assignment through dependency properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsAndNullResourcesMatchWpf()
    {
        var effect = new TextEffect();
        await Assert.That(effect.Transform).IsNull();
        await Assert.That(effect.Foreground).IsNull();
        await Assert.That(effect.Clip).IsNull();
        await Assert.That(effect.PositionStart).IsEqualTo(0);
        await Assert.That(effect.PositionCount).IsEqualTo(0);
        var transform = new TranslateTransform();
        var brush = new SolidColorBrush(Colors.Red);
        var clip = new RectangleGeometry(new Rect(0, 0, Extent, Extent));
        effect.SetValue(TextEffect.TransformProperty, transform);
        effect.SetValue(TextEffect.ForegroundProperty, brush);
        effect.SetValue(TextEffect.ClipProperty, clip);
        await Assert.That(effect.Transform).IsSameReferenceAs(transform);
        await Assert.That(effect.Foreground).IsSameReferenceAs(brush);
        await Assert.That(effect.Clip).IsSameReferenceAs(clip);
        effect.Transform = null;
        effect.Foreground = null;
        effect.Clip = null;
        await Assert.That(effect.GetValue(TextEffect.TransformProperty)).IsNull();
        await Assert.That(effect.GetValue(TextEffect.ForegroundProperty)).IsNull();
        await Assert.That(effect.GetValue(TextEffect.ClipProperty)).IsNull();
    }

    /// <summary>Checks constructor argument order and independent nonnegative range limits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RangeValidationRejectsNegativeValuesWithoutClamping()
    {
        var effect = new TextEffect(transform: null, foreground: null, clip: null, positionStart: Start, positionCount: Count);
        await Assert.That(effect.PositionStart).IsEqualTo(Start);
        await Assert.That(effect.PositionCount).IsEqualTo(Count);
        await Assert.That(() => effect.PositionStart = Negative).Throws<ArgumentException>();
        await Assert.That(() => effect.PositionCount = Negative).Throws<ArgumentException>();
        await Assert.That(() => effect.SetValue(TextEffect.PositionStartProperty, Negative)).Throws<ArgumentException>();
        await Assert.That(() => effect.SetValue(TextEffect.PositionCountProperty, Negative)).Throws<ArgumentException>();
        await Assert.That(effect.PositionStart).IsEqualTo(Start);
        await Assert.That(effect.PositionCount).IsEqualTo(Count);
        await Assert.That(static () => new TextEffect(null, null, null, Negative, 0)).Throws<ArgumentException>();
        await Assert.That(static () => new TextEffect(null, null, null, 0, Negative)).Throws<ArgumentOutOfRangeException>();
        effect.PositionStart = int.MaxValue;
        effect.PositionCount = int.MaxValue;
        await Assert.That(effect.PositionStart).IsEqualTo(int.MaxValue);
        await Assert.That(effect.PositionCount).IsEqualTo(int.MaxValue);
        effect.ClearValue(TextEffect.PositionStartProperty);
        effect.ClearValue(TextEffect.PositionCountProperty);
        await Assert.That(effect.PositionStart).IsEqualTo(0);
        await Assert.That(effect.PositionCount).IsEqualTo(0);
    }

    /// <summary>Checks child freezing, typed clones, and independent mutable child copies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FreezeAndCloneIncludeAllResourceChildren()
    {
        var transform = new TranslateTransform(Extent, 0);
        var brush = new SolidColorBrush(Colors.Red);
        var clip = new RectangleGeometry(new Rect(0, 0, Extent, Extent));
        var effect = new TextEffect(transform, brush, clip, Start, Count);
        await Assert.That(effect.CanFreeze).IsTrue();
        effect.Freeze();
        await Assert.That(transform.IsFrozen).IsTrue();
        await Assert.That(brush.IsFrozen).IsTrue();
        await Assert.That(clip.IsFrozen).IsTrue();
        await Assert.That(() => effect.PositionStart = 0).Throws<InvalidOperationException>();
        await Assert.That(() => transform.X = 0).Throws<InvalidOperationException>();
        foreach (var copy in new[] { effect.Clone(), effect.CloneCurrentValue() })
        {
            await Assert.That(copy.IsFrozen).IsFalse();
            await Assert.That(copy.PositionStart).IsEqualTo(Start);
            await Assert.That(copy.PositionCount).IsEqualTo(Count);
            await Assert.That(copy.Transform!.IsFrozen).IsFalse();
            await Assert.That(copy.Foreground!.IsFrozen).IsFalse();
            await Assert.That(copy.Clip!.IsFrozen).IsFalse();
            ((TranslateTransform)copy.Transform!).X = 0;
            ((SolidColorBrush)copy.Foreground!).Color = Colors.Blue;
            ((RectangleGeometry)copy.Clip!).Rect = Rect.Empty;
        }

        await Assert.That(transform.X).IsEqualTo(Extent);
        await Assert.That(brush.Color).IsEqualTo(Colors.Red);
        await Assert.That(clip.Rect).IsEqualTo(new(0, 0, Extent, Extent));
    }
}

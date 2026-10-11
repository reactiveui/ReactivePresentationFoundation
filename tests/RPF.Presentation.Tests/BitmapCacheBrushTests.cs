// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks bitmap cache brush dependency properties and resource graph behavior.</summary>
public sealed class BitmapCacheBrushTests
{
    /// <summary>A nondefault cache scale.</summary>
    private const double CustomScale = 2;

    /// <summary>A disallowed brush opacity.</summary>
    private const double CustomOpacity = 0.5;

    /// <summary>Defaults and direct dependency-property access match WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsAndDirectDependencyProperties()
    {
        var brush = new BitmapCacheBrush();
        await Assert.That(brush.Target).IsNull();
        await Assert.That(brush.BitmapCache).IsNull();
        await Assert.That(brush.AutoLayoutContent).IsTrue();
        await Assert.That(brush.Opacity).IsEqualTo(1.0);
        await Assert.That(brush.Transform).IsNull();
        await Assert.That(brush.RelativeTransform).IsNull();
        var target = new DrawingVisual();
        var cache = new BitmapCache(CustomScale);
        brush.SetValue(BitmapCacheBrush.TargetProperty, target);
        brush.SetValue(BitmapCacheBrush.BitmapCacheProperty, cache);
        brush.SetValue(BitmapCacheBrush.AutoLayoutContentProperty, false);
        await Assert.That(ReferenceEquals(brush.Target, target)).IsTrue();
        await Assert.That(ReferenceEquals(brush.BitmapCache, cache)).IsTrue();
        await Assert.That(brush.AutoLayoutContent).IsFalse();
        await Assert.That(() => brush.SetValue(BitmapCacheBrush.TargetProperty, cache)).Throws<ArgumentException>();
        await Assert.That(() => brush.SetValue(BitmapCacheBrush.BitmapCacheProperty, target)).Throws<ArgumentException>();
        brush.ClearValue(BitmapCacheBrush.TargetProperty);
        brush.ClearValue(BitmapCacheBrush.BitmapCacheProperty);
        brush.ClearValue(BitmapCacheBrush.AutoLayoutContentProperty);
        await Assert.That(brush.Target).IsNull();
        await Assert.That(brush.BitmapCache).IsNull();
        await Assert.That(brush.AutoLayoutContent).IsTrue();
    }

    /// <summary>Inherited brush properties enforce the canonical fixed values through either API.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InheritedBrushPropertiesAreRestricted()
    {
        var brush = new BitmapCacheBrush();
        await Assert.That(() => brush.Opacity = CustomOpacity).Throws<InvalidOperationException>();
        await Assert.That(() => brush.Opacity = Math.BitDecrement(1.0)).Throws<InvalidOperationException>();
        await Assert.That(() => brush.SetValue(Brush.OpacityProperty, CustomOpacity)).Throws<InvalidOperationException>();
        await Assert.That(() => brush.Transform = Transform.Identity).Throws<InvalidOperationException>();
        await Assert.That(() => brush.SetValue(Brush.RelativeTransformProperty, Transform.Identity)).Throws<InvalidOperationException>();
        brush.Opacity = 1;
        brush.Transform = null;
        brush.RelativeTransform = null;
        await Assert.That(brush.Opacity).IsEqualTo(1.0);
        await Assert.That(brush.Transform).IsNull();
        await Assert.That(brush.RelativeTransform).IsNull();
    }

    /// <summary>Copies retain visuals, independently clone cache children, and remain mutable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypedClonesCopyCacheAndRetainTarget()
    {
        var target = new DrawingVisual();
        var cache = new BitmapCache(CustomScale) { EnableClearType = true };
        var brush = new BitmapCacheBrush(target) { BitmapCache = cache, AutoLayoutContent = false };
        foreach (var copy in new[] { brush.Clone(), brush.CloneCurrentValue() })
        {
            await Assert.That(ReferenceEquals(copy, brush)).IsFalse();
            await Assert.That(ReferenceEquals(copy.Target, target)).IsTrue();
            await Assert.That(ReferenceEquals(copy.BitmapCache, cache)).IsFalse();
            await Assert.That(copy.BitmapCache!.RenderAtScale).IsEqualTo(CustomScale);
            await Assert.That(copy.BitmapCache.EnableClearType).IsTrue();
            await Assert.That(copy.AutoLayoutContent).IsFalse();
            await Assert.That(copy.IsFrozen).IsFalse();
            copy.BitmapCache.RenderAtScale = 1;
            await Assert.That(cache.RenderAtScale).IsEqualTo(CustomScale);
        }

        await Assert.That(new BitmapCacheBrush(null).Target).IsNull();
    }

    /// <summary>A visual prevents freezing; removing it permits recursive cache freezing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FreezeTraversesTheExistingResourceGraph()
    {
        var cache = new BitmapCache(CustomScale);
        var brush = new BitmapCacheBrush(new DrawingVisual()) { BitmapCache = cache };
        await Assert.That(brush.CanFreeze).IsFalse();
        await Assert.That(() => brush.Freeze()).Throws<InvalidOperationException>();
        await Assert.That(cache.IsFrozen).IsFalse();
        brush.Target = null;
        await Assert.That(brush.CanFreeze).IsTrue();
        brush.Freeze();
        await Assert.That(brush.IsFrozen).IsTrue();
        await Assert.That(cache.IsFrozen).IsTrue();
        await Assert.That(() => brush.AutoLayoutContent = false).Throws<InvalidOperationException>();
        foreach (var copy in new[] { brush.Clone(), brush.CloneCurrentValue() })
        {
            await Assert.That(copy.IsFrozen).IsFalse();
            await Assert.That(copy.BitmapCache!.IsFrozen).IsFalse();
            await Assert.That(ReferenceEquals(copy.BitmapCache, cache)).IsFalse();
        }
    }

    /// <summary>Cache ownership forwards child changes and detaches replaced children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CacheChildChangesFollowCurrentOwnership()
    {
        var original = new BitmapCache();
        var replacement = new BitmapCache();
        var brush = new BitmapCacheBrush { BitmapCache = original };
        var changes = new List<EventArgs>();
        brush.Changed += (_, args) => changes.Add(args);
        original.RenderAtScale = CustomScale;
        await Assert.That(changes.Count).IsEqualTo(1);
        brush.BitmapCache = replacement;
        changes.Clear();
        original.EnableClearType = true;
        await Assert.That(changes.Count).IsEqualTo(0);
        replacement.EnableClearType = true;
        await Assert.That(changes.Count).IsEqualTo(1);
    }
}

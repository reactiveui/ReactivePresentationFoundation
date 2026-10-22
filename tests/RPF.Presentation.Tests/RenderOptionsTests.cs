// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;

namespace RPF.Presentation.Tests;

/// <summary>Checks rendering preference storage and canonical validation.</summary>
public sealed class RenderOptionsTests
{
    /// <summary>All options have canonical UI defaults and independent attached storage.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsAndAttachedStorage()
    {
        const double defaultMinimumThreshold = 0.707;
        const double defaultMaximumThreshold = 1.414;
        var first = new DependencyObject();
        var second = new DependencyObject();
        var cases = new (DependencyProperty Property, object Default, object Value)[]
        {
            (RenderOptions.EdgeModeProperty, EdgeMode.Unspecified, EdgeMode.Aliased),
            (RenderOptions.BitmapScalingModeProperty, BitmapScalingMode.Unspecified, BitmapScalingMode.NearestNeighbor),
            (RenderOptions.ClearTypeHintProperty, ClearTypeHint.Auto, ClearTypeHint.Enabled),
            (RenderOptions.CachingHintProperty, CachingHint.Unspecified, CachingHint.Cache),
            (RenderOptions.CacheInvalidationThresholdMinimumProperty, defaultMinimumThreshold, -1.0),
            (RenderOptions.CacheInvalidationThresholdMaximumProperty, defaultMaximumThreshold, 0.0),
        };
        foreach (var (property, defaultValue, value) in cases)
        {
            await Assert.That(property.OwnerType).IsEqualTo(typeof(RenderOptions));
            await Assert.That(property.DefaultMetadata.GetType()).IsEqualTo(typeof(UIPropertyMetadata));
            await Assert.That(property.DefaultMetadata.DefaultValue).IsEqualTo(defaultValue);
            var getter = typeof(RenderOptions).GetMethod($"Get{property.Name}")!;
            var setter = typeof(RenderOptions).GetMethod($"Set{property.Name}")!;
            await Assert.That(getter.GetParameters()[0].Name).IsEqualTo("target");
            await Assert.That(setter.GetParameters()[0].Name).IsEqualTo("target");
            await Assert.That(getter.Invoke(null, [first])).IsEqualTo(defaultValue);
            _ = setter.Invoke(null, [first, value]);
            await Assert.That(first.GetValue(property)).IsEqualTo(value);
            await Assert.That(getter.Invoke(null, [first])).IsEqualTo(value);
            await Assert.That(second.GetValue(property)).IsEqualTo(defaultValue);
            first.ClearValue(property);
            await Assert.That(getter.Invoke(null, [first])).IsEqualTo(defaultValue);
        }
    }

    /// <summary>Undefined enums are rejected through both accessor and raw dependency property paths.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumValidation()
    {
        var target = new DependencyObject();
        var properties = new[]
        {
            RenderOptions.EdgeModeProperty,
            RenderOptions.BitmapScalingModeProperty,
            RenderOptions.ClearTypeHintProperty,
            RenderOptions.CachingHintProperty,
        };
        foreach (var property in properties)
        {
            foreach (var value in Enum.GetValues(property.PropertyType))
            {
                await Assert.That(property.IsValidValue(value)).IsTrue();
            }

            foreach (var invalid in new[] { -1, int.MaxValue })
            {
                var value = Enum.ToObject(property.PropertyType, invalid);
                await Assert.That(property.IsValidValue(value)).IsFalse();
                await Assert.That(() => target.SetValue(property, value)).Throws<ArgumentException>();
            }
        }

        await Assert.That(() => RenderOptions.SetEdgeMode(target, (EdgeMode)(-1))).Throws<ArgumentException>();
        await Assert.That(() => RenderOptions.SetBitmapScalingMode(target, (BitmapScalingMode)(-1))).Throws<ArgumentException>();
        await Assert.That(() => RenderOptions.SetClearTypeHint(target, (ClearTypeHint)(-1))).Throws<ArgumentException>();
        await Assert.That(() => RenderOptions.SetCachingHint(target, (CachingHint)(-1))).Throws<ArgumentException>();
    }

    /// <summary>Thresholds accept every double, without artificial ordering or finite-value validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThresholdsAcceptEveryDouble()
    {
        var target = new DependencyObject();
        foreach (var value in new[] { -1.0, 0.0, double.NaN, double.PositiveInfinity, double.NegativeInfinity, double.MaxValue })
        {
            RenderOptions.SetCacheInvalidationThresholdMinimum(target, value);
            RenderOptions.SetCacheInvalidationThresholdMaximum(target, value);
            await Assert.That(BitConverter.DoubleToInt64Bits(RenderOptions.GetCacheInvalidationThresholdMinimum(target))).IsEqualTo(BitConverter.DoubleToInt64Bits(value));
            await Assert.That(BitConverter.DoubleToInt64Bits(RenderOptions.GetCacheInvalidationThresholdMaximum(target))).IsEqualTo(BitConverter.DoubleToInt64Bits(value));
        }
    }

    /// <summary>Every accessor rejects a null target before accessing the property store.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullTargets()
    {
        await Assert.That(static () => RenderOptions.GetEdgeMode(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => RenderOptions.SetEdgeMode(null!, EdgeMode.Unspecified)).Throws<ArgumentNullException>();
        await Assert.That(static () => RenderOptions.GetBitmapScalingMode(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => RenderOptions.SetBitmapScalingMode(null!, BitmapScalingMode.Unspecified)).Throws<ArgumentNullException>();
        await Assert.That(static () => RenderOptions.GetClearTypeHint(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => RenderOptions.SetClearTypeHint(null!, ClearTypeHint.Auto)).Throws<ArgumentNullException>();
        await Assert.That(static () => RenderOptions.GetCachingHint(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => RenderOptions.SetCachingHint(null!, CachingHint.Unspecified)).Throws<ArgumentNullException>();
        await Assert.That(static () => RenderOptions.GetCacheInvalidationThresholdMinimum(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => RenderOptions.SetCacheInvalidationThresholdMinimum(null!, 0)).Throws<ArgumentNullException>();
        await Assert.That(static () => RenderOptions.GetCacheInvalidationThresholdMaximum(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => RenderOptions.SetCacheInvalidationThresholdMaximum(null!, 0)).Throws<ArgumentNullException>();
    }

    /// <summary>Process preference is retained, and an invalid assignment preserves the previous value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProcessPreferenceRetention()
    {
        var original = RenderOptions.ProcessRenderMode;
        try
        {
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
            await Assert.That(RenderOptions.ProcessRenderMode).IsEqualTo(RenderMode.SoftwareOnly);
            await Assert.That(static () => RenderOptions.ProcessRenderMode = (RenderMode)(-1)).Throws<InvalidEnumArgumentException>();
            await Assert.That(RenderOptions.ProcessRenderMode).IsEqualTo(RenderMode.SoftwareOnly);
            RenderOptions.ProcessRenderMode = RenderMode.Default;
            await Assert.That(RenderOptions.ProcessRenderMode).IsEqualTo(RenderMode.Default);
        }
        finally
        {
            RenderOptions.ProcessRenderMode = original;
        }
    }
}

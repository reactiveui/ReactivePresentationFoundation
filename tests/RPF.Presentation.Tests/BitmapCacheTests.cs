// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Media.Animation;
using System.Windows.Media.Converters;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF bitmap cache managed values and deliberately limited scalar markup.</summary>
public sealed class BitmapCacheTests
{
    /// <summary>A nondefault cache rendering scale.</summary>
    private const double CustomScale = 2;

    /// <summary>Defaults and independent clone values survive freezing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsFreezeAndTypedClones()
    {
        var cache = new BitmapCache();
        await Assert.That(cache.RenderAtScale).IsEqualTo(1.0);
        await Assert.That(cache.EnableClearType).IsFalse();
        await Assert.That(cache.SnapsToDevicePixels).IsFalse();
        cache.RenderAtScale = CustomScale;
        cache.EnableClearType = true;
        cache.SnapsToDevicePixels = true;
        cache.Freeze();
        await Assert.That(cache.IsFrozen).IsTrue();
        await Assert.That(() => cache.RenderAtScale = 1).Throws<InvalidOperationException>();
        foreach (var clone in new[] { cache.Clone(), cache.CloneCurrentValue(), ((CacheMode)cache).Clone(), ((CacheMode)cache).CloneCurrentValue() })
        {
            var bitmap = (BitmapCache)clone;
            await Assert.That(ReferenceEquals(bitmap, cache)).IsFalse();
            await Assert.That(bitmap.IsFrozen).IsFalse();
            await Assert.That(bitmap.RenderAtScale).IsEqualTo(CustomScale);
            await Assert.That(bitmap.EnableClearType).IsTrue();
            await Assert.That(bitmap.SnapsToDevicePixels).IsTrue();
            bitmap.RenderAtScale = 0;
            await Assert.That(cache.RenderAtScale).IsEqualTo(CustomScale);
        }
    }

    /// <summary>WPF registers no rendering scale validation callback, including for nonfinite values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RenderingScaleAcceptsEveryDouble()
    {
        foreach (var scale in new[] { 0.0, -1.0, double.NaN, double.NegativeInfinity, double.PositiveInfinity, double.MaxValue })
        {
            var cache = new BitmapCache(scale);
            await Assert.That(BitConverter.DoubleToInt64Bits(cache.RenderAtScale)).IsEqualTo(BitConverter.DoubleToInt64Bits(scale));
            await Assert.That(BitmapCache.RenderAtScaleProperty.IsValidValue(scale)).IsTrue();
            cache.SetValue(BitmapCache.RenderAtScaleProperty, scale);
            await Assert.That(BitConverter.DoubleToInt64Bits(cache.Clone().RenderAtScale)).IsEqualTo(BitConverter.DoubleToInt64Bits(scale));
        }

        await Assert.That(BitmapCache.RenderAtScaleProperty.IsValidValue("1")).IsFalse();
        await Assert.That(static () => new BitmapCache().SetValue(BitmapCache.RenderAtScaleProperty, "1")).Throws<ArgumentException>();
    }

    /// <summary>Animation storage prevents freezing and clone copies discard animation storage.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnimationAndCloningUseAnimatableContract()
    {
        var cache = new BitmapCache(CustomScale);
        cache.BeginAnimation(BitmapCache.RenderAtScaleProperty, new DoubleAnimation { From = CustomScale, To = CustomScale });
        await Assert.That(cache.HasAnimatedProperties).IsTrue();
        await Assert.That(cache.CanFreeze).IsFalse();
        await Assert.That(cache.Clone().HasAnimatedProperties).IsFalse();
        await Assert.That(cache.CloneCurrentValue().HasAnimatedProperties).IsFalse();
        await Assert.That(new CacheModeValueSerializer().CanConvertToString(cache, null!)).IsFalse();
        cache.BeginAnimation(BitmapCache.RenderAtScaleProperty, null);
        await Assert.That(cache.CanFreeze).IsTrue();
    }

    /// <summary>Only the exact case-sensitive token parses, independently of culture.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExactTokenAndCultureContract()
    {
        var converter = new CacheModeConverter();
        var serializer = new CacheModeValueSerializer();
        foreach (var culture in new[] { CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("tr-TR") })
        {
            var cache = (BitmapCache)converter.ConvertFrom(null!, culture, "BitmapCache");
            await Assert.That(cache.RenderAtScale).IsEqualTo(1.0);
            await Assert.That(converter.ConvertTo(null!, culture, cache, typeof(string))).IsEqualTo("System.Windows.Media.BitmapCache");
        }

        foreach (var token in new[] { string.Empty, " ", " BitmapCache", "BitmapCache ", "bitmapcache", "System.Windows.Media.BitmapCache" })
        {
            await Assert.That(() => converter.ConvertFrom(null!, null!, token)).Throws<FormatException>();
            await Assert.That(() => serializer.ConvertFromString(token, null!)).Throws<FormatException>();
        }

        await Assert.That(serializer.ConvertFromString("BitmapCache", null!) is BitmapCache).IsTrue();
        await Assert.That(() => converter.ConvertFrom(null!, null!, null!)).Throws<NotSupportedException>();
        await Assert.That(() => serializer.ConvertFromString(null!, null!)).Throws<NotSupportedException>();
    }

    /// <summary>Canonical attributes select the concrete converter and value serializer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttributeDiscoveryAndSerializationLimits()
    {
        var converter = TypeDescriptor.GetConverter(typeof(BitmapCache));
        await Assert.That(converter.GetType()).IsEqualTo(typeof(CacheModeConverter));
        await Assert.That(System.Windows.Markup.ValueSerializer.GetSerializerFor(typeof(BitmapCache))?.GetType()).IsEqualTo(typeof(CacheModeValueSerializer));
        var cache = new BitmapCache();
        var serializer = new CacheModeValueSerializer();
        await Assert.That(serializer.CanConvertFromString(null!, null!)).IsTrue();
        await Assert.That(serializer.CanConvertToString(cache, null!)).IsFalse();
        await Assert.That(serializer.CanConvertToString(null!, null!)).IsFalse();
        await Assert.That(() => serializer.ConvertToString(cache, null!)).Throws<NotSupportedException>();
        var text = (string)converter.ConvertTo(cache, typeof(string))!;
        await Assert.That(() => converter.ConvertFrom(text)).Throws<FormatException>();
    }

    /// <summary>Serialization context controls conversion support and validates only queried instances.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConverterContextContract()
    {
        var converter = new CacheModeConverter();
        var cache = new BitmapCache();
        await Assert.That(converter.CanConvertTo(null, typeof(string))).IsTrue();
        await Assert.That(converter.CanConvertTo(new CacheContext(null), typeof(string))).IsTrue();
        await Assert.That(converter.CanConvertTo(new CacheContext(cache), typeof(string))).IsFalse();
        await Assert.That(() => converter.CanConvertTo(new CacheContext(new object()), typeof(string))).Throws<ArgumentException>();
        await Assert.That(() => converter.ConvertTo(new CacheContext(new object()), null!, cache, typeof(string))).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertTo(null!, null!, cache, null!)).Throws<ArgumentNullException>();
        await Assert.That(converter.CanConvertFrom(typeof(string))).IsTrue();
        await Assert.That(converter.CanConvertFrom(typeof(int))).IsFalse();
        await Assert.That(() => converter.ConvertFrom(0)).Throws<NotSupportedException>();
    }

    /// <summary>Supplies the context instance used by WPF scalar serialization checks.</summary>
    /// <param name="instance">The context instance.</param>
    private sealed class CacheContext(object? instance) : ITypeDescriptorContext
    {
        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => instance;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => null;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;
    }
}

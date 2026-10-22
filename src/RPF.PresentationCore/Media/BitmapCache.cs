// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
namespace System.Windows.Media;

/// <summary>Stores settings for a bitmap cache.</summary>
/// <remarks>These settings are managed data; native renderer caching is not implemented.</remarks>
public sealed class BitmapCache : CacheMode
{
    /// <summary>Identifies the rendering scale property.</summary>
    public static readonly DependencyProperty RenderAtScaleProperty = DependencyProperty.Register(
        nameof(RenderAtScale),
        typeof(double),
        typeof(BitmapCache),
        new(1.0));

    /// <summary>Identifies the ClearType setting.</summary>
    public static readonly DependencyProperty EnableClearTypeProperty = DependencyProperty.Register(
        nameof(EnableClearType),
        typeof(bool),
        typeof(BitmapCache),
        new(false));

    /// <summary>Identifies the device pixel snapping setting.</summary>
    public static readonly DependencyProperty SnapsToDevicePixelsProperty = DependencyProperty.Register(
        nameof(SnapsToDevicePixels),
        typeof(bool),
        typeof(BitmapCache),
        new(false));

    /// <summary>Initializes a new instance of the <see cref="BitmapCache"/> class.</summary>
    public BitmapCache()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BitmapCache"/> class with a rendering scale.</summary>
    /// <param name="renderAtScale">The rendering scale.</param>
    public BitmapCache(double renderAtScale) => RenderAtScale = renderAtScale;

    /// <summary>Gets or sets the rendering scale.</summary>
    public double RenderAtScale
    {
        get => (double)GetValue(RenderAtScaleProperty)!;
        set => SetValue(RenderAtScaleProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether ClearType is enabled.</summary>
    public bool EnableClearType
    {
        get => (bool)GetValue(EnableClearTypeProperty)!;
        set => SetValue(EnableClearTypeProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether device pixel snapping is enabled.</summary>
    public bool SnapsToDevicePixels
    {
        get => (bool)GetValue(SnapsToDevicePixelsProperty)!;
        set => SetValue(SnapsToDevicePixelsProperty, value);
    }

    /// <summary>Copies base values to a mutable bitmap cache.</summary>
    /// <returns>The independent copy.</returns>
    public new BitmapCache Clone() => (BitmapCache)base.Clone();

    /// <summary>Copies current effective values to a mutable bitmap cache.</summary>
    /// <returns>The independent copy.</returns>
    public new BitmapCache CloneCurrentValue() => (BitmapCache)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new BitmapCache();
}

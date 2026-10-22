// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Threading;
using System.Windows.Interop;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Stores attached rendering preferences and a process rendering preference.</summary>
public static class RenderOptions
{
    /// <summary>Identifies the EdgeMode attached property.</summary>
    public static readonly DependencyProperty EdgeModeProperty = DependencyProperty.RegisterAttached(
        nameof(EdgeMode),
        typeof(EdgeMode),
        typeof(RenderOptions),
        new UIPropertyMetadata(EdgeMode.Unspecified),
        static value => Enum.IsDefined((EdgeMode)value));

    /// <summary>Identifies the BitmapScalingMode attached property.</summary>
    public static readonly DependencyProperty BitmapScalingModeProperty = DependencyProperty.RegisterAttached(
        nameof(BitmapScalingMode),
        typeof(BitmapScalingMode),
        typeof(RenderOptions),
        new UIPropertyMetadata(BitmapScalingMode.Unspecified),
        static value => Enum.IsDefined((BitmapScalingMode)value));

    /// <summary>Identifies the ClearTypeHint attached property.</summary>
    public static readonly DependencyProperty ClearTypeHintProperty = DependencyProperty.RegisterAttached(
        nameof(ClearTypeHint),
        typeof(ClearTypeHint),
        typeof(RenderOptions),
        new UIPropertyMetadata(ClearTypeHint.Auto),
        static value => Enum.IsDefined((ClearTypeHint)value));

    /// <summary>Identifies the CachingHint attached property.</summary>
    public static readonly DependencyProperty CachingHintProperty = DependencyProperty.RegisterAttached(
        nameof(CachingHint),
        typeof(CachingHint),
        typeof(RenderOptions),
        new UIPropertyMetadata(CachingHint.Unspecified),
        static value => Enum.IsDefined((CachingHint)value));

    /// <summary>Identifies the CacheInvalidationThresholdMinimum attached property.</summary>
    public static readonly DependencyProperty CacheInvalidationThresholdMinimumProperty = DependencyProperty.RegisterAttached(
        "CacheInvalidationThresholdMinimum",
        typeof(double),
        typeof(RenderOptions),
        new UIPropertyMetadata(0.707));

    /// <summary>Identifies the CacheInvalidationThresholdMaximum attached property.</summary>
    public static readonly DependencyProperty CacheInvalidationThresholdMaximumProperty = DependencyProperty.RegisterAttached(
        "CacheInvalidationThresholdMaximum",
        typeof(double),
        typeof(RenderOptions),
        new UIPropertyMetadata(1.414));

    /// <summary>Stores the process rendering preference independently of renderer capabilities.</summary>
    private static int _processRenderMode;

    /// <summary>Gets or sets the retained process rendering preference.</summary>
    /// <remarks>This managed preference does not select or establish a graphics backend.</remarks>
    public static RenderMode ProcessRenderMode
    {
        get => (RenderMode)Volatile.Read(ref _processRenderMode);
        set
        {
            if (value is not (RenderMode.Default or RenderMode.SoftwareOnly))
            {
                throw new InvalidEnumArgumentException(nameof(value), (int)value, typeof(RenderMode));
            }

            Volatile.Write(ref _processRenderMode, (int)value);
        }
    }

    /// <summary>Gets the EdgeMode preference from a dependency object.</summary>
    /// <param name="target">The object holding the preference.</param>
    /// <returns>The effective preference.</returns>
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static EdgeMode GetEdgeMode(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (EdgeMode)target.GetValue(EdgeModeProperty)!;
    }

    /// <summary>Sets the EdgeMode preference on a dependency object.</summary>
    /// <param name="target">The object holding the preference.</param>
    /// <param name="edgeMode">The preference to store.</param>
    public static void SetEdgeMode(DependencyObject target, EdgeMode edgeMode)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(EdgeModeProperty, edgeMode);
    }

    /// <summary>Gets the BitmapScalingMode preference from a dependency object.</summary>
    /// <param name="target">The object holding the preference.</param>
    /// <returns>The effective preference.</returns>
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static BitmapScalingMode GetBitmapScalingMode(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (BitmapScalingMode)target.GetValue(BitmapScalingModeProperty)!;
    }

    /// <summary>Sets the BitmapScalingMode preference on a dependency object.</summary>
    /// <param name="target">The object holding the preference.</param>
    /// <param name="bitmapScalingMode">The preference to store.</param>
    public static void SetBitmapScalingMode(DependencyObject target, BitmapScalingMode bitmapScalingMode)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(BitmapScalingModeProperty, bitmapScalingMode);
    }

    /// <summary>Gets the ClearTypeHint preference from a dependency object.</summary>
    /// <param name="target">The object holding the preference.</param>
    /// <returns>The effective preference.</returns>
    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static ClearTypeHint GetClearTypeHint(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (ClearTypeHint)target.GetValue(ClearTypeHintProperty)!;
    }

    /// <summary>Sets the ClearTypeHint preference on a dependency object.</summary>
    /// <param name="target">The object holding the preference.</param>
    /// <param name="clearTypeHint">The preference to store.</param>
    public static void SetClearTypeHint(DependencyObject target, ClearTypeHint clearTypeHint)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(ClearTypeHintProperty, clearTypeHint);
    }

    /// <summary>Gets the CachingHint preference from a dependency object.</summary>
    /// <param name="target">The object holding the preference.</param>
    /// <returns>The effective preference.</returns>
    [AttachedPropertyBrowsableForType(typeof(TileBrush))]
    public static CachingHint GetCachingHint(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (CachingHint)target.GetValue(CachingHintProperty)!;
    }

    /// <summary>Sets the CachingHint preference on a dependency object.</summary>
    /// <param name="target">The object holding the preference.</param>
    /// <param name="cachingHint">The preference to store.</param>
    public static void SetCachingHint(DependencyObject target, CachingHint cachingHint)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(CachingHintProperty, cachingHint);
    }

    /// <summary>Gets the CacheInvalidationThresholdMinimum preference from a dependency object.</summary>
    /// <param name="target">The object holding the preference.</param>
    /// <returns>The effective preference.</returns>
    [AttachedPropertyBrowsableForType(typeof(TileBrush))]
    public static double GetCacheInvalidationThresholdMinimum(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (double)target.GetValue(CacheInvalidationThresholdMinimumProperty)!;
    }

    /// <summary>Sets the CacheInvalidationThresholdMinimum preference on a dependency object.</summary>
    /// <param name="target">The object holding the preference.</param>
    /// <param name="cacheInvalidationThresholdMinimum">The preference to store.</param>
    public static void SetCacheInvalidationThresholdMinimum(DependencyObject target, double cacheInvalidationThresholdMinimum)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(CacheInvalidationThresholdMinimumProperty, cacheInvalidationThresholdMinimum);
    }

    /// <summary>Gets the CacheInvalidationThresholdMaximum preference from a dependency object.</summary>
    /// <param name="target">The object holding the preference.</param>
    /// <returns>The effective preference.</returns>
    [AttachedPropertyBrowsableForType(typeof(TileBrush))]
    public static double GetCacheInvalidationThresholdMaximum(DependencyObject target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return (double)target.GetValue(CacheInvalidationThresholdMaximumProperty)!;
    }

    /// <summary>Sets the CacheInvalidationThresholdMaximum preference on a dependency object.</summary>
    /// <param name="target">The object holding the preference.</param>
    /// <param name="cacheInvalidationThresholdMaximum">The preference to store.</param>
    public static void SetCacheInvalidationThresholdMaximum(DependencyObject target, double cacheInvalidationThresholdMaximum)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.SetValue(CacheInvalidationThresholdMaximumProperty, cacheInvalidationThresholdMaximum);
    }
}

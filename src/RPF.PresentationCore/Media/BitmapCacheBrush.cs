// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
namespace System.Windows.Media;

/// <summary>Describes a brush whose visual content uses bitmap cache settings.</summary>
/// <remarks>Schedules detached target layout; rendering requires presentation backend support.</remarks>
public sealed class BitmapCacheBrush : Brush
{
    /// <summary>Identifies the target visual property.</summary>
    public static readonly DependencyProperty TargetProperty = DependencyProperty.Register(nameof(Target), typeof(Visual), typeof(BitmapCacheBrush), new((object?)null));

    /// <summary>Identifies the bitmap cache property.</summary>
    public static readonly DependencyProperty BitmapCacheProperty = DependencyProperty.Register(nameof(BitmapCache), typeof(BitmapCache), typeof(BitmapCacheBrush), new((object?)null));

    /// <summary>Identifies the automatic layout setting.</summary>
    public static readonly DependencyProperty AutoLayoutContentProperty = DependencyProperty.Register(nameof(AutoLayoutContent), typeof(bool), typeof(BitmapCacheBrush), new(true));

    /// <summary>Retains the current one-shot layout request.</summary>
    private DetachedVisualLayoutRequest? _layoutRequest;

    /// <summary>Initializes static members of the <see cref="BitmapCacheBrush"/> class.</summary>
    static BitmapCacheBrush()
    {
        OpacityProperty.OverrideMetadata(typeof(BitmapCacheBrush), new UIPropertyMetadata(1.0, null!, CoerceOpacity));
        TransformProperty.OverrideMetadata(typeof(BitmapCacheBrush), new UIPropertyMetadata(null!, null!, CoerceTransform));
        RelativeTransformProperty.OverrideMetadata(typeof(BitmapCacheBrush), new UIPropertyMetadata(null!, null!, CoerceTransform));
    }

    /// <summary>Initializes a new instance of the <see cref="BitmapCacheBrush"/> class.</summary>
    public BitmapCacheBrush()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BitmapCacheBrush"/> class with a target.</summary>
    /// <param name="visual">The optional target visual.</param>
    public BitmapCacheBrush(Visual? visual) => Target = visual;

    /// <summary>Gets or sets the visual content.</summary>
    public Visual? Target
    {
        get => (Visual?)GetValue(TargetProperty);
        set => SetValue(TargetProperty, value);
    }

    /// <summary>Gets or sets the bitmap cache settings.</summary>
    public BitmapCache? BitmapCache
    {
        get => (BitmapCache?)GetValue(BitmapCacheProperty);
        set => SetValue(BitmapCacheProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether detached target layout is requested.</summary>
    public bool AutoLayoutContent
    {
        get => (bool)GetValue(AutoLayoutContentProperty)!;
        set => SetValue(AutoLayoutContentProperty, value);
    }

    /// <summary>Copies base values, cloning cache settings and retaining the target reference.</summary>
    /// <returns>The mutable independent brush.</returns>
    public new BitmapCacheBrush Clone() => (BitmapCacheBrush)base.Clone();

    /// <summary>Copies current values, cloning cache settings and retaining the target reference.</summary>
    /// <returns>The mutable independent brush.</returns>
    public new BitmapCacheBrush CloneCurrentValue() => (BitmapCacheBrush)base.CloneCurrentValue();

    /// <summary>Checks whether a scheduled request still owns detached content.</summary>
    /// <param name="request">The request identity.</param>
    /// <param name="element">The original target.</param>
    /// <returns>Whether layout is still permitted.</returns>
    internal bool OwnsLayoutRequest(DetachedVisualLayoutRequest request, UIElement element) =>
        ReferenceEquals(_layoutRequest, request) && AutoLayoutContent && ReferenceEquals(Target, element)
        && element.ParentVisual is null && !element.IsPresentationRoot && !Dispatcher.HasShutdownStarted;

    /// <inheritdoc/>
    internal override string ConvertToString(string? format, IFormatProvider? provider) => GetType().FullName!;

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new BitmapCacheBrush();

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property != TargetProperty && e.Property != AutoLayoutContentProperty)
        {
            return;
        }

        _layoutRequest?.Cancel();
        _layoutRequest = null;
        if (!AutoLayoutContent || Target is not UIElement { ParentVisual: null, IsPresentationRoot: false } element || Dispatcher.HasShutdownStarted)
        {
            return;
        }

        var request = new DetachedVisualLayoutRequest(this, element);
        _layoutRequest = request;
        request.Schedule();
    }

    /// <summary>Enforces the fixed opacity required by the WPF brush contract.</summary>
    /// <param name="owner">The owning brush.</param>
    /// <param name="value">The requested value.</param>
    /// <returns>The accepted opacity.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Correctness", "SST1473", Justification = "WPF requires exactly one; a tolerance admits invalid opacity.")]
    private static object CoerceOpacity(DependencyObject owner, object value) =>
        ((double)value).Equals(1.0) ? value : throw new InvalidOperationException("BitmapCacheBrush opacity must be one.");

    /// <summary>Enforces the absent transforms required by the WPF brush contract.</summary>
    /// <param name="owner">The owning brush.</param>
    /// <param name="value">The requested value.</param>
    /// <returns>The accepted null transform.</returns>
    private static object CoerceTransform(DependencyObject owner, object value) =>
        value is null ? null! : throw new InvalidOperationException("BitmapCacheBrush transforms must be null.");
}

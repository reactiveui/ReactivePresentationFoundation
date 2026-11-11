// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

#nullable disable annotations

/// <summary>Rotates or flips a bitmap source by whole quarter turns and axis reversals.</summary>
public sealed class TransformedBitmap : BitmapSource, System.ComponentModel.ISupportInitialize
{
    /// <summary>Identifies the source bitmap dependency property.</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source),
        typeof(BitmapSource),
        typeof(TransformedBitmap),
        new UIPropertyMetadata(null, SourceChanged, CoerceSource));

    /// <summary>Identifies the transform dependency property.</summary>
    public static readonly DependencyProperty TransformProperty = DependencyProperty.Register(
        nameof(Transform),
        typeof(Transform),
        typeof(TransformedBitmap),
        new UIPropertyMetadata(Transform.Identity, TransformChanged, CoerceTransform),
        ValidateTransform);

    /// <summary>Whether initialization is active.</summary>
    private bool _initializing;

    /// <summary>Whether initialization has ended.</summary>
    private bool _initialized;

    /// <summary>The effective source.</summary>
    private BitmapSource _source;

    /// <summary>The effective transform.</summary>
    private Transform _transform = Transform.Identity;

    /// <summary>The weak link used to forward source download events.</summary>
    private BitmapDownloadLink _downloadLink;

    /// <summary>Initializes a new instance of the <see cref="TransformedBitmap"/> class.</summary>
    public TransformedBitmap()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TransformedBitmap"/> class from a source and transform.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <param name="newTransform">The orthogonal transform.</param>
    public TransformedBitmap(BitmapSource source, Transform newTransform)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(newTransform);
        BeginInit();
        Source = source;
        Transform = newTransform;
        _initializing = false;
        _initialized = true;
        FinalizeSnapshot(replace: false);
    }

    /// <summary>Gets or sets the source bitmap.</summary>
    public BitmapSource Source
    {
        get => (BitmapSource)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <summary>Gets or sets the transform applied to the source.</summary>
    public Transform Transform
    {
        get => (Transform)GetValue(TransformProperty);
        set => SetValue(TransformProperty, value);
    }

    /// <summary>Creates a mutable copy of the base values.</summary>
    /// <returns>The cloned bitmap.</returns>
    public new TransformedBitmap Clone() => (TransformedBitmap)base.Clone();

    /// <summary>Creates a mutable copy of the current values.</summary>
    /// <returns>The cloned bitmap.</returns>
    public new TransformedBitmap CloneCurrentValue() => (TransformedBitmap)base.CloneCurrentValue();

    /// <inheritdoc/>
    public void BeginInit()
    {
        WritePreamble();
        if (_initializing)
        {
            throw new InvalidOperationException("Already in an initializing state.");
        }

        if (_initialized)
        {
            throw new InvalidOperationException("Cannot set the initializing state more than once.");
        }

        _initializing = true;
    }

    /// <inheritdoc/>
    public void EndInit()
    {
        WritePreamble();
        if (!_initializing)
        {
            throw new InvalidOperationException("Cannot call EndInit without a matching BeginInit call.");
        }

        _initializing = false;
        _initialized = true;
        FinalizeSnapshot(replace: false);
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new TransformedBitmap();

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        _initializing = true;
        base.CloneCore(sourceFreezable);
        CompleteClone();
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        _initializing = true;
        base.CloneCurrentValueCore(sourceFreezable);
        CompleteClone();
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        _initializing = true;
        base.GetAsFrozenCore(sourceFreezable);
        CompleteClone();
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        _initializing = true;
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CompleteClone();
    }

    /// <inheritdoc/>
    protected override bool FreezeCore(bool isChecking) => !_initializing && base.FreezeCore(isChecking);

    /// <summary>Stores an effective source change.</summary>
    /// <param name="owner">The bitmap.</param>
    /// <param name="args">The effective value change.</param>
    private static void SourceChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var bitmap = (TransformedBitmap)owner;
        var source = (BitmapSource)args.NewValue;
        if (ReferenceEquals(bitmap._source, source))
        {
            return;
        }

        bitmap._source = source;
        bitmap._downloadLink ??= new(bitmap, static target => ((TransformedBitmap)target).OnSourceDownloadCompleted());
        bitmap._downloadLink.SetSource(source);
    }

    /// <summary>Stores an effective transform change.</summary>
    /// <param name="owner">The bitmap.</param>
    /// <param name="args">The effective value change.</param>
    private static void TransformChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((TransformedBitmap)owner)._transform = (Transform)args.NewValue;

    /// <summary>Coerces the source outside initialization.</summary>
    /// <param name="owner">The bitmap.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>The effective value.</returns>
    private static object CoerceSource(DependencyObject owner, object value)
    {
        var bitmap = (TransformedBitmap)owner;
        return bitmap._initializing ? value : bitmap._source;
    }

    /// <summary>Coerces the transform outside initialization.</summary>
    /// <param name="owner">The bitmap.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>The effective value.</returns>
    private static object CoerceTransform(DependencyObject owner, object value)
    {
        var bitmap = (TransformedBitmap)owner;
        return bitmap._initializing ? value : bitmap._transform;
    }

    /// <summary>Validates that a transform maps pixels onto pixels.</summary>
    /// <param name="value">The proposed transform.</param>
    /// <returns>Whether the transform is acceptable.</returns>
    private static bool ValidateTransform(object value) => value is Transform transform && BitmapPixelOperations.TryClassify(transform.Value, out _, out _, out _);

    /// <summary>Validates the effective source and creates the transformed snapshot.</summary>
    /// <param name="replace">Whether a cloned snapshot must be replaced.</param>
    private void FinalizeSnapshot(bool replace)
    {
        if (_source is null)
        {
            throw new InvalidOperationException("'Source' property is not set.");
        }

        BitmapSource snapshot;
        try
        {
            snapshot = Build();
        }
        catch
        {
            _initialized = false;
            throw;
        }

        if (replace)
        {
            ReplaceClonedSnapshot(snapshot);
            return;
        }

        InitializeFrom(snapshot);
    }

    /// <summary>Builds the transformed pixels.</summary>
    /// <returns>The transformed snapshot.</returns>
    private BitmapSource Build()
    {
        _ = BitmapPixelOperations.TryClassify(_transform.Value, out var swapsAxes, out var flipX, out var flipY);
        var width = _source.PixelWidth;
        var height = _source.PixelHeight;
        var bitsPerPixel = _source.Format.BitsPerPixel;
        var pixels = BitmapPixelOperations.CopyRegion(_source, new(0, 0, width, height));
        var result = BitmapPixelOperations.Permute(pixels, width, height, bitsPerPixel, swapsAxes, flipX, flipY);
        var resultWidth = swapsAxes ? height : width;
        var resultHeight = swapsAxes ? width : height;
        var dpiX = swapsAxes ? _source.DpiY : _source.DpiX;
        var dpiY = swapsAxes ? _source.DpiX : _source.DpiY;
        return Create(resultWidth, resultHeight, dpiX, dpiY, _source.Format, _source.Palette, result, BitmapPixelOperations.RowBytes(resultWidth, bitsPerPixel));
    }

    /// <summary>Completes a clone using its copied dependency properties.</summary>
    private void CompleteClone()
    {
        _initializing = false;
        _initialized = true;
        FinalizeSnapshot(replace: true);
    }

    /// <summary>Refreshes the transform after the source download completes.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "SST1429", Justification = "WPF suppresses asynchronous retransform failures and still forwards download completion.")]
    private void OnSourceDownloadCompleted()
    {
        if (!_initialized || _source is null)
        {
            return;
        }

        var rebuilt = false;
        try
        {
            FinalizeSnapshot(replace: true);
            rebuilt = true;
        }
        catch
        {
            // WPF preserves its previous image and still signals completion if the transform fails.
        }

        if (rebuilt)
        {
            WritePostscript();
        }

        RaiseDownloadCompleted();
    }
}

#nullable restore annotations

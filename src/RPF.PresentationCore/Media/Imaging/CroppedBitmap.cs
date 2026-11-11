// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

#nullable disable annotations

/// <summary>Crops a bitmap source to a pixel rectangle.</summary>
public sealed class CroppedBitmap : BitmapSource, System.ComponentModel.ISupportInitialize
{
    /// <summary>Identifies the source bitmap dependency property.</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source),
        typeof(BitmapSource),
        typeof(CroppedBitmap),
        new UIPropertyMetadata(null, SourceChanged, CoerceSource));

    /// <summary>Identifies the source rectangle dependency property.</summary>
    public static readonly DependencyProperty SourceRectProperty = DependencyProperty.Register(
        nameof(SourceRect),
        typeof(Int32Rect),
        typeof(CroppedBitmap),
        new UIPropertyMetadata(Int32Rect.Empty, SourceRectChanged, CoerceSourceRect));

    /// <summary>Whether initialization is active.</summary>
    private bool _initializing;

    /// <summary>Whether initialization has ended.</summary>
    private bool _initialized;

    /// <summary>The effective source.</summary>
    private BitmapSource _source;

    /// <summary>The effective rectangle.</summary>
    private Int32Rect _sourceRect = Int32Rect.Empty;

    /// <summary>The weak link used to forward source download events.</summary>
    private BitmapDownloadLink _downloadLink;

    /// <summary>Initializes a new instance of the <see cref="CroppedBitmap"/> class.</summary>
    public CroppedBitmap()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CroppedBitmap"/> class from a source and rectangle.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <param name="sourceRect">The pixel rectangle, or empty for the whole source.</param>
    public CroppedBitmap(BitmapSource source, Int32Rect sourceRect)
    {
        ArgumentNullException.ThrowIfNull(source);
        BeginInit();
        Source = source;
        SourceRect = sourceRect;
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

    /// <summary>Gets or sets the pixel rectangle that is retained.</summary>
    public Int32Rect SourceRect
    {
        get => (Int32Rect)GetValue(SourceRectProperty);
        set => SetValue(SourceRectProperty, value);
    }

    /// <summary>Creates a mutable copy of the base values.</summary>
    /// <returns>The cloned bitmap.</returns>
    public new CroppedBitmap Clone() => (CroppedBitmap)base.Clone();

    /// <summary>Creates a mutable copy of the current values.</summary>
    /// <returns>The cloned bitmap.</returns>
    public new CroppedBitmap CloneCurrentValue() => (CroppedBitmap)base.CloneCurrentValue();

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
    protected override Freezable CreateInstanceCore() => new CroppedBitmap();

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
        var bitmap = (CroppedBitmap)owner;
        var source = (BitmapSource)args.NewValue;
        if (ReferenceEquals(bitmap._source, source))
        {
            return;
        }

        bitmap._source = source;
        bitmap._downloadLink ??= new(bitmap, static target => ((CroppedBitmap)target).OnSourceDownloadCompleted());
        bitmap._downloadLink.SetSource(source);
    }

    /// <summary>Stores an effective rectangle change.</summary>
    /// <param name="owner">The bitmap.</param>
    /// <param name="args">The effective value change.</param>
    private static void SourceRectChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((CroppedBitmap)owner)._sourceRect = (Int32Rect)args.NewValue;

    /// <summary>Coerces the source outside initialization.</summary>
    /// <param name="owner">The bitmap.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>The effective value.</returns>
    private static object CoerceSource(DependencyObject owner, object value)
    {
        var bitmap = (CroppedBitmap)owner;
        return bitmap._initializing ? value : bitmap._source;
    }

    /// <summary>Coerces the rectangle outside initialization.</summary>
    /// <param name="owner">The bitmap.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>The effective value.</returns>
    private static object CoerceSourceRect(DependencyObject owner, object value)
    {
        var bitmap = (CroppedBitmap)owner;
        return bitmap._initializing ? value : bitmap._sourceRect;
    }

    /// <summary>Resolves the effective rectangle against the source dimensions.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <param name="rect">The requested rectangle.</param>
    /// <returns>The validated rectangle.</returns>
    private static Int32Rect ResolveRect(BitmapSource source, Int32Rect rect)
    {
        var width = source.PixelWidth;
        var height = source.PixelHeight;
        if (rect.IsEmpty || (rect.Width == 0 && rect.Height == 0))
        {
            return new(0, 0, width, height);
        }

        return IsInside(rect, width, height) ? rect : throw new ArgumentException("The source rectangle must lie within the source bitmap.", nameof(rect));
    }

    /// <summary>Checks whether a rectangle lies within a bitmap.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <param name="width">The bitmap width.</param>
    /// <param name="height">The bitmap height.</param>
    /// <returns>Whether the rectangle is nonempty and inside.</returns>
    private static bool IsInside(Int32Rect rect, int width, int height) =>
        rect.X >= 0 && rect.Y >= 0 && rect.Width > 0 && rect.Height > 0 && rect.X <= width - rect.Width && rect.Y <= height - rect.Height;

    /// <summary>Validates the effective source and creates the cropped snapshot.</summary>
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
            var region = ResolveRect(_source, _sourceRect);
            var pixels = BitmapPixelOperations.CopyRegion(_source, region);
            var stride = BitmapPixelOperations.RowBytes(region.Width, _source.Format.BitsPerPixel);
            snapshot = Create(region.Width, region.Height, _source.DpiX, _source.DpiY, _source.Format, _source.Palette, pixels, stride);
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

    /// <summary>Completes a clone using its copied dependency properties.</summary>
    private void CompleteClone()
    {
        _initializing = false;
        _initialized = true;
        FinalizeSnapshot(replace: true);
    }

    /// <summary>Refreshes the crop after the source download completes.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "SST1429", Justification = "WPF suppresses asynchronous recrop failures and still forwards download completion.")]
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
            // WPF preserves its previous image and still signals completion if the crop fails.
        }

        if (rebuilt)
        {
            WritePostscript();
        }

        RaiseDownloadCompleted();
    }
}

#nullable restore annotations

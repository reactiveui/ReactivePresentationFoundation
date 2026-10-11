// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

#nullable disable annotations

/// <summary>Converts bitmap pixels between color contexts.</summary>
public sealed partial class ColorConvertedBitmap : BitmapSource, System.ComponentModel.ISupportInitialize
{
    /// <summary>Whether the object is accepting initialization values.</summary>
    private bool _initializing;

    /// <summary>Whether initialization has ended.</summary>
    private bool _initialized;

    /// <summary>Whether a dependency-property local value is being cleared.</summary>
    private bool _clearing;

    /// <summary>The effective source bitmap.</summary>
    private BitmapSource _source;

    /// <summary>The weak link used to forward source download events.</summary>
    private BitmapDownloadLink _downloadLink;

    /// <summary>The effective source color context.</summary>
    private ColorContext _sourceContext;

    /// <summary>The effective destination color context.</summary>
    private ColorContext _destinationContext;

    /// <summary>The effective destination format.</summary>
    private PixelFormat _destinationFormat;

    /// <summary>Initializes a new instance of the <see cref="ColorConvertedBitmap"/> class.</summary>
    public ColorConvertedBitmap()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ColorConvertedBitmap"/> class from a source and two profiles.</summary>
    /// <param name="source">The input bitmap.</param>
    /// <param name="sourceColorContext">The source color context.</param>
    /// <param name="destinationColorContext">The destination color context.</param>
    /// <param name="format">The destination pixel format.</param>
    public ColorConvertedBitmap(BitmapSource source, ColorContext sourceColorContext, ColorContext destinationColorContext, PixelFormat format)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(sourceColorContext);
        ArgumentNullException.ThrowIfNull(destinationColorContext);
        BeginInit();
        Source = source;
        SourceColorContext = sourceColorContext;
        DestinationColorContext = destinationColorContext;
        DestinationFormat = format;
        EndInit();
    }

    /// <summary>Gets or sets the source bitmap.</summary>
    public BitmapSource Source
    {
        get => (BitmapSource)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <summary>Gets or sets the source color context.</summary>
    public ColorContext SourceColorContext
    {
        get => (ColorContext)GetValue(SourceColorContextProperty);
        set => SetValue(SourceColorContextProperty, value);
    }

    /// <summary>Gets or sets the destination color context.</summary>
    public ColorContext DestinationColorContext
    {
        get => (ColorContext)GetValue(DestinationColorContextProperty);
        set => SetValue(DestinationColorContextProperty, value);
    }

    /// <summary>Gets or sets the destination pixel format.</summary>
    public PixelFormat DestinationFormat
    {
        get => (PixelFormat)GetValue(DestinationFormatProperty);
        set => SetValue(DestinationFormatProperty, value);
    }

    /// <summary>Creates a mutable copy of the base values.</summary>
    /// <returns>The cloned bitmap.</returns>
    public new ColorConvertedBitmap Clone() => (ColorConvertedBitmap)base.Clone();

    /// <summary>Creates a mutable copy of the current values.</summary>
    /// <returns>The cloned bitmap.</returns>
    public new ColorConvertedBitmap CloneCurrentValue() => (ColorConvertedBitmap)base.CloneCurrentValue();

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
    protected override Freezable CreateInstanceCore() => new ColorConvertedBitmap();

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

    /// <inheritdoc/>
    protected override void ClearValueCore(DependencyProperty dp)
    {
        if (dp != SourceProperty && dp != SourceColorContextProperty && dp != DestinationColorContextProperty && dp != DestinationFormatProperty)
        {
            base.ClearValueCore(dp);
            return;
        }

        WritePreamble();
        bool previous = _clearing;
        _clearing = true;
        try
        {
            base.ClearValueCore(dp);
        }
        finally
        {
            _clearing = previous;
        }
    }

    /// <summary>Validates the effective properties and produces the snapshot.</summary>
    /// <param name="replace">Whether the object already contains a cloned snapshot.</param>
    private void FinalizeSnapshot(bool replace)
    {
        if (_source is null)
        {
            throw new InvalidOperationException("'Source' property is not set.");
        }

        if (_sourceContext is null)
        {
            throw new InvalidOperationException("Color context is null.");
        }

        if (_destinationContext is null)
        {
            throw new InvalidOperationException("'DestinationColorContext' property is not set.");
        }

        var snapshot = ConvertSnapshot(_source, _sourceContext, _destinationContext, DestinationFormat);
        if (replace)
        {
            ReplaceClonedSnapshot(snapshot);
            return;
        }

        InitializeFrom(snapshot);
    }

    /// <summary>Finalizes the snapshot from the cloned effective properties.</summary>
    private void CompleteClone()
    {
        _initializing = false;
        _initialized = true;
        FinalizeSnapshot(replace: true);
    }

    /// <summary>Refreshes the conversion after the source download completes.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "SST1429", Justification = "WPF suppresses asynchronous reconversion failures and still forwards download completion.")]
    private void OnSourceDownloadCompleted()
    {
        if (!_initialized || _source is null || _sourceContext is null || _destinationContext is null)
        {
            return;
        }

        bool rebuilt = false;
        try
        {
            FinalizeSnapshot(replace: true);
            rebuilt = true;
        }
        catch
        {
            // WPF preserves its previous image and still signals completion if reconversion fails.
        }

        if (rebuilt)
        {
            WritePostscript();
        }

        RaiseDownloadCompleted();
    }
}

#nullable restore annotations

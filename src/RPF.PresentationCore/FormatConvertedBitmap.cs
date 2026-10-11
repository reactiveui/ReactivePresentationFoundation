// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

#nullable disable annotations

/// <summary>Converts the pixel format of a bitmap source.</summary>
public sealed partial class FormatConvertedBitmap : BitmapSource, System.ComponentModel.ISupportInitialize
{
    /// <summary>Whether initialization is active.</summary>
    private bool _initializing;

    /// <summary>Whether initialization has ended.</summary>
    private bool _initialized;

    /// <summary>Whether a dependency-property local value is being cleared.</summary>
    private bool _clearing;

    /// <summary>The effective source.</summary>
    private BitmapSource _source;

    /// <summary>The weak link used to forward source download events.</summary>
    private BitmapDownloadLink _downloadLink;

    /// <summary>The effective destination format.</summary>
    private PixelFormat _destinationFormat;

    /// <summary>The effective destination palette.</summary>
    private BitmapPalette _destinationPalette;

    /// <summary>The effective alpha threshold.</summary>
    private double _alphaThreshold;

    /// <summary>The immutable input used for rectangle-dependent packed diffusion.</summary>
    private IPackedDitherSource _ditherSource;

    /// <summary>Initializes a new instance of the <see cref="FormatConvertedBitmap"/> class.</summary>
    public FormatConvertedBitmap()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FormatConvertedBitmap"/> class from a source and destination format.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <param name="destinationFormat">The requested format.</param>
    /// <param name="destinationPalette">The optional destination palette.</param>
    /// <param name="alphaThreshold">The alpha threshold percentage.</param>
    public FormatConvertedBitmap(BitmapSource source, PixelFormat destinationFormat, BitmapPalette destinationPalette, double alphaThreshold)
    {
        const int MaximumThreshold = 100;
        ArgumentNullException.ThrowIfNull(source);
        if (alphaThreshold < 0 || alphaThreshold > MaximumThreshold)
        {
            throw new ArgumentException("The alpha threshold must be between 0 and 100.");
        }

        BeginInit();
        Source = source;
        DestinationFormat = destinationFormat;
        DestinationPalette = destinationPalette;
        AlphaThreshold = alphaThreshold;
        _initializing = false;
        _initialized = true;
        FinalizeSnapshot(replace: false, validatePalette: false);
    }

    /// <summary>Gets or sets the source bitmap.</summary>
    public BitmapSource Source
    {
        get => (BitmapSource)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <summary>Gets or sets the destination pixel format.</summary>
    public PixelFormat DestinationFormat
    {
        get => (PixelFormat)GetValue(DestinationFormatProperty);
        set => SetValue(DestinationFormatProperty, value);
    }

    /// <summary>Gets or sets the destination palette.</summary>
    public BitmapPalette DestinationPalette
    {
        get => (BitmapPalette)GetValue(DestinationPaletteProperty);
        set => SetValue(DestinationPaletteProperty, value);
    }

    /// <summary>Gets or sets the alpha threshold.</summary>
    public double AlphaThreshold
    {
        get => (double)GetValue(AlphaThresholdProperty);
        set => SetValue(AlphaThresholdProperty, value);
    }

    /// <summary>Creates a mutable copy of the base values.</summary>
    /// <returns>The cloned bitmap.</returns>
    public new FormatConvertedBitmap Clone() => (FormatConvertedBitmap)base.Clone();

    /// <summary>Creates a mutable copy of the current values.</summary>
    /// <returns>The cloned bitmap.</returns>
    public new FormatConvertedBitmap CloneCurrentValue() => (FormatConvertedBitmap)base.CloneCurrentValue();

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
        FinalizeSnapshot(replace: false, validatePalette: true);
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new FormatConvertedBitmap();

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
        if (dp != SourceProperty && dp != DestinationFormatProperty && dp != DestinationPaletteProperty && dp != AlphaThresholdProperty)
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

    /// <summary>Validates the effective source and creates the converted snapshot.</summary>
    /// <param name="replace">Whether a cloned snapshot must be replaced.</param>
    /// <param name="validatePalette">Whether to apply EndInit palette validation.</param>
    private void FinalizeSnapshot(bool replace, bool validatePalette)
    {
        if (_source is null)
        {
            throw new InvalidOperationException("'Source' property is not set.");
        }

        var format = DestinationFormat;
        if (validatePalette)
        {
            ValidatePalette(format, DestinationPalette);
        }

        BitmapSource snapshot;
        try
        {
            snapshot = ConvertSnapshot(_source, format, DestinationPalette, AlphaThreshold, out var ditherSource);
            _ditherSource = ditherSource;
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
        FinalizeSnapshot(replace: true, validatePalette: true);
    }

    /// <summary>Refreshes the conversion after the source download completes.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "SST1429", Justification = "WPF suppresses asynchronous reconversion failures and still forwards download completion.")]
    private void OnSourceDownloadCompleted()
    {
        if (!_initialized || _source is null)
        {
            return;
        }

        bool rebuilt = false;
        try
        {
            FinalizeSnapshot(replace: true, validatePalette: true);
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

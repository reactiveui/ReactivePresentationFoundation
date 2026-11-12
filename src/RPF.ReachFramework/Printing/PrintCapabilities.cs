// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.IO;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents the print capabilities.</summary>
public sealed class PrintCapabilities
{
    /// <summary>Initializes a new instance of the <see cref="PrintCapabilities"/> class.</summary>
    /// <param name="xmlStream">The xml stream.</param>
    public PrintCapabilities(Stream xmlStream)
    {
    }

    /// <summary>Gets the collation capability.</summary>
    public ReadOnlyCollection<Collation> CollationCapability { get; }

    /// <summary>Gets the device font substitution capability.</summary>
    public ReadOnlyCollection<DeviceFontSubstitution> DeviceFontSubstitutionCapability { get; }

    /// <summary>Gets the duplexing capability.</summary>
    public ReadOnlyCollection<Duplexing> DuplexingCapability { get; }

    /// <summary>Gets the input bin capability.</summary>
    public ReadOnlyCollection<InputBin> InputBinCapability { get; }

    /// <summary>Gets the max copy count.</summary>
    public int? MaxCopyCount { get; }

    /// <summary>Gets the oriented page media height.</summary>
    public double? OrientedPageMediaHeight { get; }

    /// <summary>Gets the oriented page media width.</summary>
    public double? OrientedPageMediaWidth { get; }

    /// <summary>Gets the output color capability.</summary>
    public ReadOnlyCollection<OutputColor> OutputColorCapability { get; }

    /// <summary>Gets the output quality capability.</summary>
    public ReadOnlyCollection<OutputQuality> OutputQualityCapability { get; }

    /// <summary>Gets the page borderless capability.</summary>
    public ReadOnlyCollection<PageBorderless> PageBorderlessCapability { get; }

    /// <summary>Gets the page imageable area.</summary>
    public PageImageableArea PageImageableArea { get; }

    /// <summary>Gets the page media size capability.</summary>
    public ReadOnlyCollection<PageMediaSize> PageMediaSizeCapability { get; }

    /// <summary>Gets the page media type capability.</summary>
    public ReadOnlyCollection<PageMediaType> PageMediaTypeCapability { get; }

    /// <summary>Gets the page order capability.</summary>
    public ReadOnlyCollection<PageOrder> PageOrderCapability { get; }

    /// <summary>Gets the page orientation capability.</summary>
    public ReadOnlyCollection<PageOrientation> PageOrientationCapability { get; }

    /// <summary>Gets the page resolution capability.</summary>
    public ReadOnlyCollection<PageResolution> PageResolutionCapability { get; }

    /// <summary>Gets the page scaling factor range.</summary>
    public PageScalingFactorRange PageScalingFactorRange { get; }

    /// <summary>Gets the pages per sheet capability.</summary>
    public ReadOnlyCollection<int> PagesPerSheetCapability { get; }

    /// <summary>Gets the pages per sheet direction capability.</summary>
    public ReadOnlyCollection<PagesPerSheetDirection> PagesPerSheetDirectionCapability { get; }

    /// <summary>Gets the photo printing intent capability.</summary>
    public ReadOnlyCollection<PhotoPrintingIntent> PhotoPrintingIntentCapability { get; }

    /// <summary>Gets the stapling capability.</summary>
    public ReadOnlyCollection<Stapling> StaplingCapability { get; }

    /// <summary>Gets the true type font mode capability.</summary>
    public ReadOnlyCollection<TrueTypeFontMode> TrueTypeFontModeCapability { get; }
}

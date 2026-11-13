// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/PrintConfig/PrtCap_Public_Simple.cs.
using System.Collections.ObjectModel;
using System.IO;

namespace System.Printing;

#nullable disable annotations

/// <summary>Describes what a printer can do, read from a Print Schema PrintCapabilities document.</summary>
/// <remarks>
/// The document can come from any source: a Windows print driver, a CUPS printer description converted to the Print Schema,
/// or a file. Capabilities the document does not mention are empty collections or null.
/// </remarks>
public sealed class PrintCapabilities
{
    /// <summary>Initializes a new instance of the <see cref="PrintCapabilities"/> class from a PrintCapabilities document.</summary>
    /// <param name="xmlStream">The stream that holds the document. The stream stays open.</param>
    /// <exception cref="ArgumentNullException"><paramref name="xmlStream"/> is null.</exception>
    /// <exception cref="FormatException">The document is not well-formed or is not a version 1 PrintCapabilities document.</exception>
    public PrintCapabilities(Stream xmlStream)
    {
        ArgumentNullException.ThrowIfNull(xmlStream);
        var reader = PrintCapabilitiesReader.Read(xmlStream);
        CollationCapability = reader.Collation.AsReadOnly();
        DeviceFontSubstitutionCapability = reader.DeviceFontSubstitution.AsReadOnly();
        DuplexingCapability = reader.Duplexing.AsReadOnly();
        InputBinCapability = FirstSupported(reader.JobInputBins, reader.DocumentInputBins, reader.PageInputBins).AsReadOnly();
        MaxCopyCount = reader.MaxCopyCount;
        OrientedPageMediaHeight = reader.OrientedPageMediaHeight;
        OrientedPageMediaWidth = reader.OrientedPageMediaWidth;
        OutputColorCapability = reader.OutputColor.AsReadOnly();
        OutputQualityCapability = reader.OutputQuality.AsReadOnly();
        PageBorderlessCapability = reader.PageBorderless.AsReadOnly();
        PageImageableArea = reader.PageImageableArea;
        PageMediaSizeCapability = reader.PageMediaSize.AsReadOnly();
        PageMediaTypeCapability = reader.PageMediaType.AsReadOnly();
        PageOrderCapability = reader.PageOrder.AsReadOnly();
        PageOrientationCapability = reader.PageOrientation.AsReadOnly();
        PageResolutionCapability = reader.PageResolution.AsReadOnly();
        PageScalingFactorRange = reader.PageScalingFactorRange;
        PagesPerSheetCapability = reader.PagesPerSheet.AsReadOnly();
        PagesPerSheetDirectionCapability = reader.PagesPerSheetDirection.AsReadOnly();
        PhotoPrintingIntentCapability = reader.PhotoPrintingIntent.AsReadOnly();
        StaplingCapability = reader.Stapling.AsReadOnly();
        TrueTypeFontModeCapability = reader.TrueTypeFontMode.AsReadOnly();
    }

    /// <summary>Gets the collation settings the printer supports.</summary>
    public ReadOnlyCollection<Collation> CollationCapability { get; }

    /// <summary>Gets the device font substitution settings the printer supports.</summary>
    public ReadOnlyCollection<DeviceFontSubstitution> DeviceFontSubstitutionCapability { get; }

    /// <summary>Gets the duplexing settings the printer supports.</summary>
    public ReadOnlyCollection<Duplexing> DuplexingCapability { get; }

    /// <summary>Gets the input bins the printer supports, taken from the job, the document or the page feature, in that order of preference.</summary>
    public ReadOnlyCollection<InputBin> InputBinCapability { get; }

    /// <summary>Gets the largest number of copies the printer supports, or null when the capabilities do not say.</summary>
    public int? MaxCopyCount { get; }

    /// <summary>Gets the height of the page in its print orientation, in units of 1/96 inch, or null when the capabilities do not say.</summary>
    public double? OrientedPageMediaHeight { get; }

    /// <summary>Gets the width of the page in its print orientation, in units of 1/96 inch, or null when the capabilities do not say.</summary>
    public double? OrientedPageMediaWidth { get; }

    /// <summary>Gets the output color settings the printer supports.</summary>
    public ReadOnlyCollection<OutputColor> OutputColorCapability { get; }

    /// <summary>Gets the output quality settings the printer supports.</summary>
    public ReadOnlyCollection<OutputQuality> OutputQualityCapability { get; }

    /// <summary>Gets the borderless settings the printer supports.</summary>
    public ReadOnlyCollection<PageBorderless> PageBorderlessCapability { get; }

    /// <summary>Gets the area of the page the printer can print on, or null when the capabilities do not give its origin and extent.</summary>
    public PageImageableArea PageImageableArea { get; }

    /// <summary>Gets the media sizes the printer supports.</summary>
    public ReadOnlyCollection<PageMediaSize> PageMediaSizeCapability { get; }

    /// <summary>Gets the media types the printer supports.</summary>
    public ReadOnlyCollection<PageMediaType> PageMediaTypeCapability { get; }

    /// <summary>Gets the page order settings the printer supports.</summary>
    public ReadOnlyCollection<PageOrder> PageOrderCapability { get; }

    /// <summary>Gets the page orientations the printer supports.</summary>
    public ReadOnlyCollection<PageOrientation> PageOrientationCapability { get; }

    /// <summary>Gets the resolutions the printer supports.</summary>
    public ReadOnlyCollection<PageResolution> PageResolutionCapability { get; }

    /// <summary>Gets the range of scaling percentages the printer supports, or null when it does not support custom scaling.</summary>
    public PageScalingFactorRange PageScalingFactorRange { get; }

    /// <summary>Gets the numbers of pages per sheet the printer supports.</summary>
    public ReadOnlyCollection<int> PagesPerSheetCapability { get; }

    /// <summary>Gets the arrangements of several pages on a sheet the printer supports.</summary>
    public ReadOnlyCollection<PagesPerSheetDirection> PagesPerSheetDirectionCapability { get; }

    /// <summary>Gets the photo printing intents the printer supports.</summary>
    public ReadOnlyCollection<PhotoPrintingIntent> PhotoPrintingIntentCapability { get; }

    /// <summary>Gets the stapling settings the printer supports.</summary>
    public ReadOnlyCollection<Stapling> StaplingCapability { get; }

    /// <summary>Gets the TrueType font handling modes the printer supports.</summary>
    public ReadOnlyCollection<TrueTypeFontMode> TrueTypeFontModeCapability { get; }

    /// <summary>Selects the first feature that the capabilities support.</summary>
    /// <typeparam name="T">The type of the option values.</typeparam>
    /// <param name="job">The options of the job feature.</param>
    /// <param name="document">The options of the document feature.</param>
    /// <param name="page">The options of the page feature.</param>
    /// <returns>The options of the first supported feature; the empty page options when none is supported.</returns>
    private static List<T> FirstSupported<T>(List<T> job, List<T> document, List<T> page)
    {
        if (job.Count > 0)
        {
            return job;
        }

        return document.Count > 0 ? document : page;
    }
}

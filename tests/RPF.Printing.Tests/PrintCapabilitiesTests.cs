// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Printing;
using System.Text;

namespace RPF.Printing.Tests;

/// <summary>Tests reading printer capabilities from Print Schema documents.</summary>
public sealed class PrintCapabilitiesTests
{
    /// <summary>The start of a PrintCapabilities document with the standard namespace prefixes.</summary>
    private const string RootStart =
        "<psf:PrintCapabilities xmlns:psf=\"http://schemas.microsoft.com/windows/2003/08/printing/printschemaframework\" " +
        "xmlns:psk=\"http://schemas.microsoft.com/windows/2003/08/printing/printschemakeywords\" xmlns:ns=\"urn:vendor\" version=\"1\">";

    /// <summary>The end of a PrintCapabilities document.</summary>
    private const string RootEnd = "</psf:PrintCapabilities>";

    /// <summary>The width of ISO A4 in microns.</summary>
    private const int A4WidthMicrons = 210_000;

    /// <summary>The height of ISO A4 in microns.</summary>
    private const int A4HeightMicrons = 297_000;

    /// <summary>The number of microns in an inch.</summary>
    private const double MicronsPerInch = 25_400;

    /// <summary>The number of device-independent units in an inch.</summary>
    private const double UnitsPerInch = 96;

    /// <summary>The tolerance used when comparing lengths.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>A resolution in dots per inch.</summary>
    private const int Dpi = 600;

    /// <summary>The largest copy count of the test printer.</summary>
    private const int MaxCopies = 99;

    /// <summary>The smallest scaling percentage of the test printer.</summary>
    private const int MinScale = 25;

    /// <summary>The largest scaling percentage of the test printer.</summary>
    private const int MaxScale = 400;

    /// <summary>The default scaling percentage of the test printer.</summary>
    private const int DefaultScale = 100;

    /// <summary>A smallest scaling percentage below the one under test.</summary>
    private const int WiderMinScale = 10;

    /// <summary>A largest scaling percentage above the one under test.</summary>
    private const int WiderMaxScale = 1000;

    /// <summary>The number of media size options of the test document that are usable.</summary>
    private const int UsableMediaSizes = 3;

    /// <summary>The number of resolution options of the test document that are usable.</summary>
    private const int UsableResolutions = 2;

    /// <summary>A number of pages per sheet above one.</summary>
    private const int TwoPages = 2;

    /// <summary>The portrait orientation keyword.</summary>
    private const string Portrait = "Portrait";

    /// <summary>An option keyword the Print Schema does not define.</summary>
    private const string UnknownOption = "Sideways";

    /// <summary>The keyword of the pages per sheet property.</summary>
    private const string PagesPerSheet = "PagesPerSheet";

    /// <summary>The keyword of the imageable size property.</summary>
    private const string ImageableSize = "PageImageableSize";

    /// <summary>The keyword of the media width property.</summary>
    private const string MediaWidth = "MediaSizeWidth";

    /// <summary>The keyword of the media height property.</summary>
    private const string MediaHeight = "MediaSizeHeight";

    /// <summary>The keyword of the horizontal resolution property.</summary>
    private const string ResolutionX = "ResolutionX";

    /// <summary>The keyword of the vertical resolution property.</summary>
    private const string ResolutionY = "ResolutionY";

    /// <summary>The keyword of the scaling feature.</summary>
    private const string ScalingFeature = "PageScaling";

    /// <summary>The keyword of the scale width parameter.</summary>
    private const string ScaleWidthParameter = "PageScalingScaleWidth";

    /// <summary>The keyword of the scale height parameter.</summary>
    private const string ScaleHeightParameter = "PageScalingScaleHeight";

    /// <summary>The keyword of the square scale parameter.</summary>
    private const string SquareScaleParameter = "PageScalingScale";

    /// <summary>The printable margin of the test printer in microns.</summary>
    private const int MarginMicrons = 5000;

    /// <summary>Verifies the options of the simple features map to their enumeration values, without unknown or repeated options.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SimpleFeaturesMapToEnumerationValues()
    {
        var capabilities = Read(
            Feature("DocumentCollate", Option("Collated"), Option("Uncollated"), Option("Collated"), Option(UnknownOption)) +
            Feature("JobDuplexAllDocumentsContiguously", Option("OneSided"), Option("TwoSidedLongEdge")) +
            Feature("JobStapleAllDocuments", Option("StapleTopLeft")) +
            Feature("PageDeviceFontSubstitution", Option("On")) +
            Feature(nameof(PageMediaType), Option("Plain"), Option("Photographic")) +
            Feature(nameof(PageOrientation), Option(Portrait), Option("Landscape")) +
            Feature("PageOutputColor", Option("Color"), "<psf:Option name=\"ns:Sepia\"/>") +
            Feature("PageTrueTypeFontMode", Option("Automatic")) +
            Feature("JobPageOrder", Option("Reverse")) +
            Feature("PagePhotoPrintingIntent", Option("PhotoBest")) +
            Feature(nameof(PageBorderless), Option("Borderless")) +
            Feature("PageOutputQuality", Option("Draft"), Option("High")));

        await Assert.That(capabilities.CollationCapability).IsEquivalentTo([Collation.Collated, Collation.Uncollated]);
        await Assert.That(capabilities.DuplexingCapability).IsEquivalentTo([Duplexing.OneSided, Duplexing.TwoSidedLongEdge]);
        await Assert.That(capabilities.StaplingCapability).IsEquivalentTo([Stapling.StapleTopLeft]);
        await Assert.That(capabilities.DeviceFontSubstitutionCapability).IsEquivalentTo([DeviceFontSubstitution.On]);
        await Assert.That(capabilities.PageMediaTypeCapability).IsEquivalentTo([PageMediaType.Plain, PageMediaType.Photographic]);
        await Assert.That(capabilities.PageOrientationCapability).IsEquivalentTo([PageOrientation.Portrait, PageOrientation.Landscape]);
        await Assert.That(capabilities.OutputColorCapability).IsEquivalentTo([OutputColor.Color]);
        await Assert.That(capabilities.TrueTypeFontModeCapability).IsEquivalentTo([TrueTypeFontMode.Automatic]);
        await Assert.That(capabilities.PageOrderCapability).IsEquivalentTo([PageOrder.Reverse]);
        await Assert.That(capabilities.PhotoPrintingIntentCapability).IsEquivalentTo([PhotoPrintingIntent.PhotoBest]);
        await Assert.That(capabilities.PageBorderlessCapability).IsEquivalentTo([PageBorderless.Borderless]);
        await Assert.That(capabilities.OutputQualityCapability).IsEquivalentTo([OutputQuality.Draft, OutputQuality.High]);
    }

    /// <summary>Verifies capabilities a document does not mention are empty or null.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MissingCapabilitiesAreEmptyOrNull()
    {
        var capabilities = Read($"{Feature(nameof(PageOrientation), Option(UnknownOption))}<psf:Feature name=\"psk:DocumentCollate\"/>");

        await Assert.That(capabilities.PageOrientationCapability.Count).IsEqualTo(0);
        await Assert.That(capabilities.CollationCapability.Count).IsEqualTo(0);
        await Assert.That(capabilities.PageMediaSizeCapability.Count).IsEqualTo(0);
        await Assert.That(capabilities.InputBinCapability.Count).IsEqualTo(0);
        await Assert.That(capabilities.PagesPerSheetCapability.Count).IsEqualTo(0);
        await Assert.That(capabilities.MaxCopyCount).IsNull();
        await Assert.That(capabilities.OrientedPageMediaWidth).IsNull();
        await Assert.That(capabilities.OrientedPageMediaHeight).IsNull();
        await Assert.That(capabilities.PageImageableArea).IsNull();
        await Assert.That(capabilities.PageScalingFactorRange).IsNull();
    }

    /// <summary>Verifies a later usable occurrence of a feature replaces an earlier one, and an unusable one does not.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LaterUsableFeatureReplacesEarlierOne()
    {
        var replaced = Read(Feature(nameof(PageOrientation), Option(Portrait)) + Feature(nameof(PageOrientation), Option("Landscape")));
        var kept = Read(Feature(nameof(PageOrientation), Option(Portrait)) + Feature(nameof(PageOrientation), Option(UnknownOption)));

        await Assert.That(replaced.PageOrientationCapability).IsEquivalentTo([PageOrientation.Landscape]);
        await Assert.That(kept.PageOrientationCapability).IsEquivalentTo([PageOrientation.Portrait]);
    }

    /// <summary>Verifies the input bins come from the job feature before the document feature before the page feature.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task InputBinsPreferJobThenDocumentThenPage()
    {
        var page = Feature("PageInputBin", Option("Manual"));
        var document = Feature("DocumentInputBin", Option("Cassette"));
        var job = Feature("JobInputBin", Option("AutoSelect"));

        await Assert.That(Read(page).InputBinCapability).IsEquivalentTo([InputBin.Manual]);
        await Assert.That(Read(page + document).InputBinCapability).IsEquivalentTo([InputBin.Cassette]);
        await Assert.That(Read(page + document + job).InputBinCapability).IsEquivalentTo([InputBin.AutoSelect]);
    }

    /// <summary>Verifies media sizes need a known name and a dimension, and carry dimensions only when both are given.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MediaSizesNeedNameAndDimension()
    {
        var capabilities = Read(Feature(
            nameof(PageMediaSize),
            Option("ISOA4", Scored(MediaWidth, A4WidthMicrons), Scored(MediaHeight, A4HeightMicrons)),
            Option("NorthAmericaLetter", Scored(MediaWidth, A4WidthMicrons)),
            Option("ISOA5"),
            Option("VendorSize", Scored(MediaWidth, A4WidthMicrons), Scored(MediaHeight, A4HeightMicrons)),
            Option("ISOA3", Scored(MediaWidth, "wide"), Scored(MediaHeight, A4HeightMicrons))));
        var sizes = capabilities.PageMediaSizeCapability;

        await Assert.That(sizes.Count).IsEqualTo(UsableMediaSizes);
        await Assert.That(sizes[0].PageMediaSizeName).IsEqualTo(PageMediaSizeName.ISOA4);
        await Assert.That(Math.Abs(sizes[0].Width!.Value - ToUnits(A4WidthMicrons))).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(sizes[0].Height!.Value - ToUnits(A4HeightMicrons))).IsLessThan(Tolerance);
        await Assert.That(sizes[1].PageMediaSizeName).IsEqualTo(PageMediaSizeName.NorthAmericaLetter);
        await Assert.That(sizes[1].Width).IsNull();
        await Assert.That(sizes[2].PageMediaSizeName).IsEqualTo(PageMediaSizeName.ISOA3);
        await Assert.That(sizes[2].Height).IsNull();
    }

    /// <summary>Verifies resolutions need positive horizontal and vertical values and take a standard quality keyword.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ResolutionsNeedPositiveValues()
    {
        var capabilities = Read(Feature(
            nameof(PageResolution),
            Anonymous(Scored(ResolutionX, Dpi), Scored(ResolutionY, Dpi), ScoredText("QualitativeResolution", "psk:High")),
            Anonymous(Scored(ResolutionX, Dpi), Scored(ResolutionY, Dpi), ScoredText("QualitativeResolution", "ns:Glossy")),
            Anonymous(Scored(ResolutionX, Dpi)),
            Anonymous(Scored(ResolutionX, 0), Scored(ResolutionY, Dpi))));
        var resolutions = capabilities.PageResolutionCapability;

        await Assert.That(resolutions.Count).IsEqualTo(UsableResolutions);
        await Assert.That(resolutions[0].X).IsEqualTo(Dpi);
        await Assert.That(resolutions[0].Y).IsEqualTo(Dpi);
        await Assert.That(resolutions[0].QualitativeResolution).IsEqualTo(PageQualitativeResolution.High);
        await Assert.That(resolutions[1].QualitativeResolution).IsEqualTo(PageQualitativeResolution.Unknown);
    }

    /// <summary>Verifies the copy count needs a complete parameter definition.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CopyCountNeedsCompleteParameterDefinition()
    {
        var complete = Read(Parameter("JobCopiesAllDocuments", 1, MaxCopies, 1));
        var incomplete = Read($"<psf:ParameterDef name=\"psk:JobCopiesAllDocuments\">{FrameworkProperty("MaxValue", MaxCopies)}</psf:ParameterDef>");

        await Assert.That(complete.MaxCopyCount).IsEqualTo(MaxCopies);
        await Assert.That(incomplete.MaxCopyCount).IsNull();
    }

    /// <summary>Verifies the scaling range is the overlap of the parameter ranges the complete custom options refer to.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ScalingRangeComesFromReferencedParameters()
    {
        var custom = Option("Custom", Reference("ScaleWidth", ScaleWidthParameter), Reference("ScaleHeight", ScaleHeightParameter));
        var square = Option("CustomSquare", Reference("Scale", SquareScaleParameter));
        var widthOnly = Option("Custom", Reference("ScaleWidth", ScaleWidthParameter));
        var both = Read(
            Feature(ScalingFeature, Option("None"), custom, square) +
            Parameter(ScaleWidthParameter, 1, MaxScale, DefaultScale) +
            Parameter(ScaleHeightParameter, MinScale, WiderMaxScale, DefaultScale) +
            Parameter(SquareScaleParameter, WiderMinScale, WiderMaxScale, DefaultScale));
        var squareOnly = Read(Feature(ScalingFeature, square) + Parameter(SquareScaleParameter, MinScale, MaxScale, DefaultScale));
        var noCustom = Read(Feature(ScalingFeature, Option("None"), widthOnly));

        await Assert.That(both.PageScalingFactorRange!.MinimumScale).IsEqualTo(MinScale);
        await Assert.That(both.PageScalingFactorRange.MaximumScale).IsEqualTo(MaxScale);
        await Assert.That(squareOnly.PageScalingFactorRange!.ToString()).IsEqualTo(string.Create(CultureInfo.CurrentCulture, $"({MinScale}, {MaxScale})"));
        await Assert.That(noCustom.PageScalingFactorRange).IsNull();
        await Assert.That(static () => Read(Feature(ScalingFeature, Option("CustomSquare", Reference("Scale", SquareScaleParameter))))).Throws<FormatException>();
    }

    /// <summary>Verifies the pages per sheet options and the nested presentation directions are read.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PagesPerSheetAndDirectionsAreRead()
    {
        var capabilities = Read(Feature(
            "JobNUpAllDocumentsContiguously",
            Anonymous(Scored(PagesPerSheet, 1)),
            Anonymous(Scored(PagesPerSheet, TwoPages)),
            Anonymous(Scored(PagesPerSheet, TwoPages)),
            Anonymous(Scored(PagesPerSheet, 0)),
            Feature("PresentationDirection", Option("RightBottom"), Option("LeftTop"))));

        await Assert.That(capabilities.PagesPerSheetCapability).IsEquivalentTo([1, TwoPages]);
        await Assert.That(capabilities.PagesPerSheetDirectionCapability).IsEquivalentTo([PagesPerSheetDirection.RightBottom, PagesPerSheetDirection.LeftTop]);
    }

    /// <summary>Verifies the oriented page size and the printable area are converted to units of 1/96 inch.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ImageableSizeAndAreaAreConverted()
    {
        var area = Group(
            "ImageableArea",
            Property("OriginWidth", MarginMicrons),
            Property("OriginHeight", MarginMicrons),
            Property("ExtentWidth", A4WidthMicrons - MarginMicrons - MarginMicrons),
            Property("ExtentHeight", A4HeightMicrons - MarginMicrons - MarginMicrons));
        var size = Property("ImageableSizeWidth", A4WidthMicrons) + Property("ImageableSizeHeight", A4HeightMicrons);
        var full = Read(Group(ImageableSize, size, area));
        var sizeOnly = Read(Group(ImageableSize, size));
        var badArea = Read(Group(ImageableSize, size, Group("ImageableArea", Property("OriginWidth", 0))));
        var imageable = full.PageImageableArea!;

        await Assert.That(Math.Abs(full.OrientedPageMediaWidth!.Value - ToUnits(A4WidthMicrons))).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(full.OrientedPageMediaHeight!.Value - ToUnits(A4HeightMicrons))).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(imageable.OriginWidth - ToUnits(MarginMicrons))).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(imageable.OriginHeight - ToUnits(MarginMicrons))).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(imageable.ExtentWidth - ToUnits(A4WidthMicrons - MarginMicrons - MarginMicrons))).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(imageable.ExtentHeight - ToUnits(A4HeightMicrons - MarginMicrons - MarginMicrons))).IsLessThan(Tolerance);
        await Assert.That(imageable.ToString()).IsEqualTo(
            string.Create(CultureInfo.CurrentCulture, $"({imageable.OriginWidth}, {imageable.OriginHeight}), ({imageable.ExtentWidth}, {imageable.ExtentHeight})"));
        await Assert.That(sizeOnly.OrientedPageMediaWidth).IsNotNull();
        await Assert.That(sizeOnly.PageImageableArea).IsNull();
        await Assert.That(badArea.OrientedPageMediaWidth).IsNull();
    }

    /// <summary>Verifies documents that are not version 1 PrintCapabilities documents are rejected.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task InvalidDocumentsAreRejected()
    {
        const string Framework = "http://schemas.microsoft.com/windows/2003/08/printing/printschemaframework";
        const string WrongRoot = $"<psf:PrintTicket xmlns:psf=\"{Framework}\" version=\"1\"/>";
        const string NoVersion = $"<psf:PrintCapabilities xmlns:psf=\"{Framework}\"/>";
        const string BadVersion = $"<psf:PrintCapabilities xmlns:psf=\"{Framework}\" version=\"one\"/>";
        const string NewVersion = $"<psf:PrintCapabilities xmlns:psf=\"{Framework}\" version=\"2\"/>";
        const string DecimalVersion = $"<psf:PrintCapabilities xmlns:psf=\"{Framework}\" version=\"1.0\"/>";

        await Assert.That(static () => new PrintCapabilities(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ReadDocument(WrongRoot)).Throws<FormatException>();
        await Assert.That(static () => ReadDocument(NoVersion)).Throws<FormatException>();
        await Assert.That(static () => ReadDocument(BadVersion)).Throws<FormatException>();
        await Assert.That(static () => ReadDocument(NewVersion)).Throws<FormatException>();
        await Assert.That(static () => ReadDocument("<psf:PrintCapabilities")).Throws<FormatException>();
        await Assert.That(ReadDocument(DecimalVersion).CollationCapability.Count).IsEqualTo(0);
    }

    /// <summary>Converts a length in microns to units of 1/96 inch.</summary>
    /// <param name="microns">The length in microns.</param>
    /// <returns>The length in device-independent units.</returns>
    private static double ToUnits(int microns) => microns / MicronsPerInch * UnitsPerInch;

    /// <summary>Reads capabilities from the content of a PrintCapabilities root element.</summary>
    /// <param name="content">The elements below the root.</param>
    /// <returns>The capabilities.</returns>
    private static PrintCapabilities Read(string content) => ReadDocument(RootStart + content + RootEnd);

    /// <summary>Reads capabilities from a complete document.</summary>
    /// <param name="document">The document text.</param>
    /// <returns>The capabilities.</returns>
    private static PrintCapabilities ReadDocument(string document)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(document));
        return new(stream);
    }

    /// <summary>Writes a feature with a standard keyword name.</summary>
    /// <param name="name">The local name of the feature keyword.</param>
    /// <param name="content">The elements of the feature.</param>
    /// <returns>The feature element.</returns>
    private static string Feature(string name, params string[] content) => $"<psf:Feature name=\"psk:{name}\">{string.Concat(content)}</psf:Feature>";

    /// <summary>Writes an option with a standard keyword name.</summary>
    /// <param name="name">The local name of the option keyword.</param>
    /// <param name="content">The elements of the option.</param>
    /// <returns>The option element.</returns>
    private static string Option(string name, params string[] content) => $"<psf:Option name=\"psk:{name}\">{string.Concat(content)}</psf:Option>";

    /// <summary>Writes an option without a name.</summary>
    /// <param name="content">The elements of the option.</param>
    /// <returns>The option element.</returns>
    private static string Anonymous(params string[] content) => $"<psf:Option>{string.Concat(content)}</psf:Option>";

    /// <summary>Writes a scored property with an integer value.</summary>
    /// <param name="name">The local name of the property keyword.</param>
    /// <param name="value">The value.</param>
    /// <returns>The scored property element.</returns>
    private static string Scored(string name, int value) => ScoredText(name, value.ToString(CultureInfo.InvariantCulture));

    /// <summary>Writes a scored property with a text value.</summary>
    /// <param name="name">The local name of the property keyword.</param>
    /// <param name="value">The value text.</param>
    /// <returns>The scored property element.</returns>
    private static string Scored(string name, string value) => ScoredText(name, value);

    /// <summary>Writes a scored property with a text value.</summary>
    /// <param name="name">The local name of the property keyword.</param>
    /// <param name="value">The value text.</param>
    /// <returns>The scored property element.</returns>
    private static string ScoredText(string name, string value) => $"<psf:ScoredProperty name=\"psk:{name}\"><psf:Value>{value}</psf:Value></psf:ScoredProperty>";

    /// <summary>Writes a scored property that refers to a parameter.</summary>
    /// <param name="name">The local name of the property keyword.</param>
    /// <param name="parameter">The local name of the parameter keyword.</param>
    /// <returns>The scored property element.</returns>
    private static string Reference(string name, string parameter) => $"<psf:ScoredProperty name=\"psk:{name}\"><psf:ParameterRef name=\"psk:{parameter}\"/></psf:ScoredProperty>";

    /// <summary>Writes a property that groups other properties.</summary>
    /// <param name="name">The local name of the property keyword.</param>
    /// <param name="content">The grouped properties.</param>
    /// <returns>The property element.</returns>
    private static string Group(string name, params string[] content) => $"<psf:Property name=\"psk:{name}\">{string.Concat(content)}</psf:Property>";

    /// <summary>Writes a property with a standard keyword name and an integer value.</summary>
    /// <param name="name">The local name of the property keyword.</param>
    /// <param name="value">The value.</param>
    /// <returns>The property element.</returns>
    private static string Property(string name, int value) => string.Create(CultureInfo.InvariantCulture, $"<psf:Property name=\"psk:{name}\"><psf:Value>{value}</psf:Value></psf:Property>");

    /// <summary>Writes a property with a framework name and an integer value.</summary>
    /// <param name="name">The local name of the framework property.</param>
    /// <param name="value">The value.</param>
    /// <returns>The property element.</returns>
    private static string FrameworkProperty(string name, int value) => string.Create(CultureInfo.InvariantCulture, $"<psf:Property name=\"psf:{name}\"><psf:Value>{value}</psf:Value></psf:Property>");

    /// <summary>Writes a complete integer parameter definition.</summary>
    /// <param name="name">The local name of the parameter keyword.</param>
    /// <param name="minimum">The smallest value.</param>
    /// <param name="maximum">The largest value.</param>
    /// <param name="standard">The default value.</param>
    /// <returns>The parameter definition element.</returns>
    private static string Parameter(string name, int minimum, int maximum, int standard) =>
        $"<psf:ParameterDef name=\"psk:{name}\">{FrameworkProperty("MinValue", minimum)}{FrameworkProperty("MaxValue", maximum)}{FrameworkProperty("DefaultValue", standard)}</psf:ParameterDef>";
}

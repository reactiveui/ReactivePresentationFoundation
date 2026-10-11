// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from pinned dotnet/wpf 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Xml;
using CollationValue = System.Printing.Collation;
using DeviceFontSubstitutionValue = System.Printing.DeviceFontSubstitution;
using DuplexingValue = System.Printing.Duplexing;
using InputBinValue = System.Printing.InputBin;
using OutputColorValue = System.Printing.OutputColor;
using OutputQualityValue = System.Printing.OutputQuality;
using PageBorderlessValue = System.Printing.PageBorderless;
using PageMediaTypeValue = System.Printing.PageMediaType;
using PageOrderValue = System.Printing.PageOrder;
using PageOrientationValue = System.Printing.PageOrientation;
using PageQualitativeResolutionValue = System.Printing.PageQualitativeResolution;
using PagesPerSheetDirectionValue = System.Printing.PagesPerSheetDirection;
using PhotoPrintingIntentValue = System.Printing.PhotoPrintingIntent;
using StaplingValue = System.Printing.Stapling;
using TrueTypeFontModeValue = System.Printing.TrueTypeFontMode;

namespace System.Printing;

/// <summary>Stores and serializes an XML PrintTicket.</summary>
/// <remarks>
/// This initial portable implementation supports XML loading, preservation, validation,
/// cloning, serialization, and supported strongly typed printing settings.
/// </remarks>
public sealed partial class PrintTicket : INotifyPropertyChanged
{
    /// <summary>The Print Schema framework namespace.</summary>
    private const string FrameworkNamespace = "http://schemas.microsoft.com/windows/2003/08/printing/printschemaframework";

    /// <summary>The standard printing keywords namespace.</summary>
    private const string KeywordNamespace = "http://schemas.microsoft.com/windows/2003/08/printing/printschemakeywords";

    /// <summary>The XML Schema instance namespace.</summary>
    private const string InstanceNamespace = "http://www.w3.org/2001/XMLSchema-instance";

    /// <summary>The XML Schema namespace.</summary>
    private const string SchemaNamespace = "http://www.w3.org/2001/XMLSchema";

    /// <summary>The output color feature keyword.</summary>
    private const string OutputColorFeature = "PageOutputColor";

    /// <summary>The document collating feature keyword.</summary>
    private const string CollationFeature = "DocumentCollate";

    /// <summary>The job duplexing feature keyword.</summary>
    private const string DuplexingFeature = "JobDuplexAllDocumentsContiguously";

    /// <summary>The output quality feature keyword.</summary>
    private const string OutputQualityFeature = "PageOutputQuality";

    /// <summary>The device font substitution feature keyword.</summary>
    private const string DeviceFontFeature = "PageDeviceFontSubstitution";

    /// <summary>The page order feature keyword.</summary>
    private const string PageOrderFeature = "JobPageOrder";

    /// <summary>The photo printing intent feature keyword.</summary>
    private const string PhotoIntentFeature = "PagePhotoPrintingIntent";

    /// <summary>The stapling feature keyword.</summary>
    private const string StaplingFeature = "JobStapleAllDocuments";

    /// <summary>The TrueType font handling feature keyword.</summary>
    private const string TrueTypeFeature = "PageTrueTypeFontMode";

    /// <summary>The job-scoped input bin feature keyword.</summary>
    private const string JobInputBinFeature = "JobInputBin";

    /// <summary>The document-scoped input bin feature keyword.</summary>
    private const string DocumentInputBinFeature = "DocumentInputBin";

    /// <summary>The page-scoped input bin feature keyword.</summary>
    private const string PageInputBinFeature = "PageInputBin";

    /// <summary>The job copy count parameter keyword.</summary>
    private const string CopyCountParameter = "JobCopiesAllDocuments";

    /// <summary>The framework parameter initializer element.</summary>
    private const string ParameterElement = "ParameterInit";

    /// <summary>The framework parameter value element.</summary>
    private const string ValueElement = "Value";

    /// <summary>The XML Schema integer type.</summary>
    private const string IntegerSchemaType = "integer";

    /// <summary>The page scaling feature keyword.</summary>
    private const string ScalingFeature = "PageScaling";

    /// <summary>The uniform scaling parameter keyword.</summary>
    private const string ScalingParameter = "PageScalingScale";

    /// <summary>The horizontal scaling parameter keyword.</summary>
    private const string ScalingWidthParameter = "PageScalingScaleWidth";

    /// <summary>The vertical scaling parameter keyword.</summary>
    private const string ScalingHeightParameter = "PageScalingScaleHeight";

    /// <summary>The scored property element name.</summary>
    private const string ScoredPropertyElement = "ScoredProperty";

    /// <summary>The parameter reference element name.</summary>
    private const string ParameterReferenceElement = "ParameterRef";

    /// <summary>The uniform scaling option keyword.</summary>
    private const string SquareScalingOption = "CustomSquare";

    /// <summary>The uniform scaling scored property keyword.</summary>
    private const string ScaleProperty = "Scale";

    /// <summary>The positive-value validation message from WPF.</summary>
    private const string PositiveValueMessage = "Value must be positive.";

    /// <summary>The job N-up feature keyword.</summary>
    private const string NUpFeature = "JobNUpAllDocumentsContiguously";

    /// <summary>The nested N-up presentation direction feature keyword.</summary>
    private const string DirectionFeature = "PresentationDirection";

    /// <summary>The horizontal resolution scored property keyword.</summary>
    private const string ResolutionXProperty = "ResolutionX";

    /// <summary>The vertical resolution scored property keyword.</summary>
    private const string ResolutionYProperty = "ResolutionY";

    /// <summary>The qualitative resolution scored property keyword.</summary>
    private const string ResolutionQualityProperty = "QualitativeResolution";

    /// <summary>The framework feature element name.</summary>
    private const string FeatureElement = "Feature";

    /// <summary>The framework option element name.</summary>
    private const string OptionElement = "Option";

    /// <summary>The common standard option for disabling a feature.</summary>
    private const string NoneOption = "None";

    /// <summary>Pending setters, applied in assignment order when XML is requested.</summary>
    private readonly Dictionary<string, object?> _setterCache = [];

    /// <summary>The preserved ticket document.</summary>
    private readonly XmlDocument _document = new();

    /// <summary>Initializes a new instance of the <see cref="PrintTicket"/> class with no settings.</summary>
    public PrintTicket() => _document.LoadXml(
        "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
        "<psf:PrintTicket xmlns:psf=\"" + FrameworkNamespace +
        "\" xmlns:psk=\"" + KeywordNamespace +
        "\" xmlns:xsi=\"" + InstanceNamespace +
        "\" xmlns:xsd=\"" + SchemaNamespace + "\" version=\"1\"></psf:PrintTicket>");

    /// <summary>Initializes a new instance of the <see cref="PrintTicket"/> class from XML.</summary>
    /// <param name="xmlStream">The input XML stream, read from its current position.</param>
    /// <exception cref="ArgumentNullException">The input stream is null.</exception>
    /// <exception cref="FormatException">The stream does not contain a well-formed PrintTicket.</exception>
    public PrintTicket(Stream xmlStream)
    {
        ArgumentNullException.ThrowIfNull(xmlStream);
        try
        {
            _document.Load(xmlStream);
            if (_document.FirstChild is XmlDeclaration declaration)
            {
                declaration.Encoding = "UTF-8";
            }
            else
            {
                _ = _document.InsertBefore(_document.CreateXmlDeclaration("1.0", "UTF-8", null), _document.DocumentElement);
            }
        }
        catch (XmlException exception)
        {
            throw InvalidXml(exception.Message, exception);
        }

        ValidateRoot();
        AddNamespace("psk", KeywordNamespace);
        AddNamespace("xsi", InstanceNamespace);
        AddNamespace("xsd", SchemaNamespace);
    }

    /// <summary>Occurs whenever a supported setting is assigned, including repeated values.</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets or sets whether the document's output is collated.</summary>
    public Collation? Collation
    {
        get => (Collation?)GetSetting(CollationFeature);
        set => SetSetting(CollationFeature, (int?)value, (int)CollationValue.Uncollated, nameof(Collation));
    }

    /// <summary>Gets or sets a positive number of copies, or null to remove the setting.</summary>
    public int? CopyCount
    {
        get => ReadParameter(CopyCountParameter);
        set
        {
            if (value is <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), PositiveValueMessage);
            }

            WriteParameter(CopyCountParameter, value);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CopyCount)));
        }
    }

    /// <summary>Gets or sets whether device fonts substitute for computer fonts.</summary>
    public DeviceFontSubstitution? DeviceFontSubstitution
    {
        get => (DeviceFontSubstitution?)GetSetting(DeviceFontFeature);
        set => SetSetting(DeviceFontFeature, (int?)value, (int)DeviceFontSubstitutionValue.On, nameof(DeviceFontSubstitution));
    }

    /// <summary>Gets or sets whether and how sheets are printed on both sides.</summary>
    public Duplexing? Duplexing
    {
        get => (Duplexing?)GetSetting(DuplexingFeature);
        set => SetSetting(DuplexingFeature, (int?)value, (int)DuplexingValue.TwoSidedLongEdge, nameof(Duplexing));
    }

    /// <summary>Gets or sets the input bin, reading job, document, then page scope in priority order.</summary>
    /// <remarks>Assignments set job scope and clear document and page scope settings when serialized.</remarks>
    public InputBin? InputBin
    {
        get => (InputBin?)(GetSetting(JobInputBinFeature) ?? GetSetting(DocumentInputBinFeature) ?? GetSetting(PageInputBinFeature));
        set => SetSetting(JobInputBinFeature, (int?)value, (int)InputBinValue.Manual, nameof(InputBin));
    }

    /// <summary>Gets or sets how the printer handles color.</summary>
    public OutputColor? OutputColor
    {
        get => (OutputColor?)GetSetting(OutputColorFeature);
        set => SetSetting(OutputColorFeature, (int?)value, (int)OutputColorValue.Monochrome, nameof(OutputColor));
    }

    /// <summary>Gets or sets the requested output quality.</summary>
    public OutputQuality? OutputQuality
    {
        get => (OutputQuality?)GetSetting(OutputQualityFeature);
        set => SetSetting(OutputQualityFeature, (int?)value, (int)OutputQualityValue.Text, nameof(OutputQuality));
    }

    /// <summary>Gets or sets whether the page is printed without borders.</summary>
    public PageBorderless? PageBorderless
    {
        get => (PageBorderless?)GetSetting(nameof(PageBorderless));
        set => SetSetting(nameof(PageBorderless), (int?)value, (int)PageBorderlessValue.None, nameof(PageBorderless));
    }

    /// <summary>Gets or sets the printing medium type.</summary>
    public PageMediaType? PageMediaType
    {
        get => (PageMediaType?)GetSetting(nameof(PageMediaType));
        set => SetSetting(nameof(PageMediaType), (int?)value, (int)PageMediaTypeValue.None, nameof(PageMediaType));
    }

    /// <summary>Gets or sets the page orientation.</summary>
    public PageOrientation? PageOrientation
    {
        get => (PageOrientation?)GetSetting(nameof(PageOrientation));
        set => SetSetting(nameof(PageOrientation), (int?)value, (int)PageOrientationValue.ReversePortrait, nameof(PageOrientation));
    }

    /// <summary>Gets or sets the order in which pages are printed.</summary>
    public PageOrder? PageOrder
    {
        get => (PageOrder?)GetSetting(PageOrderFeature);
        set => SetSetting(PageOrderFeature, (int?)value, (int)PageOrderValue.Reverse, nameof(PageOrder));
    }

    /// <summary>Gets or sets numeric resolution, qualitative resolution, or both.</summary>
    /// <remarks>The assigned object is returned until serialization applies the deferred change.</remarks>
    public PageResolution? PageResolution
    {
        get => _setterCache.TryGetValue(nameof(PageResolution), out var cached) ? (PageResolution?)cached : ReadResolution();
        set
        {
            if (value is not null)
            {
                ValidateResolution(value);
            }

            _ = _setterCache.Remove(nameof(PageResolution));
            _setterCache.Add(nameof(PageResolution), value);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PageResolution)));
        }
    }

    /// <summary>Gets or sets the positive page scaling percentage.</summary>
    /// <remarks>Assignments immediately replace existing scaling settings with uniform custom scaling.</remarks>
    public int? PageScalingFactor
    {
        get => ReadScalingFactor();
        set
        {
            if (value is <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), PositiveValueMessage);
            }

            WriteScalingFactor(value);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PageScalingFactor)));
        }
    }

    /// <summary>Gets or sets a positive number of logical pages printed on each physical sheet.</summary>
    /// <remarks>Assignments update XML immediately; clearing removes the whole N-up feature.</remarks>
    public int? PagesPerSheet
    {
        get => ReadPagesPerSheet();
        set
        {
            if (value is <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), PositiveValueMessage);
            }

            WritePagesPerSheet(value);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PagesPerSheet)));
        }
    }

    /// <summary>Gets or sets the order in which logical pages fill each sheet.</summary>
    /// <remarks>Assignments are deferred until serialization; clearing preserves the numeric N-up setting.</remarks>
    public PagesPerSheetDirection? PagesPerSheetDirection
    {
        get => (PagesPerSheetDirection?)GetSetting(NUpFeature);
        set => SetSetting(NUpFeature, (int?)value, (int)PagesPerSheetDirectionValue.TopLeft, nameof(PagesPerSheetDirection));
    }

    /// <summary>Gets or sets the intended photographic output quality.</summary>
    public PhotoPrintingIntent? PhotoPrintingIntent
    {
        get => (PhotoPrintingIntent?)GetSetting(PhotoIntentFeature);
        set => SetSetting(PhotoIntentFeature, (int?)value, (int)PhotoPrintingIntentValue.PhotoStandard, nameof(PhotoPrintingIntent));
    }

    /// <summary>Gets or sets how the printed output is stapled.</summary>
    public Stapling? Stapling
    {
        get => (Stapling?)GetSetting(StaplingFeature);
        set => SetSetting(StaplingFeature, (int?)value, (int)StaplingValue.None, nameof(Stapling));
    }

    /// <summary>Gets or sets how TrueType fonts are sent to the printer.</summary>
    public TrueTypeFontMode? TrueTypeFontMode
    {
        get => (TrueTypeFontMode?)GetSetting(TrueTypeFeature);
        set => SetSetting(TrueTypeFeature, (int?)value, (int)TrueTypeFontModeValue.RenderAsBitmap, nameof(TrueTypeFontMode));
    }

    /// <summary>Creates an independent copy of this ticket.</summary>
    /// <returns>The copied ticket.</returns>
    public PrintTicket Clone()
    {
        using var xmlStream = GetXmlStream();
        return new(xmlStream);
    }

    /// <summary>Gets the ticket XML in a new writable stream positioned at its start.</summary>
    /// <returns>An independent UTF-8 XML stream with a publicly accessible backing buffer.</returns>
    public MemoryStream GetXmlStream()
    {
        ApplySettings();
        var stream = new MemoryStream();
        _document.Save(stream);
        stream.Position = 0;
        return stream;
    }

    /// <summary>Saves the ticket at the current position of the specified stream.</summary>
    /// <param name="outStream">The output stream; its position is not reset.</param>
    public void SaveTo(Stream outStream)
    {
        ApplySettings();
        ArgumentNullException.ThrowIfNull(outStream);
        _document.Save(outStream);
    }

    /// <summary>Finds the first standard option, preserving other children.</summary>
    /// <param name="feature">The feature element.</param>
    /// <returns>The first option or null.</returns>
    private static XmlElement? FindOption(XmlElement feature)
    {
        foreach (XmlNode node in feature.ChildNodes)
        {
            if (node is XmlElement element && element.LocalName == OptionElement && element.NamespaceURI == FrameworkNamespace)
            {
                return element;
            }
        }

        return null;
    }

    /// <summary>Parses the first standard Value element's first text child as a positive integer.</summary>
    /// <param name="parent">The parameter or scored property.</param>
    /// <returns>The positive value or null for absent or malformed content.</returns>
    private static int? ReadPositiveValue(XmlElement parent)
    {
        var value = ReadIntegerValue(parent);
        return value > 0 ? value : null;
    }

    /// <summary>Reads the first Value text as an XML integer without discarding nonpositive values.</summary>
    /// <param name="parent">The parameter or scored property.</param>
    /// <returns>The parsed integer or null for absent or malformed content.</returns>
    private static int? ReadIntegerValue(XmlElement parent)
    {
        foreach (XmlNode node in parent.ChildNodes)
        {
            if (node is not XmlElement element || element.LocalName != ValueElement || element.NamespaceURI != FrameworkNamespace)
            {
                continue;
            }

            if (element.FirstChild is not XmlText text)
            {
                return null;
            }

            try
            {
                return XmlConvert.ToInt32(text.Value!);
            }
            catch (FormatException)
            {
                return null;
            }
            catch (OverflowException)
            {
                return null;
            }
        }

        return null;
    }

    /// <summary>Creates a PrintTicket format exception.</summary>
    /// <param name="detail">The validation error.</param>
    /// <param name="innerException">The parser exception, when present.</param>
    /// <returns>The formatted exception.</returns>
    private static FormatException InvalidXml(string detail, Exception? innerException = null) =>
        new($"PrintTicket XML is not well-formed. {detail}", innerException);

    /// <summary>Gets standard qualitative resolution names in enum order, excluding Unknown.</summary>
    /// <returns>The standard quality names.</returns>
    private static string[] ResolutionQualityNames() => ["Default", "Draft", "High", "Normal", "Other"];

    /// <summary>Validates the resolution components before caching an assignment.</summary>
    /// <param name="value">The proposed resolution.</param>
    private static void ValidateResolution(PageResolution value)
    {
        if (value.QualitativeResolution is null && (value.X is null || value.Y is null))
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }

        if (value.QualitativeResolution is < PageQualitativeResolutionValue.Unknown or > PageQualitativeResolutionValue.Other)
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }

        if (value.X is not <= 0 && value.Y is not <= 0)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(value), PositiveValueMessage);
    }

    /// <summary>Checks recognized root children without rejecting private extensions.</summary>
    /// <param name="root">The ticket root.</param>
    private static void ValidateChildren(XmlElement root)
    {
        for (var child = root.FirstChild; child is not null; child = child.NextSibling)
        {
            if (child.NamespaceURI != FrameworkNamespace)
            {
                continue;
            }

            if (child is not XmlElement element || child.LocalName is not (FeatureElement or ParameterElement or "Property"))
            {
                throw InvalidXml($"'{child.Name}' is not a valid child element of root element.");
            }

            if (element.GetAttribute("name", string.Empty).Length == 0)
            {
                throw InvalidXml($"'{child.Name}' child element of root element is missing the required 'name' attribute.");
            }
        }
    }

    /// <summary>Gets the standard options in enum order without runtime enum reflection.</summary>
    /// <param name="featureName">The supported standard feature name.</param>
    /// <returns>The option local names excluding Unknown.</returns>
    private static string[] GetOptions(string featureName) => featureName switch
    {
        CollationFeature => ["Collated", "Uncollated"],
        DeviceFontFeature => ["Off", "On"],
        DuplexingFeature => ["OneSided", "TwoSidedShortEdge", "TwoSidedLongEdge"],
        JobInputBinFeature or DocumentInputBinFeature or PageInputBinFeature => ["AutoSelect", "Cassette", "Tractor", "AutoSheetFeeder", "Manual"],
        NUpFeature => ["RightBottom", "BottomRight", "LeftBottom", "BottomLeft", "RightTop", "TopRight", "LeftTop", "TopLeft"],
        OutputColorFeature => ["Color", "Grayscale", "Monochrome"],
        OutputQualityFeature => ["Automatic", "Draft", "Fax", "High", "Normal", "Photographic", "Text"],
        nameof(PageBorderless) => ["Borderless", NoneOption],
        PageOrderFeature => ["Standard", "Reverse"],
        PhotoIntentFeature => [NoneOption, "PhotoBest", "PhotoDraft", "PhotoStandard"],
        StaplingFeature =>
        [
            "SaddleStitch", "StapleBottomLeft", "StapleBottomRight", "StapleDualLeft", "StapleDualRight", "StapleDualTop",
            "StapleDualBottom", "StapleTopLeft", "StapleTopRight", NoneOption,
        ],
        TrueTypeFeature => ["Automatic", "DownloadAsOutlineFont", "DownloadAsRasterFont", "DownloadAsNativeTrueTypeFont", "RenderAsBitmap"],
        nameof(PageMediaType) =>
        [
            "AutoSelect", "Archival", "BackPrintFilm", "Bond", "CardStock", "Continuous", "EnvelopePlain", "EnvelopeWindow",
            "Fabric", "HighResolution", "Label", "MultiLayerForm", "MultiPartForm", "Photographic", "PhotographicFilm",
            "PhotographicGlossy", "PhotographicHighGloss", "PhotographicMatte", "PhotographicSatin", "PhotographicSemiGloss",
            "Plain", "Screen", "ScreenPaged", "Stationery", "TabStockFull", "TabStockPreCut", "Transparency", "TShirtTransfer", NoneOption,
        ],
        _ => ["Landscape", "Portrait", "ReverseLandscape", "ReversePortrait"],
    };

    /// <summary>Finds a direct framework child, optionally matching a standard qualified name.</summary>
    /// <param name="parent">The parent element.</param>
    /// <param name="elementName">The framework element name.</param>
    /// <param name="keyword">The optional standard keyword.</param>
    /// <returns>The first matching element or null.</returns>
    private XmlElement? FindSchemaChild(XmlElement parent, string elementName, string? keyword = null)
    {
        foreach (XmlNode node in parent.ChildNodes)
        {
            if (node is XmlElement element && element.LocalName == elementName && element.NamespaceURI == FrameworkNamespace &&
                (keyword is null || (IsKeyword(element.GetAttribute("name"), out var localName) && localName == keyword)))
            {
                return element;
            }
        }

        return null;
    }

    /// <summary>Reads the pending setting or the first XML option.</summary>
    /// <param name="featureName">The standard feature name.</param>
    /// <returns>The enum value, or null for an unspecified feature.</returns>
    private int? GetSetting(string featureName) =>
        _setterCache.TryGetValue(featureName, out var cached) ? (int?)cached : GetXmlSetting(featureName);

    /// <summary>Reads a feature's first option directly from the persisted XML.</summary>
    /// <param name="featureName">The standard feature name.</param>
    /// <returns>The parsed enum value or null for an unspecified feature.</returns>
    private int? GetXmlSetting(string featureName)
    {
        var feature = FindFeature(featureName);
        if (featureName == NUpFeature && feature is not null)
        {
            feature = FindSchemaChild(feature, FeatureElement, DirectionFeature);
        }

        var option = feature is null ? null : FindOption(feature);
        if (option is null)
        {
            return null;
        }

        var name = option.GetAttribute("name");
        return IsKeyword(name, out var localName) ? Array.IndexOf(GetOptions(featureName), localName) + 1 : 0;
    }

    /// <summary>Validates and caches a setting before notifying listeners.</summary>
    /// <param name="featureName">The standard feature name.</param>
    /// <param name="value">The enum value or null.</param>
    /// <param name="maximum">The last defined enum value.</param>
    /// <param name="propertyName">The public property name.</param>
    private void SetSetting(string featureName, int? value, int maximum, string propertyName)
    {
        if (value is < 0 || value > maximum)
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }

        _ = _setterCache.Remove(featureName);
        _setterCache.Add(featureName, value);
        if (featureName == JobInputBinFeature)
        {
            _ = _setterCache.Remove(DocumentInputBinFeature);
            _setterCache.Add(DocumentInputBinFeature, null);
            _ = _setterCache.Remove(PageInputBinFeature);
            _setterCache.Add(PageInputBinFeature, null);
        }

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>Applies pending assignments, treating Unknown as a serialization no-op.</summary>
    private void ApplySettings()
    {
        foreach (var (name, cached) in _setterCache)
        {
            if (name == nameof(PageResolution))
            {
                WriteResolution((PageResolution?)cached);
                continue;
            }

            if (name == nameof(PageMediaSize))
            {
                WriteMediaSize((PageMediaSize?)cached);
                continue;
            }

            ApplyEnumSetting(name, (int?)cached);
        }

        _setterCache.Clear();
    }

    /// <summary>Applies a standard enum assignment while preserving equal XML values.</summary>
    /// <param name="name">The root feature keyword.</param>
    /// <param name="value">The assigned enum value or null.</param>
    private void ApplyEnumSetting(string name, int? value)
    {
        if (value == 0 || (value is not null && GetXmlSetting(name) == value))
        {
            return;
        }

        if (value is null)
        {
            ClearEnumSetting(name);
            return;
        }

        var feature = FindFeature(name);
        if (feature is null)
        {
            feature = _document.CreateElement(_document.DocumentElement!.Prefix, FeatureElement, FrameworkNamespace);
            feature.SetAttribute(nameof(name), KeywordQName(name));
            _ = _document.DocumentElement.AppendChild(feature);
        }

        if (name == NUpFeature)
        {
            feature = FindSchemaChild(feature, FeatureElement, DirectionFeature) ?? AppendSchemaElement(feature, FeatureElement, DirectionFeature);
        }

        var option = FindOption(feature);
        if (option is null)
        {
            option = _document.CreateElement(_document.DocumentElement!.Prefix, OptionElement, FrameworkNamespace);
            _ = feature.AppendChild(option);
        }

        var options = GetOptions(name);
        option.SetAttribute(nameof(name), KeywordQName(options[value.Value - 1]));
    }

    /// <summary>Clears a root enum feature, or just the nested N-up direction feature.</summary>
    /// <param name="featureName">The standard root feature keyword.</param>
    private void ClearEnumSetting(string featureName)
    {
        var feature = FindFeature(featureName);
        if (featureName == NUpFeature)
        {
            ClearDirection(feature);
            return;
        }

        while (feature is not null)
        {
            _ = _document.DocumentElement!.RemoveChild(feature);
            feature = FindFeature(featureName);
        }
    }

    /// <summary>Removes all standard nested direction features from the first N-up feature.</summary>
    /// <param name="feature">The first N-up feature, or null.</param>
    private void ClearDirection(XmlElement? feature)
    {
        if (feature is null)
        {
            return;
        }

        var direction = FindSchemaChild(feature, FeatureElement, DirectionFeature);
        while (direction is not null)
        {
            _ = feature.RemoveChild(direction);
            direction = FindSchemaChild(feature, FeatureElement, DirectionFeature);
        }
    }

    /// <summary>Finds the first standard feature by its qualified name.</summary>
    /// <param name="featureName">The standard feature local name.</param>
    /// <returns>The feature or null.</returns>
    private XmlElement? FindFeature(string featureName)
    {
        foreach (XmlNode node in _document.DocumentElement!.ChildNodes)
        {
            if (node is XmlElement element && element.LocalName == FeatureElement && element.NamespaceURI == FrameworkNamespace &&
                IsKeyword(element.GetAttribute("name"), out var localName) && localName == featureName)
            {
                return element;
            }
        }

        return null;
    }

    /// <summary>Finds the first standard parameter initializer.</summary>
    /// <param name="parameterName">The standard parameter keyword.</param>
    /// <returns>The parameter element or null.</returns>
    private XmlElement? FindParameter(string parameterName)
    {
        foreach (XmlNode node in _document.DocumentElement!.ChildNodes)
        {
            if (node is XmlElement element && element.LocalName == ParameterElement && element.NamespaceURI == FrameworkNamespace &&
                IsKeyword(element.GetAttribute("name"), out var localName) && localName == parameterName)
            {
                return element;
            }
        }

        return null;
    }

    /// <summary>Reads the first Value element's first text node as a positive XML integer.</summary>
    /// <param name="parameterName">The standard parameter keyword.</param>
    /// <returns>The positive integer or null for absent or invalid content.</returns>
    private int? ReadParameter(string parameterName)
    {
        var parameter = FindParameter(parameterName);
        return parameter is null ? null : ReadPositiveValue(parameter);
    }

    /// <summary>Reads the first option's standard PagesPerSheet scored property.</summary>
    /// <returns>The positive logical page count or null.</returns>
    private int? ReadPagesPerSheet()
    {
        var feature = FindFeature(NUpFeature);
        var option = feature is null ? null : FindOption(feature);
        var property = option is null ? null : FindSchemaChild(option, ScoredPropertyElement, nameof(PagesPerSheet));
        return property is null ? null : ReadPositiveValue(property);
    }

    /// <summary>Immediately updates the numeric N-up setting without flushing pending direction assignments.</summary>
    /// <param name="value">The positive page count, or null to remove all standard N-up features.</param>
    private void WritePagesPerSheet(int? value)
    {
        var feature = FindFeature(NUpFeature);
        if (value is null)
        {
            while (feature is not null)
            {
                _ = _document.DocumentElement!.RemoveChild(feature);
                feature = FindFeature(NUpFeature);
            }

            return;
        }

        if (ReadPagesPerSheet() == value)
        {
            return;
        }

        feature ??= AppendSchemaElement(_document.DocumentElement!, FeatureElement, NUpFeature);
        var option = FindOption(feature);
        if (option is null)
        {
            option = _document.CreateElement(_document.DocumentElement!.Prefix, OptionElement, FrameworkNamespace);
            _ = feature.AppendChild(option);
        }

        var property = FindSchemaChild(option, ScoredPropertyElement, nameof(PagesPerSheet));
        while (property is not null)
        {
            _ = option.RemoveChild(property);
            property = FindSchemaChild(option, ScoredPropertyElement, nameof(PagesPerSheet));
        }

        property = AppendSchemaElement(option, ScoredPropertyElement, nameof(PagesPerSheet));
        var valueElement = _document.CreateElement(_document.DocumentElement!.Prefix, ValueElement, FrameworkNamespace);
        var schemaPrefix = _document.DocumentElement.GetPrefixOfNamespace(SchemaNamespace);
        _ = valueElement.SetAttribute("type", InstanceNamespace, schemaPrefix is null ? IntegerSchemaType : $"{schemaPrefix}:integer");
        valueElement.InnerText = value.Value.ToString(CultureInfo.InvariantCulture);
        _ = property.AppendChild(valueElement);
    }

    /// <summary>Immediately updates a positive integer parameter without flushing pending enum setters.</summary>
    /// <param name="parameterName">The standard parameter keyword.</param>
    /// <param name="value">The positive count, or null to remove all matching parameters.</param>
    private void WriteParameter(string parameterName, int? value)
    {
        var parameter = FindParameter(parameterName);
        if (value is null)
        {
            while (parameter is not null)
            {
                _ = _document.DocumentElement!.RemoveChild(parameter);
                parameter = FindParameter(parameterName);
            }

            return;
        }

        if (ReadParameter(parameterName) == value)
        {
            return;
        }

        if (parameter is null)
        {
            parameter = _document.CreateElement(_document.DocumentElement!.Prefix, ParameterElement, FrameworkNamespace);
            parameter.SetAttribute("name", KeywordQName(parameterName));
            _ = _document.DocumentElement.AppendChild(parameter);
        }

        for (var child = parameter.FirstChild; child is not null;)
        {
            var next = child.NextSibling;
            if (child.LocalName == ValueElement && child.NamespaceURI == FrameworkNamespace)
            {
                _ = parameter.RemoveChild(child);
            }

            child = next;
        }

        var valueElement = _document.CreateElement(_document.DocumentElement!.Prefix, ValueElement, FrameworkNamespace);
        var schemaPrefix = _document.DocumentElement.GetPrefixOfNamespace(SchemaNamespace);
        _ = valueElement.SetAttribute("type", InstanceNamespace, schemaPrefix is null ? IntegerSchemaType : $"{schemaPrefix}:integer");
        valueElement.InnerText = value.Value.ToString(CultureInfo.InvariantCulture);
        _ = parameter.AppendChild(valueElement);
    }

    /// <summary>Reads uniform scaling, or the width of a nonuniform custom scale, through the standard parameter reference.</summary>
    /// <returns>The positive percentage or null.</returns>
    private int? ReadScalingFactor()
    {
        var feature = FindFeature(ScalingFeature);
        var option = feature is null ? null : FindOption(feature);
        if (option is null || !IsKeyword(option.GetAttribute("name"), out var optionName))
        {
            return null;
        }

        var propertyName = optionName switch
        {
            SquareScalingOption => ScaleProperty,
            "Custom" => "ScaleWidth",
            _ => null,
        };
        if (propertyName is null)
        {
            return null;
        }

        var expectedParameter = optionName == SquareScalingOption ? ScalingParameter : ScalingWidthParameter;
        return ReadReferencedParameter(option, propertyName, expectedParameter);
    }

    /// <summary>Reads a positive integer only when a scored property references the expected standard parameter.</summary>
    /// <param name="option">The option element.</param>
    /// <param name="propertyName">The standard scored property keyword.</param>
    /// <param name="expectedParameter">The required parameter keyword.</param>
    /// <returns>The positive referenced value or null.</returns>
    private int? ReadReferencedParameter(XmlElement option, string propertyName, string expectedParameter)
    {
        var property = FindSchemaChild(option, ScoredPropertyElement, propertyName);
        var reference = property is null ? null : FindSchemaChild(property, ParameterReferenceElement);
        return reference is not null && IsKeyword(reference.GetAttribute("name"), out var parameterName) && parameterName == expectedParameter
            ? ReadParameter(expectedParameter)
            : null;
    }

    /// <summary>Replaces all standard scaling features and parameters immediately.</summary>
    /// <param name="value">The positive uniform scale, or null to clear scaling.</param>
    private void WriteScalingFactor(int? value)
    {
        var feature = FindFeature(ScalingFeature);
        while (feature is not null)
        {
            _ = _document.DocumentElement!.RemoveChild(feature);
            feature = FindFeature(ScalingFeature);
        }

        WriteParameter(ScalingWidthParameter, null);
        WriteParameter(ScalingHeightParameter, null);
        WriteParameter(ScalingParameter, null);
        if (value is null)
        {
            return;
        }

        feature = AppendSchemaElement(_document.DocumentElement!, FeatureElement, ScalingFeature);
        var option = AppendSchemaElement(feature, OptionElement, SquareScalingOption);
        var property = AppendSchemaElement(option, ScoredPropertyElement, ScaleProperty);
        _ = AppendSchemaElement(property, ParameterReferenceElement, ScalingParameter);
        WriteParameter(ScalingParameter, value);
    }

    /// <summary>Reads numeric and qualitative resolution from the first standard option.</summary>
    /// <returns>A fresh resolution snapshot, or null when no usable setting exists.</returns>
    private PageResolution? ReadResolution()
    {
        var feature = FindFeature(nameof(PageResolution));
        var option = feature is null ? null : FindOption(feature);
        if (option is null)
        {
            return null;
        }

        var horizontalProperty = FindSchemaChild(option, ScoredPropertyElement, ResolutionXProperty);
        var verticalProperty = FindSchemaChild(option, ScoredPropertyElement, ResolutionYProperty);
        var x = horizontalProperty is null ? null : ReadPositiveValue(horizontalProperty);
        var y = verticalProperty is null ? null : ReadPositiveValue(verticalProperty);
        var quality = ReadResolutionQuality(option);
        if (x is not null && y is not null)
        {
            return quality is null ? new(x.Value, y.Value) : new(x.Value, y.Value, quality.Value);
        }

        return quality is null ? null : new(quality.Value);
    }

    /// <summary>Reads the first qualitative scored value, reporting private or unrecognized QNames as Unknown.</summary>
    /// <param name="option">The resolution option.</param>
    /// <returns>The standard quality, Unknown, or null for an unspecified value.</returns>
    private PageQualitativeResolution? ReadResolutionQuality(XmlElement option)
    {
        var property = FindSchemaChild(option, ScoredPropertyElement, ResolutionQualityProperty);
        var value = property is null ? null : FindSchemaChild(property, ValueElement);
        if (value?.FirstChild is not XmlText text)
        {
            return null;
        }

        var names = ResolutionQualityNames();
        return IsKeyword(text.Value!, out var localName)
            ? (PageQualitativeResolution)(Array.IndexOf(names, localName) + 1)
            : PageQualitativeResolutionValue.Unknown;
    }

    /// <summary>Applies a cached resolution, treating an Unknown-only assignment as a no-op.</summary>
    /// <param name="resolution">The validated snapshot, or null to remove all standard resolution features.</param>
    private void WriteResolution(PageResolution? resolution)
    {
        if (resolution is not null && resolution.X is null && resolution.Y is null && resolution.QualitativeResolution == PageQualitativeResolutionValue.Unknown)
        {
            return;
        }

        ClearEnumSetting(nameof(PageResolution));
        if (resolution is null)
        {
            return;
        }

        var feature = AppendSchemaElement(_document.DocumentElement!, FeatureElement, nameof(PageResolution));
        var option = _document.CreateElement(_document.DocumentElement!.Prefix, OptionElement, FrameworkNamespace);
        _ = feature.AppendChild(option);
        if (resolution.X is not null)
        {
            AppendResolutionValue(option, ResolutionXProperty, resolution.X.Value.ToString(CultureInfo.InvariantCulture), IntegerSchemaType);
        }

        if (resolution.Y is not null)
        {
            AppendResolutionValue(option, ResolutionYProperty, resolution.Y.Value.ToString(CultureInfo.InvariantCulture), IntegerSchemaType);
        }

        if (resolution.QualitativeResolution is null or PageQualitativeResolutionValue.Unknown)
        {
            return;
        }

        var names = ResolutionQualityNames();
        var qualityName = names[(int)resolution.QualitativeResolution.Value - 1];
        AppendResolutionValue(option, ResolutionQualityProperty, KeywordQName(qualityName), "QName");
    }

    /// <summary>Appends a typed resolution scored property.</summary>
    /// <param name="option">The resolution option.</param>
    /// <param name="keyword">The standard property name.</param>
    /// <param name="text">The serialized value.</param>
    /// <param name="schemaType">The XML Schema type name.</param>
    private void AppendResolutionValue(XmlElement option, string keyword, string text, string schemaType)
    {
        var property = AppendSchemaElement(option, ScoredPropertyElement, keyword);
        var value = _document.CreateElement(_document.DocumentElement!.Prefix, ValueElement, FrameworkNamespace);
        var prefix = _document.DocumentElement.GetPrefixOfNamespace(SchemaNamespace);
        _ = value.SetAttribute("type", InstanceNamespace, prefix is null ? schemaType : $"{prefix}:{schemaType}");
        value.InnerText = text;
        _ = property.AppendChild(value);
    }

    /// <summary>Appends a named framework element with the root's standard keyword prefix.</summary>
    /// <param name="parent">The parent node.</param>
    /// <param name="elementName">The framework element name.</param>
    /// <param name="keyword">The standard name keyword.</param>
    /// <returns>The appended element.</returns>
    private XmlElement AppendSchemaElement(XmlElement parent, string elementName, string keyword)
    {
        var element = _document.CreateElement(_document.DocumentElement!.Prefix, elementName, FrameworkNamespace);
        element.SetAttribute("name", KeywordQName(keyword));
        _ = parent.AppendChild(element);
        return element;
    }

    /// <summary>Resolves a Print Schema QName against root namespace declarations.</summary>
    /// <param name="name">The qualified name.</param>
    /// <param name="localName">The local portion of the name.</param>
    /// <returns>Whether the name belongs to the standard keywords namespace.</returns>
    private bool IsKeyword(string name, out string localName)
    {
        var colon = name.IndexOf(':', StringComparison.Ordinal);
        localName = name[(colon + 1)..];
        var prefix = colon < 0 ? string.Empty : name[..colon];
        return _document.DocumentElement!.GetNamespaceOfPrefix(prefix) == KeywordNamespace;
    }

    /// <summary>Creates a QName with an existing root keyword namespace prefix.</summary>
    /// <param name="localName">The local name.</param>
    /// <returns>The qualified keyword name.</returns>
    private string KeywordQName(string localName)
    {
        var prefix = _document.DocumentElement!.GetPrefixOfNamespace(KeywordNamespace);
        return prefix is null ? localName : $"{prefix}:{localName}";
    }

    /// <summary>Checks the ticket root and version.</summary>
    private void ValidateRoot()
    {
        var root = _document.DocumentElement!;
        if (root.NamespaceURI != FrameworkNamespace || root.LocalName != "PrintTicket")
        {
            throw InvalidXml($"Root element is not valid: NamespaceURI='{root.NamespaceURI}', LocalName='{root.LocalName}'.");
        }

        var version = root.GetAttribute("version", string.Empty);
        if (version.Length == 0)
        {
            throw InvalidXml("Root element is missing required attribute 'version'.");
        }

        decimal versionNumber;
        try
        {
            versionNumber = XmlConvert.ToDecimal(version);
        }
        catch (FormatException exception)
        {
            throw InvalidXml($"'{version}' value not valid for root element attribute 'version'.", exception);
        }

        if (versionNumber != 1)
        {
            throw InvalidXml($"'{versionNumber}' version number is not supported.");
        }

        ValidateChildren(root);
    }

    /// <summary>Adds a missing standard namespace with an unused prefix.</summary>
    /// <param name="prefix">The preferred prefix stem.</param>
    /// <param name="namespaceUri">The required namespace URI.</param>
    private void AddNamespace(string prefix, string namespaceUri)
    {
        var root = _document.DocumentElement!;
        foreach (XmlAttribute attribute in root.Attributes)
        {
            if ((attribute.Name.StartsWith("xmlns:", StringComparison.Ordinal) || attribute.Name == "xmlns") && attribute.Value == namespaceUri)
            {
                return;
            }
        }

        const int PrefixLimit = 1000;
        for (var index = 0; index < PrefixLimit; index++)
        {
            var name = $"xmlns:{prefix}{index.ToString("D4", CultureInfo.InvariantCulture)}";
            if (root.Attributes[name] is null)
            {
                root.SetAttribute(name, namespaceUri);
                return;
            }
        }

        throw InvalidXml("Cannot add standard namespace declaration at root element.");
    }
}

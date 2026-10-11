// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/PrintConfig/PrtCap_Builder.cs.
using System.Collections.Frozen;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;

namespace System.Printing;

/// <summary>Reads a Print Schema PrintCapabilities document into the values <see cref="PrintCapabilities"/> exposes.</summary>
/// <remarks>
/// The rules follow WPF: content that is not understood is skipped, a feature is taken only when it has at least one usable
/// option, and a later usable occurrence of a feature replaces an earlier one.
/// </remarks>
internal sealed class PrintCapabilitiesReader
{
    /// <summary>The namespace of the Print Schema framework elements.</summary>
    private const string FrameworkNamespace = "http://schemas.microsoft.com/windows/2003/08/printing/printschemaframework";

    /// <summary>The namespace of the standard Print Schema keywords.</summary>
    private const string KeywordNamespace = "http://schemas.microsoft.com/windows/2003/08/printing/printschemakeywords";

    /// <summary>The local name of the root element.</summary>
    private const string RootName = "PrintCapabilities";

    /// <summary>The attribute that names an element.</summary>
    private const string NameAttribute = "name";

    /// <summary>The root attribute that carries the schema version.</summary>
    private const string VersionAttribute = "version";

    /// <summary>The only supported schema version.</summary>
    private const decimal SchemaVersion = 1;

    /// <summary>The value of an integer that the document does not specify.</summary>
    private const int Unspecified = int.MinValue;

    /// <summary>The number of microns in an inch.</summary>
    private const double MicronsPerInch = 25_400;

    /// <summary>The number of device-independent units in an inch.</summary>
    private const double UnitsPerInch = 96;

    /// <summary>The bound on entity expansion while loading a document.</summary>
    private const long EntityCharacterLimit = 10_000_000;

    /// <summary>The index of the custom scale width parameter.</summary>
    private const int ScaleWidthIndex = 0;

    /// <summary>The index of the custom scale height parameter.</summary>
    private const int ScaleHeightIndex = 1;

    /// <summary>The index of the square scale parameter.</summary>
    private const int SquareScaleIndex = 2;

    /// <summary>The number of scaling parameters.</summary>
    private const int ScalingParameterCount = 3;

    /// <summary>The names of the scaling parameter definitions, by index.</summary>
    private static readonly string[] ScalingParameterNames = ["PageScalingScaleWidth", "PageScalingScaleHeight", "PageScalingScale"];

    /// <summary>The names of the scored properties that refer to the scaling parameters, by index.</summary>
    private static readonly string[] ScalingPropertyNames = ["ScaleWidth", "ScaleHeight", "Scale"];

    /// <summary>The message of every rejected document: root name and detail.</summary>
    private static readonly CompositeFormat MalformedFormat = CompositeFormat.Parse("{0} XML is not well-formed. {1}");

    /// <summary>The detail for a wrong root element: namespace and local name.</summary>
    private static readonly CompositeFormat InvalidRootFormat = CompositeFormat.Parse("Root element is not valid: NamespaceURI='{0}', LocalName='{1}'.");

    /// <summary>The detail for a missing root attribute: attribute name.</summary>
    private static readonly CompositeFormat MissingAttributeFormat = CompositeFormat.Parse("Root element is missing required attribute '{0}'.");

    /// <summary>The detail for an unreadable root attribute: attribute name and value.</summary>
    private static readonly CompositeFormat InvalidAttributeFormat = CompositeFormat.Parse("'{1}' value not valid for root element attribute '{0}'.");

    /// <summary>The detail for an unsupported schema version: version number.</summary>
    private static readonly CompositeFormat UnsupportedVersionFormat = CompositeFormat.Parse("'{0}' version number is not supported.");

    /// <summary>The detail for a missing parameter definition: element name and parameter name.</summary>
    private static readonly CompositeFormat MissingParameterFormat = CompositeFormat.Parse("Referenced {0} {1} is either missing or not valid.");

    /// <summary>The readers of the root features, by feature keyword.</summary>
    private static readonly FrozenDictionary<string, Action<PrintCapabilitiesReader, XmlElement>> FeatureReaders = CreateFeatureReaders();

    /// <summary>Stores which scaling parameter definitions the scaling options require.</summary>
    private readonly bool[] _scalingParameterRequired = new bool[ScalingParameterCount];

    /// <summary>Stores the usable scaling parameter definitions.</summary>
    private readonly (int Minimum, int Maximum)?[] _scalingParameters = new (int Minimum, int Maximum)?[ScalingParameterCount];

    /// <summary>Stores the usable scaling options.</summary>
    private List<PageScalingOption> _scalingOptions = [];

    /// <summary>Initializes a new instance of the <see cref="PrintCapabilitiesReader"/> class.</summary>
    private PrintCapabilitiesReader()
    {
    }

    /// <summary>The kinds of Print Schema framework elements.</summary>
    [Flags]
    private enum NodeKinds
    {
        /// <summary>No element.</summary>
        None = 0,

        /// <summary>A feature.</summary>
        Feature = 1,

        /// <summary>A parameter definition.</summary>
        ParameterDef = 2,

        /// <summary>An option of a feature.</summary>
        Option = 4,

        /// <summary>A property.</summary>
        Property = 8,

        /// <summary>A scored property of an option.</summary>
        ScoredProperty = 16,

        /// <summary>A value.</summary>
        Value = 32,

        /// <summary>A reference to a parameter definition.</summary>
        ParameterRef = 64,
    }

    /// <summary>Gets the supported collation values.</summary>
    internal List<Collation> Collation { get; private set; } = [];

    /// <summary>Gets the supported device font substitution values.</summary>
    internal List<DeviceFontSubstitution> DeviceFontSubstitution { get; private set; } = [];

    /// <summary>Gets the supported duplexing values.</summary>
    internal List<Duplexing> Duplexing { get; private set; } = [];

    /// <summary>Gets the input bins of the job feature.</summary>
    internal List<InputBin> JobInputBins { get; private set; } = [];

    /// <summary>Gets the input bins of the document feature.</summary>
    internal List<InputBin> DocumentInputBins { get; private set; } = [];

    /// <summary>Gets the input bins of the page feature.</summary>
    internal List<InputBin> PageInputBins { get; private set; } = [];

    /// <summary>Gets the supported output colors.</summary>
    internal List<OutputColor> OutputColor { get; private set; } = [];

    /// <summary>Gets the supported output qualities.</summary>
    internal List<OutputQuality> OutputQuality { get; private set; } = [];

    /// <summary>Gets the supported borderless values.</summary>
    internal List<PageBorderless> PageBorderless { get; private set; } = [];

    /// <summary>Gets the supported media sizes.</summary>
    internal List<PageMediaSize> PageMediaSize { get; private set; } = [];

    /// <summary>Gets the supported media types.</summary>
    internal List<PageMediaType> PageMediaType { get; private set; } = [];

    /// <summary>Gets the supported page orders.</summary>
    internal List<PageOrder> PageOrder { get; private set; } = [];

    /// <summary>Gets the supported page orientations.</summary>
    internal List<PageOrientation> PageOrientation { get; private set; } = [];

    /// <summary>Gets the supported resolutions.</summary>
    internal List<PageResolution> PageResolution { get; private set; } = [];

    /// <summary>Gets the supported numbers of pages per sheet.</summary>
    internal List<int> PagesPerSheet { get; private set; } = [];

    /// <summary>Gets the supported arrangements of several pages on a sheet.</summary>
    internal List<PagesPerSheetDirection> PagesPerSheetDirection { get; private set; } = [];

    /// <summary>Gets the supported photo printing intents.</summary>
    internal List<PhotoPrintingIntent> PhotoPrintingIntent { get; private set; } = [];

    /// <summary>Gets the supported stapling values.</summary>
    internal List<Stapling> Stapling { get; private set; } = [];

    /// <summary>Gets the supported TrueType font modes.</summary>
    internal List<TrueTypeFontMode> TrueTypeFontMode { get; private set; } = [];

    /// <summary>Gets the largest supported copy count.</summary>
    internal int? MaxCopyCount { get; private set; }

    /// <summary>Gets the width of the oriented page.</summary>
    internal double? OrientedPageMediaWidth { get; private set; }

    /// <summary>Gets the height of the oriented page.</summary>
    internal double? OrientedPageMediaHeight { get; private set; }

    /// <summary>Gets the printable area of the oriented page.</summary>
    internal PageImageableArea? PageImageableArea { get; private set; }

    /// <summary>Gets the supported range of scaling percentages.</summary>
    internal PageScalingFactorRange? PageScalingFactorRange { get; private set; }

    /// <summary>Reads a PrintCapabilities document.</summary>
    /// <param name="xmlStream">The stream that holds the document.</param>
    /// <returns>The values read from the document.</returns>
    /// <exception cref="FormatException">The document is not well-formed or is not a version 1 PrintCapabilities document.</exception>
    internal static PrintCapabilitiesReader Read(Stream xmlStream)
    {
        var document = new XmlDocument { XmlResolver = null };
        try
        {
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Parse, XmlResolver = null, MaxCharactersFromEntities = EntityCharacterLimit };
            using var reader = XmlReader.Create(xmlStream, settings);
            document.Load(reader);
        }
        catch (XmlException e)
        {
            throw Malformed(e.Message, e);
        }

        var root = document.DocumentElement!;
        ValidateRoot(root);
        var result = new PrintCapabilitiesReader();
        result.ReadRoot(root);
        result.Complete();
        return result;
    }

    /// <summary>Creates the table of root feature readers.</summary>
    /// <returns>The readers by feature keyword.</returns>
    private static FrozenDictionary<string, Action<PrintCapabilitiesReader, XmlElement>> CreateFeatureReaders() =>
        new Dictionary<string, Action<PrintCapabilitiesReader, XmlElement>>(StringComparer.Ordinal)
        {
            ["DocumentCollate"] = static (reader, feature) => reader.Collation = Usable(ReadEnumOptions<Collation>(feature), reader.Collation),
            ["JobDuplexAllDocumentsContiguously"] = static (reader, feature) => reader.Duplexing = Usable(ReadEnumOptions<Duplexing>(feature), reader.Duplexing),
            ["JobNUpAllDocumentsContiguously"] = static (reader, feature) => reader.ReadPagesPerSheet(feature),
            ["JobStapleAllDocuments"] = static (reader, feature) => reader.Stapling = Usable(ReadEnumOptions<Stapling>(feature), reader.Stapling),
            ["PageDeviceFontSubstitution"] = static (reader, feature) =>
                reader.DeviceFontSubstitution = Usable(ReadEnumOptions<DeviceFontSubstitution>(feature), reader.DeviceFontSubstitution),
            [nameof(PageMediaSize)] = static (reader, feature) => reader.PageMediaSize = Usable(ReadMediaSizes(feature), reader.PageMediaSize),
            [nameof(PageMediaType)] = static (reader, feature) => reader.PageMediaType = Usable(ReadEnumOptions<PageMediaType>(feature), reader.PageMediaType),
            [nameof(PageOrientation)] = static (reader, feature) => reader.PageOrientation = Usable(ReadEnumOptions<PageOrientation>(feature), reader.PageOrientation),
            ["PageOutputColor"] = static (reader, feature) => reader.OutputColor = Usable(ReadEnumOptions<OutputColor>(feature), reader.OutputColor),
            [nameof(PageResolution)] = static (reader, feature) => reader.PageResolution = Usable(ReadResolutions(feature), reader.PageResolution),
            ["PageScaling"] = static (reader, feature) => reader._scalingOptions = Usable(reader.ReadScalingOptions(feature), reader._scalingOptions),
            ["PageTrueTypeFontMode"] = static (reader, feature) => reader.TrueTypeFontMode = Usable(ReadEnumOptions<TrueTypeFontMode>(feature), reader.TrueTypeFontMode),
            ["JobPageOrder"] = static (reader, feature) => reader.PageOrder = Usable(ReadEnumOptions<PageOrder>(feature), reader.PageOrder),
            ["PagePhotoPrintingIntent"] = static (reader, feature) =>
                reader.PhotoPrintingIntent = Usable(ReadEnumOptions<PhotoPrintingIntent>(feature), reader.PhotoPrintingIntent),
            [nameof(PageBorderless)] = static (reader, feature) => reader.PageBorderless = Usable(ReadEnumOptions<PageBorderless>(feature), reader.PageBorderless),
            ["PageOutputQuality"] = static (reader, feature) => reader.OutputQuality = Usable(ReadEnumOptions<OutputQuality>(feature), reader.OutputQuality),
            ["JobInputBin"] = static (reader, feature) => reader.JobInputBins = Usable(ReadEnumOptions<InputBin>(feature), reader.JobInputBins),
            ["DocumentInputBin"] = static (reader, feature) => reader.DocumentInputBins = Usable(ReadEnumOptions<InputBin>(feature), reader.DocumentInputBins),
            ["PageInputBin"] = static (reader, feature) => reader.PageInputBins = Usable(ReadEnumOptions<InputBin>(feature), reader.PageInputBins),
        }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>Creates the exception WPF reports for a document it cannot accept.</summary>
    /// <param name="detail">The detail of the failure.</param>
    /// <param name="innerException">The exception that caused the failure, if any.</param>
    /// <returns>The exception.</returns>
    private static FormatException Malformed(string detail, Exception? innerException = null) =>
        new(string.Format(CultureInfo.CurrentCulture, MalformedFormat, RootName, detail), innerException);

    /// <summary>Checks the root element and its schema version.</summary>
    /// <param name="root">The root element of the document.</param>
    private static void ValidateRoot(XmlElement root)
    {
        if (root.LocalName != RootName || root.NamespaceURI != FrameworkNamespace)
        {
            throw Malformed(string.Format(CultureInfo.CurrentCulture, InvalidRootFormat, root.NamespaceURI, root.LocalName));
        }

        if (!root.HasAttribute(VersionAttribute))
        {
            throw Malformed(string.Format(CultureInfo.CurrentCulture, MissingAttributeFormat, VersionAttribute));
        }

        var text = root.GetAttribute(VersionAttribute);
        decimal version;
        try
        {
            version = XmlConvert.ToDecimal(text);
        }
        catch (Exception e) when (e is FormatException or OverflowException)
        {
            throw Malformed(string.Format(CultureInfo.CurrentCulture, InvalidAttributeFormat, VersionAttribute, text), e);
        }

        if (version == SchemaVersion)
        {
            return;
        }

        throw Malformed(string.Format(CultureInfo.CurrentCulture, UnsupportedVersionFormat, version));
    }

    /// <summary>Keeps the options of an earlier occurrence of a feature when a later occurrence has no usable option.</summary>
    /// <typeparam name="T">The type of the option values.</typeparam>
    /// <param name="parsed">The usable options of the occurrence that was just read.</param>
    /// <param name="current">The options taken so far.</param>
    /// <returns>The options to take.</returns>
    private static List<T> Usable<T>(List<T> parsed, List<T> current) => parsed.Count > 0 ? parsed : current;

    /// <summary>Maps the name of a framework element to its kind.</summary>
    /// <param name="localName">The local name of the element.</param>
    /// <returns>The kind, or <see cref="NodeKinds.None"/> for an element the schema does not define.</returns>
    private static NodeKinds KindOf(string localName) => localName switch
    {
        "Feature" => NodeKinds.Feature,
        "ParameterDef" => NodeKinds.ParameterDef,
        "Option" => NodeKinds.Option,
        "Property" => NodeKinds.Property,
        "ScoredProperty" => NodeKinds.ScoredProperty,
        "Value" => NodeKinds.Value,
        "ParameterRef" => NodeKinds.ParameterRef,
        _ => NodeKinds.None,
    };

    /// <summary>Resolves the namespace and the local name of a qualified name in the scope of an element.</summary>
    /// <param name="scope">The element whose namespace declarations apply.</param>
    /// <param name="qualifiedName">The qualified name.</param>
    /// <returns>The namespace and the local name.</returns>
    private static (string? Namespace, string LocalName) Resolve(XmlElement scope, string qualifiedName)
    {
        var colon = qualifiedName.IndexOf(':', StringComparison.Ordinal);
        var prefix = colon < 0 ? string.Empty : qualifiedName[..colon];
        return (scope.GetNamespaceOfPrefix(prefix), qualifiedName[(colon + 1)..]);
    }

    /// <summary>Describes a child element when the reader can use it.</summary>
    /// <param name="element">The child element.</param>
    /// <param name="kinds">The kinds of elements that are expected at this place.</param>
    /// <param name="node">Receives the description.</param>
    /// <returns>Whether the element is an expected framework element with a usable name, or a value with text.</returns>
    private static bool TryDescribe(XmlElement element, NodeKinds kinds, out SchemaNode node)
    {
        node = default;
        var kind = element.NamespaceURI == FrameworkNamespace ? KindOf(element.LocalName) : NodeKinds.None;
        if ((kind & kinds) == 0)
        {
            return false;
        }

        if (kind == NodeKinds.Value)
        {
            node = new(element, kind, null, null);
            return element.InnerText.Length > 0;
        }

        if (!element.HasAttribute(NameAttribute))
        {
            // Only an option may be anonymous.
            node = new(element, kind, null, null);
            return kind == NodeKinds.Option;
        }

        var (space, localName) = Resolve(element, element.GetAttribute(NameAttribute));
        node = new(element, kind, space == KeywordNamespace ? localName : null, space == FrameworkNamespace ? localName : null);
        return space is KeywordNamespace or FrameworkNamespace;
    }

    /// <summary>Enumerates the usable child elements of the given kinds.</summary>
    /// <param name="parent">The parent element.</param>
    /// <param name="kinds">The kinds of elements that are expected.</param>
    /// <returns>The usable children in document order.</returns>
    private static IEnumerable<SchemaNode> Children(XmlElement parent, NodeKinds kinds)
    {
        foreach (XmlNode child in parent.ChildNodes)
        {
            if (child is XmlElement element && TryDescribe(element, kinds, out var node))
            {
                yield return node;
            }
        }
    }

    /// <summary>Finds the first usable child element of the given kinds.</summary>
    /// <param name="parent">The parent element.</param>
    /// <param name="kinds">The kinds of elements that are expected.</param>
    /// <returns>The first usable child, or null.</returns>
    private static SchemaNode? FirstChild(XmlElement parent, NodeKinds kinds)
    {
        using var children = Children(parent, kinds).GetEnumerator();
        return children.MoveNext() ? children.Current : null;
    }

    /// <summary>Parses an integer the way WPF reads Print Schema values.</summary>
    /// <param name="text">The text of a value element.</param>
    /// <param name="value">Receives the integer.</param>
    /// <returns>Whether the text is an integer.</returns>
    private static bool TryParseInteger(string text, out int value) =>
        int.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite, CultureInfo.InvariantCulture, out value);

    /// <summary>Reads the integer value of a property into a variable, leaving it unchanged when the property has no usable value.</summary>
    /// <param name="property">The property element.</param>
    /// <param name="target">The variable that receives the value.</param>
    private static void ReadInteger(XmlElement property, ref int target)
    {
        if (FirstChild(property, NodeKinds.Value) is not { } value || !TryParseInteger(value.Element.InnerText, out var parsed))
        {
            return;
        }

        target = parsed;
    }

    /// <summary>Converts a length in microns to units of 1/96 inch.</summary>
    /// <param name="microns">The length in microns.</param>
    /// <returns>The length in device-independent units.</returns>
    private static double ToUnits(int microns) => microns / MicronsPerInch * UnitsPerInch;

    /// <summary>Reads the options of a feature whose options are the values of an enumeration.</summary>
    /// <typeparam name="T">The enumeration.</typeparam>
    /// <param name="feature">The feature element.</param>
    /// <returns>The distinct values named by the options, in document order.</returns>
    private static List<T> ReadEnumOptions<T>(XmlElement feature)
        where T : struct, Enum
    {
        var values = new List<T>();
        foreach (var option in Children(feature, NodeKinds.Option))
        {
            if (PrintSchemaEnum<T>.TryGetValue(option.Keyword, out var value) && !values.Contains(value))
            {
                values.Add(value);
            }
        }

        return values;
    }

    /// <summary>Reads the media sizes of the media size feature.</summary>
    /// <param name="feature">The feature element.</param>
    /// <returns>The named media sizes that carry a width or a height.</returns>
    private static List<PageMediaSize> ReadMediaSizes(XmlElement feature)
    {
        var sizes = new List<PageMediaSize>();
        foreach (var option in Children(feature, NodeKinds.Option))
        {
            var (width, height) = ReadMediaDimensions(option.Element);
            if (PrintSchemaEnum<PageMediaSizeName>.TryGetValue(option.Keyword, out var name) && (width > 0 || height > 0))
            {
                sizes.Add(width != Unspecified && height != Unspecified ? new(name, ToUnits(width), ToUnits(height)) : new(name));
            }
        }

        return sizes;
    }

    /// <summary>Reads the width and the height of a media size option.</summary>
    /// <param name="option">The option element.</param>
    /// <returns>The dimensions in microns; a dimension the option does not give is unspecified.</returns>
    private static (int Width, int Height) ReadMediaDimensions(XmlElement option)
    {
        var width = Unspecified;
        var height = Unspecified;
        foreach (var property in Children(option, NodeKinds.ScoredProperty))
        {
            // A dimension given as a parameter reference belongs to a custom size and is not read here.
            if (property.Keyword is not ("MediaSizeWidth" or "MediaSizeHeight") ||
                FirstChild(property.Element, NodeKinds.Value | NodeKinds.ParameterRef) is not { Kind: NodeKinds.Value } value ||
                !TryParseInteger(value.Element.InnerText, out var microns))
            {
                continue;
            }

            width = property.Keyword == "MediaSizeWidth" ? microns : width;
            height = property.Keyword == "MediaSizeHeight" ? microns : height;
        }

        return (width, height);
    }

    /// <summary>Reads the resolutions of the resolution feature.</summary>
    /// <param name="feature">The feature element.</param>
    /// <returns>The resolutions that carry positive horizontal and vertical values.</returns>
    private static List<PageResolution> ReadResolutions(XmlElement feature)
    {
        var resolutions = new List<PageResolution>();
        foreach (var option in Children(feature, NodeKinds.Option))
        {
            var x = Unspecified;
            var y = Unspecified;
            var quality = default(PageQualitativeResolution);
            foreach (var property in Children(option.Element, NodeKinds.ScoredProperty))
            {
                if (property.Keyword == "ResolutionX")
                {
                    ReadInteger(property.Element, ref x);
                }
                else if (property.Keyword == "ResolutionY")
                {
                    ReadInteger(property.Element, ref y);
                }
                else if (property.Keyword == "QualitativeResolution")
                {
                    ReadQuality(property.Element, ref quality);
                }
            }

            if (x > 0 && y > 0)
            {
                resolutions.Add(new(x, y, quality));
            }
        }

        return resolutions;
    }

    /// <summary>Reads the qualitative resolution of a scored property, leaving the variable unchanged for a private or unknown keyword.</summary>
    /// <param name="property">The scored property element.</param>
    /// <param name="quality">The variable that receives the quality.</param>
    private static void ReadQuality(XmlElement property, ref PageQualitativeResolution quality)
    {
        if (FirstChild(property, NodeKinds.Value) is not { } value)
        {
            return;
        }

        var (space, localName) = Resolve(property, value.Element.InnerText);
        if (space != KeywordNamespace || !PrintSchemaEnum<PageQualitativeResolution>.TryGetValue(localName, out var parsed))
        {
            return;
        }

        quality = parsed;
    }

    /// <summary>Reads the minimum and maximum of a non-negative integer parameter definition.</summary>
    /// <param name="definition">The parameter definition element.</param>
    /// <returns>The range, or null unless the minimum, maximum and default are all present and not negative.</returns>
    private static (int Minimum, int Maximum)? ReadParameterRange(XmlElement definition)
    {
        var minimum = Unspecified;
        var maximum = Unspecified;
        var standard = Unspecified;
        foreach (var property in Children(definition, NodeKinds.Property))
        {
            if (property.FrameworkName == "MinValue")
            {
                ReadInteger(property.Element, ref minimum);
            }
            else if (property.FrameworkName == "MaxValue")
            {
                ReadInteger(property.Element, ref maximum);
            }
            else if (property.FrameworkName == "DefaultValue")
            {
                ReadInteger(property.Element, ref standard);
            }
        }

        return minimum >= 0 && maximum >= 0 && standard >= 0 ? (minimum, maximum) : null;
    }

    /// <summary>Reads the origin and the extent of an imageable area property.</summary>
    /// <param name="area">The imageable area element.</param>
    /// <returns>The four values in microns; a value the element does not give is unspecified.</returns>
    private static (int OriginWidth, int OriginHeight, int ExtentWidth, int ExtentHeight) ReadImageableArea(XmlElement area)
    {
        var originWidth = Unspecified;
        var originHeight = Unspecified;
        var extentWidth = Unspecified;
        var extentHeight = Unspecified;
        foreach (var property in Children(area, NodeKinds.Property))
        {
            if (property.Keyword == "OriginWidth")
            {
                ReadInteger(property.Element, ref originWidth);
            }
            else if (property.Keyword == "OriginHeight")
            {
                ReadInteger(property.Element, ref originHeight);
            }
            else if (property.Keyword == "ExtentWidth")
            {
                ReadInteger(property.Element, ref extentWidth);
            }
            else if (property.Keyword == "ExtentHeight")
            {
                ReadInteger(property.Element, ref extentHeight);
            }
        }

        return (originWidth, originHeight, extentWidth, extentHeight);
    }

    /// <summary>Reads the number of pages per sheet of an option.</summary>
    /// <param name="option">The option element.</param>
    /// <returns>The number of pages, or the unspecified value.</returns>
    private static int ReadPagesPerSheetCount(XmlElement option)
    {
        var count = Unspecified;
        foreach (var property in Children(option, NodeKinds.ScoredProperty))
        {
            if (property.Keyword == nameof(PagesPerSheet))
            {
                ReadInteger(property.Element, ref count);
            }
        }

        return count;
    }

    /// <summary>Reads the features, parameter definitions and properties below the root element.</summary>
    /// <param name="root">The root element.</param>
    private void ReadRoot(XmlElement root)
    {
        foreach (var node in Children(root, NodeKinds.Feature | NodeKinds.ParameterDef | NodeKinds.Property))
        {
            if (node.Element.IsEmpty || node.Keyword is null)
            {
                continue;
            }

            if (node.Kind == NodeKinds.ParameterDef)
            {
                ReadParameterDefinition(node.Keyword, node.Element);
            }
            else if (node.Kind == NodeKinds.Property && node.Keyword == "PageImageableSize")
            {
                ReadImageableSize(node.Element);
            }
            else if (node.Kind == NodeKinds.Feature && FeatureReaders.TryGetValue(node.Keyword, out var read))
            {
                read(this, node.Element);
            }
        }
    }

    /// <summary>Reads a parameter definition the capabilities use.</summary>
    /// <param name="name">The keyword of the parameter.</param>
    /// <param name="definition">The parameter definition element.</param>
    private void ReadParameterDefinition(string name, XmlElement definition)
    {
        var index = Array.IndexOf(ScalingParameterNames, name);
        if ((index < 0 && name != "JobCopiesAllDocuments") || ReadParameterRange(definition) is not { } range)
        {
            return;
        }

        if (index < 0)
        {
            MaxCopyCount = range.Maximum;
            return;
        }

        _scalingParameters[index] = range;
    }

    /// <summary>Reads the size and the printable area of the oriented page.</summary>
    /// <param name="property">The imageable size property element.</param>
    private void ReadImageableSize(XmlElement property)
    {
        var width = Unspecified;
        var height = Unspecified;
        (int OriginWidth, int OriginHeight, int ExtentWidth, int ExtentHeight)? area = null;
        foreach (var child in Children(property, NodeKinds.Property))
        {
            if (child.Keyword == "ImageableSizeWidth")
            {
                ReadInteger(child.Element, ref width);
            }
            else if (child.Keyword == "ImageableSizeHeight")
            {
                ReadInteger(child.Element, ref height);
            }
            else if (child.Keyword == "ImageableArea")
            {
                area = ReadImageableArea(child.Element);
            }
        }

        if (width < 0 || height < 0 || area is { ExtentWidth: < 0 } or { ExtentHeight: < 0 })
        {
            return;
        }

        OrientedPageMediaWidth = ToUnits(width);
        OrientedPageMediaHeight = ToUnits(height);
        PageImageableArea = area is { OriginWidth: not Unspecified, OriginHeight: not Unspecified } known
            ? new(ToUnits(known.OriginWidth), ToUnits(known.OriginHeight), ToUnits(known.ExtentWidth), ToUnits(known.ExtentHeight))
            : null;
    }

    /// <summary>Reads the pages per sheet options and the nested presentation direction feature.</summary>
    /// <param name="feature">The feature element.</param>
    private void ReadPagesPerSheet(XmlElement feature)
    {
        var counts = new List<int>();
        List<PagesPerSheetDirection>? directions = null;
        foreach (var child in Children(feature, NodeKinds.Option | NodeKinds.Feature))
        {
            if (child.Kind == NodeKinds.Feature)
            {
                var parsed = child.Keyword == "PresentationDirection" ? ReadEnumOptions<PagesPerSheetDirection>(child.Element) : [];
                directions = parsed.Count > 0 ? parsed : directions;
                continue;
            }

            var count = ReadPagesPerSheetCount(child.Element);
            if (count > 0 && !counts.Contains(count))
            {
                counts.Add(count);
            }
        }

        if (counts.Count == 0 && directions is null)
        {
            return;
        }

        PagesPerSheet = counts;
        PagesPerSheetDirection = directions ?? [];
    }

    /// <summary>Reads the scaling options and records which parameter definitions they need.</summary>
    /// <param name="feature">The feature element.</param>
    /// <returns>The scaling options that are complete.</returns>
    private List<PageScalingOption> ReadScalingOptions(XmlElement feature)
    {
        var options = new List<PageScalingOption>();
        foreach (var option in Children(feature, NodeKinds.Option))
        {
            var references = new bool[ScalingParameterCount];
            foreach (var property in Children(option.Element, NodeKinds.ScoredProperty))
            {
                var index = Array.IndexOf(ScalingPropertyNames, property.Keyword);
                if (index < 0 || FirstChild(property.Element, NodeKinds.ParameterRef) is not { } reference || reference.Keyword != ScalingParameterNames[index])
                {
                    continue;
                }

                references[index] = true;
                _scalingParameterRequired[index] = true;
            }

            if (PrintSchemaEnum<PageScalingOption>.TryGetValue(option.Keyword, out var kind) && IsComplete(kind, references))
            {
                options.Add(kind);
            }
        }

        return options;
    }

    /// <summary>Determines whether a scaling option refers to every parameter it needs.</summary>
    /// <param name="kind">The scaling option.</param>
    /// <param name="references">The parameters the option refers to.</param>
    /// <returns>Whether the option is complete.</returns>
    private bool IsComplete(PageScalingOption kind, bool[] references)
    {
        if (kind != PageScalingOption.Custom)
        {
            return kind == PageScalingOption.None || references[SquareScaleIndex];
        }

        if (references[ScaleWidthIndex] && references[ScaleHeightIndex])
        {
            return true;
        }

        // As in WPF, an incomplete custom option withdraws the requirement for the parameters it did refer to.
        _scalingParameterRequired[ScaleWidthIndex] &= !references[ScaleWidthIndex];
        _scalingParameterRequired[ScaleHeightIndex] &= !references[ScaleHeightIndex];
        return false;
    }

    /// <summary>Checks the required parameter definitions and derives the scaling range.</summary>
    private void Complete()
    {
        for (var i = 0; i < ScalingParameterCount; i++)
        {
            if (_scalingParameterRequired[i] && _scalingParameters[i] is null)
            {
                throw Malformed(string.Format(CultureInfo.CurrentCulture, MissingParameterFormat, "ParameterDef", ScalingParameterNames[i]));
            }
        }

        const int Unset = -1;
        var minimum = Unset;
        var maximum = Unset;
        foreach (var option in _scalingOptions)
        {
            if (option == PageScalingOption.Custom)
            {
                Narrow(_scalingParameters[ScaleWidthIndex], true, ref minimum, ref maximum);
                Narrow(_scalingParameters[ScaleHeightIndex], false, ref minimum, ref maximum);
            }
            else if (option == PageScalingOption.CustomSquare)
            {
                Narrow(_scalingParameters[SquareScaleIndex], true, ref minimum, ref maximum);
            }
        }

        PageScalingFactorRange = minimum > 0 && maximum > 0 ? new(minimum, maximum) : null;

        static void Narrow((int Minimum, int Maximum)? range, bool startsRange, ref int minimum, ref int maximum)
        {
            if (range is not { } bounds)
            {
                return;
            }

            minimum = (startsRange && minimum == Unset) || bounds.Minimum > minimum ? bounds.Minimum : minimum;
            maximum = (startsRange && maximum == Unset) || bounds.Maximum < maximum ? bounds.Maximum : maximum;
        }
    }

    /// <summary>Describes a usable framework element.</summary>
    /// <param name="Element">The element.</param>
    /// <param name="Kind">The kind of the element.</param>
    /// <param name="Keyword">The local name of the element's name when it is a standard keyword.</param>
    /// <param name="FrameworkName">The local name of the element's name when it is in the framework namespace.</param>
    private readonly record struct SchemaNode(XmlElement Element, NodeKinds Kind, string? Keyword, string? FrameworkName);
}

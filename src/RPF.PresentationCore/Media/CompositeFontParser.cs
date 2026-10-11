// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/FontFace/CompositeFontParser.cs.
using System.Globalization;
using System.Windows.Markup;
using System.Xml;

namespace System.Windows.Media;

/// <summary>Reads a composite font file (<c>.compositefont</c>) with an XML reader, without reflection or type converters from the XAML stack.</summary>
internal sealed partial class CompositeFontParser
{
    /// <summary>The XML namespace of composite font elements.</summary>
    private const string CompositeFontNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/composite-font";

    /// <summary>The XAML namespace that holds the key attribute.</summary>
    private const string XamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The XML namespace of the xml prefix.</summary>
    private const string XmlNamespace = "http://www.w3.org/XML/1998/namespace";

    /// <summary>The XML namespace of namespace declarations.</summary>
    private const string XmlnsNamespace = "http://www.w3.org/2000/xmlns/";

    /// <summary>The markup compatibility namespace, whose Ignorable attribute names ignorable namespace prefixes.</summary>
    private const string CompatibilityNamespace = "http://schemas.openxmlformats.org/markup-compatibility/2006";

    /// <summary>The local name of the attribute that lists ignorable namespace prefixes.</summary>
    private const string IgnorableAttribute = "Ignorable";

    /// <summary>The name of the element that selects one of several font families by operating system.</summary>
    private const string FontFamilyCollectionElement = "FontFamilyCollection";

    /// <summary>The name of the root element of a composite font.</summary>
    private const string FontFamilyElement = "FontFamily";

    /// <summary>The name of the baseline attribute.</summary>
    private const string BaselineAttribute = "Baseline";

    /// <summary>The name of the line spacing attribute.</summary>
    private const string LineSpacingAttribute = "LineSpacing";

    /// <summary>The name of the operating system attribute.</summary>
    private const string OsAttribute = "OS";

    /// <summary>The name of the family names property element.</summary>
    private const string FamilyNamesPropertyElement = "FontFamily.FamilyNames";

    /// <summary>The name of the element of a family name.</summary>
    private const string StringElement = "String";

    /// <summary>The name of the family typefaces property element.</summary>
    private const string FamilyTypefacesPropertyElement = "FontFamily.FamilyTypefaces";

    /// <summary>The name of the family typeface element.</summary>
    private const string FamilyTypefaceElement = "FamilyTypeface";

    /// <summary>The name of the family maps property element.</summary>
    private const string FamilyMapsPropertyElement = "FontFamily.FamilyMaps";

    /// <summary>The name of the family map element.</summary>
    private const string FamilyMapElement = "FontFamilyMap";

    /// <summary>The name of the key attribute.</summary>
    private const string KeyAttribute = "Key";

    /// <summary>The name of the language attribute.</summary>
    private const string LanguageAttribute = "Language";

    /// <summary>The name of the family name that is missing when a name element is empty.</summary>
    private const string NameAttribute = "Name";

    /// <summary>The name of the Mapping processing instruction.</summary>
    private const string MappingInstruction = "Mapping";

    /// <summary>The CLR namespace a composite font file may map an XML namespace to for family name elements.</summary>
    private const string SystemClrNamespace = "System";

    /// <summary>The length of the escape that begins a literal value with a brace.</summary>
    private const int EscapedBraceLength = 2;

    /// <summary>The prefix of an XML namespace that names a CLR namespace.</summary>
    private const string ClrNamespacePrefix = "clr-namespace:";

    /// <summary>The operating system names a family of a family collection can require; every one is at most the system RPF presents.</summary>
    private static readonly HashSet<string> OperatingSystemNames =
    [
        with(StringComparer.Ordinal),
        "WindowsXPSP2", "WindowsXPSP3", "WindowsVista", "WindowsVistaSP1", "WindowsVistaSP2", "Windows7", "Windows7SP1", "Windows8",
        "Windows8Point1", "Windows10", "Windows10TH2", "Windows10RS1", "Windows10RS2", "Windows10RS3", "Windows10RS4", "Windows10RS5",
    ];

    /// <summary>The parsed font.</summary>
    private readonly CompositeFontInfo _info = new();

    /// <summary>The namespaces of mapping processing instructions that map to the System CLR namespace.</summary>
    private readonly HashSet<string> _systemNamespaces = [with(StringComparer.Ordinal)];

    /// <summary>The namespaces declared ignorable by the markup compatibility attribute.</summary>
    private readonly HashSet<string> _ignorableNamespaces = [with(StringComparer.Ordinal)];

    /// <summary>The reader, or null once parsing has ended.</summary>
    private XmlReader? _reader;

    /// <summary>Initializes a new instance of the <see cref="CompositeFontParser"/> class and parses the file.</summary>
    /// <param name="stream">The stream to parse, closed when parsing ends.</param>
    /// <param name="source">The location of the file, reported by exceptions.</param>
    private CompositeFontParser(Stream stream, Uri? source)
    {
        var settings = new XmlReaderSettings { CloseInput = true, IgnoreComments = true, IgnoreWhitespace = false, DtdProcessing = DtdProcessing.Prohibit };
        _reader = XmlReader.Create(stream, settings, source?.AbsoluteUri);
        try
        {
            ParseDocument();
        }
        catch (XmlException x)
        {
            FailNotWellFormed(x);
        }
        catch (FormatException x)
        {
            FailFromValue(x);
        }
        catch (ArgumentException x)
        {
            FailFromValue(x);
        }
        finally
        {
            _reader.Dispose();
            _reader = null;
        }
    }

    /// <summary>Gets the reader of a running parse.</summary>
    private XmlReader Reader => _reader!;

    /// <summary>Reads a composite font file.</summary>
    /// <param name="stream">The stream of the file, closed when parsing ends.</param>
    /// <param name="source">The location of the file, reported by exceptions, or null.</param>
    /// <returns>The font.</returns>
    /// <exception cref="FileFormatException">The file is not well formed or not a composite font.</exception>
    internal static CompositeFontInfo Load(Stream stream, Uri? source)
    {
        ArgumentNullException.ThrowIfNull(stream);
        return new CompositeFontParser(stream, source)._info;
    }

    /// <summary>Reads one pseudo attribute of a processing instruction.</summary>
    /// <param name="data">The data of the instruction.</param>
    /// <param name="name">The attribute name.</param>
    /// <returns>The value, or null when the attribute is absent.</returns>
    private static string? ReadPseudoAttribute(string data, string name)
    {
        var start = data.IndexOf($"{name}=", StringComparison.Ordinal);
        if (start < 0)
        {
            return null;
        }

        var quote = start + name.Length + 1;
        if (quote >= data.Length || data[quote] is not ('"' or '\''))
        {
            return null;
        }

        var end = data.IndexOf(data[quote], quote + 1);
        return end < 0 ? null : data[(quote + 1)..end];
    }

    /// <summary>Parses the root element, which is a font family or a collection of font families.</summary>
    private void ParseDocument()
    {
        if (IsStartElement(FontFamilyElement, CompositeFontNamespace))
        {
            ParseFontFamilyElement();
        }
        else if (IsStartElement(FontFamilyCollectionElement, CompositeFontNamespace))
        {
            ParseFontFamilyCollectionElement();
        }
        else
        {
            FailUnknownElement();
        }
    }

    /// <summary>Selects the first font family of a collection whose required operating system is known and parses it.</summary>
    private void ParseFontFamilyCollectionElement()
    {
        while (Reader.Read())
        {
            if (Reader.NodeType == XmlNodeType.Element && Reader.GetAttribute(OsAttribute) is { } os && OperatingSystemNames.Contains(os))
            {
                ParseFontFamilyElement();
                return;
            }
        }

        Fail("No FontFamily element found in FontFamilyCollection that matches current OS or greater.");
    }

    /// <summary>Parses the font family element, its attributes and children.</summary>
    private void ParseFontFamilyElement()
    {
        ReadIgnorableNamespaces();
        ParseFontFamilyAttributes();
        if (Reader.IsEmptyElement)
        {
            VerifyCompositeFontInfo();
            _ = Reader.Read();
            return;
        }

        _ = Reader.Read();
        while (MoveToContent() != XmlNodeType.EndElement)
        {
            ParseFontFamilyChild();
        }

        VerifyCompositeFontInfo();
        Reader.ReadEndElement();
    }

    /// <summary>Parses the attributes of the font family element.</summary>
    private void ParseFontFamilyAttributes()
    {
        if (!Reader.MoveToFirstAttribute())
        {
            return;
        }

        do
        {
            if (IsCompositeFontAttribute())
            {
                ParseFontFamilyAttribute(Reader.LocalName);
            }
            else if (!IsIgnorableAttribute())
            {
                FailUnknownAttribute();
            }
        }
        while (Reader.MoveToNextAttribute());
        _ = Reader.MoveToElement();
    }

    /// <summary>Applies one attribute of the font family element.</summary>
    /// <param name="name">The local name of the attribute.</param>
    private void ParseFontFamilyAttribute(string name)
    {
        if (name == BaselineAttribute)
        {
            var value = GetAttributeAsDouble();
            CompositeFontInfo.VerifyNonNegativeMultiplierOfEm(nameof(CompositeFontInfo.Baseline), ref value);
            _info.Baseline = value;
        }
        else if (name == LineSpacingAttribute)
        {
            var value = GetAttributeAsDouble();
            CompositeFontInfo.VerifyPositiveMultiplierOfEm(nameof(CompositeFontInfo.LineSpacing), ref value);
            _info.LineSpacing = value;
        }
        else if (name != OsAttribute)
        {
            FailUnknownAttribute();
        }
    }

    /// <summary>Parses one child node of the font family element.</summary>
    private void ParseFontFamilyChild()
    {
        if (Reader.NodeType != XmlNodeType.Element || Reader.NamespaceURI != CompositeFontNamespace)
        {
            Reader.Skip();
            return;
        }

        var isEmpty = Reader.IsEmptyElement;
        var name = Reader.LocalName;
        if (name is not (FamilyNamesPropertyElement or FamilyTypefacesPropertyElement or FamilyMapsPropertyElement))
        {
            FailUnknownElement();
            return;
        }

        VerifyNoAttributes();
        _ = Reader.Read();
        if (isEmpty)
        {
            return;
        }

        ParsePropertyElementContent(name);
        Reader.ReadEndElement();
    }

    /// <summary>Parses the children of a property element of the font family.</summary>
    /// <param name="name">The local name of the property element.</param>
    private void ParsePropertyElementContent(string name)
    {
        if (name == FamilyNamesPropertyElement)
        {
            while (MoveToContent() == XmlNodeType.Element)
            {
                if (Reader.LocalName == StringElement && IsSystemNamespace(Reader.NamespaceURI))
                {
                    ParseFamilyNameElement();
                }
                else
                {
                    FailUnknownElement();
                }
            }
        }
        else if (name == FamilyTypefacesPropertyElement)
        {
            while (IsStartElement(FamilyTypefaceElement, CompositeFontNamespace))
            {
                ParseFamilyTypefaceElement();
            }
        }
        else
        {
            while (IsStartElement(FamilyMapElement, CompositeFontNamespace))
            {
                ParseFamilyMapElement();
            }
        }
    }

    /// <summary>Parses a family name element, which is a string keyed by its language.</summary>
    private void ParseFamilyNameElement()
    {
        XmlLanguage? language = null;
        if (Reader.MoveToFirstAttribute())
        {
            do
            {
                if (Reader.NamespaceURI == XamlNamespace && Reader.LocalName == KeyAttribute)
                {
                    language = GetAttributeAsXmlLanguage();
                }
                else if (!IsIgnorableAttribute())
                {
                    FailUnknownAttribute();
                }
            }
            while (Reader.MoveToNextAttribute());
            _ = Reader.MoveToElement();
        }

        if (language is null)
        {
            FailMissingAttribute(LanguageAttribute);
        }

        var familyName = Reader.ReadElementContentAsString();
        if (string.IsNullOrEmpty(familyName))
        {
            FailMissingAttribute(NameAttribute);
        }

        if (_info.FamilyNames.TryAdd(language!, familyName))
        {
            return;
        }

        Fail($"An item with the same key has already been added: '{language}'.");
    }

    /// <summary>Parses a family map element.</summary>
    private void ParseFamilyMapElement()
    {
        var map = new FontFamilyMap();
        if (Reader.MoveToFirstAttribute())
        {
            do
            {
                ParseFamilyMapAttribute(map);
            }
            while (Reader.MoveToNextAttribute());
            _ = Reader.MoveToElement();
        }

        ArgumentException.ThrowIfNullOrEmpty(map.Target);

        _info.Maps.Add(map);
        ParseEmptyElement();
    }

    /// <summary>Applies the attribute under the reader to a family map.</summary>
    /// <param name="map">The family map.</param>
    private void ParseFamilyMapAttribute(FontFamilyMap map)
    {
        if (!IsCompositeFontAttribute())
        {
            if (!IsIgnorableAttribute())
            {
                FailUnknownAttribute();
            }

            return;
        }

        var name = Reader.LocalName;
        if (name == "Unicode")
        {
            map.Unicode = GetAttributeValue();
        }
        else if (name == "Target")
        {
            map.Target = GetAttributeValue();
        }
        else if (name == "Scale")
        {
            map.Scale = GetAttributeAsDouble();
        }
        else if (name == LanguageAttribute)
        {
            map.Language = GetAttributeAsXmlLanguage();
        }
        else
        {
            FailUnknownAttribute();
        }
    }

    /// <summary>Advances past the current element, which must have no children in the composite font namespace.</summary>
    private void ParseEmptyElement()
    {
        if (Reader.IsEmptyElement)
        {
            _ = Reader.Read();
            return;
        }

        _ = Reader.Read();
        while (MoveToContent() != XmlNodeType.EndElement)
        {
            if (Reader.NodeType == XmlNodeType.Element && Reader.NamespaceURI == CompositeFontNamespace)
            {
                FailUnknownElement();
            }
            else
            {
                Reader.Skip();
            }
        }

        Reader.ReadEndElement();
    }

    /// <summary>Checks that the current element has no attributes besides ignorable ones.</summary>
    private void VerifyNoAttributes()
    {
        if (!Reader.MoveToFirstAttribute())
        {
            return;
        }

        do
        {
            if (!IsIgnorableAttribute())
            {
                FailUnknownAttribute();
            }
        }
        while (Reader.MoveToNextAttribute());
        _ = Reader.MoveToElement();
    }

    /// <summary>Checks the minimum information of a font: a family map and a family name.</summary>
    private void VerifyCompositeFontInfo()
    {
        if (_info.Maps.Count == 0)
        {
            Fail($"Missing required element '{FamilyMapElement}'.");
        }

        if (_info.FamilyNames.Count != 0)
        {
            return;
        }

        Fail($"Missing required element '{StringElement}'.");
    }

    /// <summary>Moves to the next content node, recording the namespace mappings of processing instructions on the way.</summary>
    /// <returns>The type of the node.</returns>
    private XmlNodeType MoveToContent()
    {
        do
        {
            var type = Reader.NodeType;
            if (type is XmlNodeType.CDATA or XmlNodeType.Element or XmlNodeType.EndElement or XmlNodeType.EntityReference or XmlNodeType.EndEntity)
            {
                return type;
            }

            if (type == XmlNodeType.ProcessingInstruction && Reader.Name == MappingInstruction)
            {
                RecordMapping(Reader.Value);
            }
        }
        while (Reader.Read());

        return Reader.NodeType;
    }

    /// <summary>Moves to content and tests for a start element.</summary>
    /// <param name="localName">The local name.</param>
    /// <param name="namespaceUri">The namespace.</param>
    /// <returns>Whether the reader is on the element.</returns>
    private bool IsStartElement(string localName, string namespaceUri)
    {
        _ = MoveToContent();
        return Reader.IsStartElement(localName, namespaceUri);
    }

    /// <summary>Reads the markup compatibility attribute that lists ignorable namespace prefixes of the current element.</summary>
    private void ReadIgnorableNamespaces()
    {
        if (Reader.GetAttribute(IgnorableAttribute, CompatibilityNamespace) is not { } prefixes)
        {
            return;
        }

        foreach (var prefix in prefixes.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (Reader.LookupNamespace(prefix) is { } uri)
            {
                _ = _ignorableNamespaces.Add(uri);
            }
        }
    }

    /// <summary>Records the namespace a Mapping processing instruction maps to the System CLR namespace.</summary>
    /// <param name="data">The data of the instruction, such as <c>XmlNamespace="x" ClrNamespace="System" Assembly="mscorlib"</c>.</param>
    private void RecordMapping(string data)
    {
        var xmlNamespace = ReadPseudoAttribute(data, nameof(XmlNamespace));
        var clrNamespace = ReadPseudoAttribute(data, "ClrNamespace");
        if (xmlNamespace is null || clrNamespace != SystemClrNamespace)
        {
            return;
        }

        _ = _systemNamespaces.Add(xmlNamespace);
    }

    /// <summary>Checks whether a namespace names the System CLR namespace, which holds the string type of family names.</summary>
    /// <param name="xmlNamespace">The XML namespace.</param>
    /// <returns>Whether elements of the namespace are strings.</returns>
    private bool IsSystemNamespace(string xmlNamespace) =>
        _systemNamespaces.Contains(xmlNamespace)
        || (xmlNamespace.StartsWith($"{ClrNamespacePrefix}{SystemClrNamespace}", StringComparison.Ordinal)
            && (xmlNamespace.Length == ClrNamespacePrefix.Length + SystemClrNamespace.Length || xmlNamespace[ClrNamespacePrefix.Length + SystemClrNamespace.Length] == ';'));

    /// <summary>Checks whether the attribute under the reader belongs to the composite font vocabulary: no namespace, or the composite font namespace.</summary>
    /// <returns>Whether the attribute is a composite font attribute.</returns>
    private bool IsCompositeFontAttribute()
    {
        var ns = Reader.NamespaceURI;
        return string.IsNullOrEmpty(ns) || ns == CompositeFontNamespace;
    }

    /// <summary>Checks whether the attribute under the reader can be ignored: XML and namespace declarations, markup compatibility and declared ignorable namespaces.</summary>
    /// <returns>Whether the attribute is ignorable.</returns>
    private bool IsIgnorableAttribute()
    {
        var ns = Reader.NamespaceURI;
        return ns is XmlNamespace or XmlnsNamespace or CompatibilityNamespace || _ignorableNamespaces.Contains(ns);
    }

    /// <summary>Reads the value of the attribute under the reader, honoring the escape of a leading brace.</summary>
    /// <returns>The value.</returns>
    private string GetAttributeValue()
    {
        var value = Reader.Value;
        if (string.IsNullOrEmpty(value) || value[0] != '{')
        {
            return value;
        }

        if (value.Length > 1 && value[1] == '}')
        {
            return value[EscapedBraceLength..];
        }

        FailAttributeValue();
        return value;
    }

    /// <summary>Reads the value of the attribute under the reader as a number in the invariant culture.</summary>
    /// <returns>The number.</returns>
    private double GetAttributeAsDouble()
    {
        if (double.TryParse(GetAttributeValue(), NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            return value;
        }

        FailAttributeValue();
        return 0;
    }

    /// <summary>Reads the value of the attribute under the reader as a language.</summary>
    /// <returns>The language.</returns>
    private XmlLanguage GetAttributeAsXmlLanguage() => XmlLanguage.GetLanguage(GetAttributeValue());
}

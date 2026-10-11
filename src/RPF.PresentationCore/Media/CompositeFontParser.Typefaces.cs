// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/FontFace/CompositeFontParser.cs.
using System.Xml;

namespace System.Windows.Media;

/// <summary>Typeface definitions and error reporting of the composite font parser.</summary>
internal sealed partial class CompositeFontParser
{
    /// <summary>The name of the element that holds the device font character metrics of a typeface.</summary>
    private const string DeviceFontCharacterMetricsPropertyElement = "FamilyTypeface.DeviceFontCharacterMetrics";

    /// <summary>The name of a character metrics element.</summary>
    private const string CharacterMetricsElement = "CharacterMetrics";

    /// <summary>The name of the attribute with the metrics of a character.</summary>
    private const string MetricsAttribute = "Metrics";

    /// <summary>Parses a family typeface element, its attributes and children.</summary>
    private void ParseFamilyTypefaceElement()
    {
        var face = new FamilyTypeface();
        ParseFamilyTypefaceAttributes(face);
        if (Reader.IsEmptyElement)
        {
            _ = Reader.Read();
        }
        else
        {
            _ = Reader.Read();
            while (MoveToContent() != XmlNodeType.EndElement)
            {
                ParseFamilyTypefaceChild(face);
            }

            Reader.ReadEndElement();
        }

        _info.Typefaces.Add(face);
    }

    /// <summary>Parses one child node of a family typeface element.</summary>
    /// <param name="face">The typeface that receives the character metrics.</param>
    private void ParseFamilyTypefaceChild(FamilyTypeface face)
    {
        if (Reader.NodeType != XmlNodeType.Element || Reader.NamespaceURI != CompositeFontNamespace)
        {
            Reader.Skip();
            return;
        }

        if (Reader.LocalName != DeviceFontCharacterMetricsPropertyElement)
        {
            FailUnknownElement();
            return;
        }

        VerifyNoAttributes();
        if (Reader.IsEmptyElement)
        {
            _ = Reader.Read();
            return;
        }

        _ = Reader.Read();
        while (MoveToContent() == XmlNodeType.Element)
        {
            if (Reader.LocalName == CharacterMetricsElement)
            {
                ParseCharacterMetricsElement(face);
            }
            else
            {
                FailUnknownElement();
            }
        }

        Reader.ReadEndElement();
    }

    /// <summary>Parses the attributes of a family typeface element.</summary>
    /// <param name="face">The typeface that receives the values.</param>
    private void ParseFamilyTypefaceAttributes(FamilyTypeface face)
    {
        if (!Reader.MoveToFirstAttribute())
        {
            return;
        }

        do
        {
            if (IsCompositeFontAttribute())
            {
                ParseFamilyTypefaceAttribute(face, Reader.LocalName);
            }
            else if (!IsIgnorableAttribute())
            {
                FailUnknownAttribute();
            }
        }
        while (Reader.MoveToNextAttribute());
        _ = Reader.MoveToElement();
    }

    /// <summary>Applies one attribute of a family typeface element.</summary>
    /// <param name="face">The typeface.</param>
    /// <param name="name">The local name of the attribute.</param>
    private void ParseFamilyTypefaceAttribute(FamilyTypeface face, string name)
    {
        if (name == "Style")
        {
            face.Style = ConvertAttribute(static text => (FontStyle)new FontStyleConverter().ConvertFromInvariantString(text)!);
        }
        else if (name == "Weight")
        {
            face.Weight = ConvertAttribute(static text => (FontWeight)new FontWeightConverter().ConvertFromInvariantString(text)!);
        }
        else if (name == "Stretch")
        {
            face.Stretch = ConvertAttribute(static text => (FontStretch)new FontStretchConverter().ConvertFromInvariantString(text)!);
        }
        else if (name == "DeviceFontName")
        {
            face.DeviceFontName = GetAttributeValue();
        }
        else
        {
            ParseFamilyTypefaceMetric(face, name);
        }
    }

    /// <summary>Applies a numeric metric attribute of a family typeface element.</summary>
    /// <param name="face">The typeface.</param>
    /// <param name="name">The local name of the attribute.</param>
    private void ParseFamilyTypefaceMetric(FamilyTypeface face, string name)
    {
        if (name == "UnderlinePosition")
        {
            face.UnderlinePosition = GetAttributeAsDouble();
        }
        else if (name == "UnderlineThickness")
        {
            face.UnderlineThickness = GetAttributeAsDouble();
        }
        else if (name == "StrikethroughPosition")
        {
            face.StrikethroughPosition = GetAttributeAsDouble();
        }
        else if (name == "StrikethroughThickness")
        {
            face.StrikethroughThickness = GetAttributeAsDouble();
        }
        else if (name == "CapsHeight")
        {
            face.CapsHeight = GetAttributeAsDouble();
        }
        else if (name == "XHeight")
        {
            face.XHeight = GetAttributeAsDouble();
        }
        else
        {
            FailUnknownAttribute();
        }
    }

    /// <summary>Converts the value of the attribute under the reader, reporting a value the converter rejects as an invalid attribute value.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="convert">The conversion of the text.</param>
    /// <returns>The converted value.</returns>
    private T ConvertAttribute<T>(Func<string, T> convert)
    {
        try
        {
            return convert(GetAttributeValue());
        }
        catch (Exception x) when (x is FormatException or NotSupportedException or ArgumentException)
        {
            FailAttributeValue();
            throw;
        }
    }

    /// <summary>Parses a character metrics element and adds it to the typeface.</summary>
    /// <param name="face">The typeface that receives the metrics.</param>
    private void ParseCharacterMetricsElement(FamilyTypeface face)
    {
        string? key = null;
        string? metrics = null;
        if (Reader.MoveToFirstAttribute())
        {
            do
            {
                if (Reader.NamespaceURI == XamlNamespace && Reader.LocalName == KeyAttribute)
                {
                    key = GetAttributeValue();
                }
                else if (IsCompositeFontAttribute() && Reader.LocalName == MetricsAttribute)
                {
                    metrics = GetAttributeValue();
                }
                else if (!IsIgnorableAttribute())
                {
                    FailUnknownAttribute();
                }
            }
            while (Reader.MoveToNextAttribute());
            _ = Reader.MoveToElement();
        }

        if (key is null)
        {
            FailMissingAttribute(KeyAttribute);
        }

        if (metrics is null)
        {
            FailMissingAttribute(MetricsAttribute);
        }

        face.DeviceFontCharacterMetrics.Add(CharacterMetricsDictionary.ConvertKey(key!), new(metrics!));
        ParseEmptyElement();
    }

    /// <summary>Fails because the XML is not well formed.</summary>
    /// <param name="x">The XML exception.</param>
    private void FailNotWellFormed(Exception x) =>
        throw new FileFormatException(CreateSource(), x);

    /// <summary>Fails because a value was rejected while the reader was on an attribute or inside an element.</summary>
    /// <param name="x">The rejecting exception.</param>
    private void FailFromValue(Exception x)
    {
        if (Reader.NodeType == XmlNodeType.Attribute)
        {
            Fail($"Invalid value for {Reader.LocalName} attribute: {x.Message}", x);
        }

        Fail(x.Message, x);
    }

    /// <summary>Fails because an attribute value is invalid.</summary>
    private void FailAttributeValue() => Fail($"Invalid value for {Reader.LocalName} attribute.");

    /// <summary>Fails because of an element the vocabulary does not have.</summary>
    private void FailUnknownElement() =>
        Fail($"'{Reader.LocalName}' element in XML namespace '{Reader.NamespaceURI}' not recognized. Note that element names are case sensitive.");

    /// <summary>Fails because of an attribute the vocabulary does not have.</summary>
    private void FailUnknownAttribute() =>
        Fail($"'{Reader.LocalName}' attribute in XML namespace '{Reader.NamespaceURI}' not recognized. Note that attribute names are case sensitive.");

    /// <summary>Fails because a required attribute is absent.</summary>
    /// <param name="name">The attribute name.</param>
    private void FailMissingAttribute(string name) => Fail($"Missing required attribute '{name}'.");

    /// <summary>Fails with a message.</summary>
    /// <param name="message">The message.</param>
    private void Fail(string message) => Fail(message, null);

    /// <summary>Fails with a message and the exception that caused it.</summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The cause, or null.</param>
    private void Fail(string message, Exception? innerException) =>
        throw new FileFormatException(CreateSource(), message, innerException);

    /// <summary>Gets the location of the file for an exception.</summary>
    /// <returns>The location, or null when the stream had none.</returns>
    private Uri? CreateSource() =>
        Reader.BaseURI is { Length: > 0 } baseUri ? new(baseUri, UriKind.RelativeOrAbsolute) : null;
}

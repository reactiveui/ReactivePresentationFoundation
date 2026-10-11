// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Packaging/XPSSignatureDefinition.cs.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows.Markup;
using System.Xml;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Describes a signature that a fixed document asks for: who should sign, where, by when and with what intent.</summary>
[SuppressMessage("Design", "SST2016", Justification = "WPF declares these members as DateTime.")]
public class XpsSignatureDefinition
{
    /// <summary>The attribute that names the requested signer.</summary>
    private const string SignerNameAttribute = "SignerName";

    /// <summary>The attribute that identifies the signature spot.</summary>
    private const string SpotIdAttribute = "SpotID";

    /// <summary>The attribute that holds the language of the definition.</summary>
    private const string LanguageAttribute = "xml:lang";

    /// <summary>The element that places the signature spot on a page.</summary>
    private const string SpotLocationElement = nameof(SpotLocation);

    /// <summary>The attribute that names the page of the signature spot.</summary>
    private const string PageUriAttribute = "PageURI";

    /// <summary>The attribute that holds the horizontal position of the signature spot.</summary>
    private const string StartXAttribute = nameof(Packaging.SpotLocation.StartX);

    /// <summary>The attribute that holds the vertical position of the signature spot.</summary>
    private const string StartYAttribute = nameof(Packaging.SpotLocation.StartY);

    /// <summary>The element that holds the signing intent.</summary>
    private const string IntentElement = nameof(Intent);

    /// <summary>The element that holds the date to sign by.</summary>
    private const string SignByElement = nameof(SignBy);

    /// <summary>The element that holds the place of signing.</summary>
    private const string SigningLocationElement = "SigningLocation";

    /// <summary>Gets or sets the language of the definition.</summary>
    public CultureInfo Culture
    {
        get;
        set
        {
            field = value;
            HasBeenModified = true;
        }
    }

    /// <summary>Gets or sets a value indicating whether the definition changed since it was read or written.</summary>
    public bool HasBeenModified { get; set; }

    /// <summary>Gets or sets the statement the signer agrees to by signing.</summary>
    public string Intent
    {
        get;
        set
        {
            field = value;
            HasBeenModified = true;
        }
    }

    /// <summary>Gets or sets the name of the person who is asked to sign.</summary>
    public string RequestedSigner
    {
        get;
        set
        {
            field = value;
            HasBeenModified = true;
        }
    }

    /// <summary>Gets or sets the date and time by which the document should be signed.</summary>
    public DateTime? SignBy
    {
        get;
        set
        {
            field = value;
            HasBeenModified = true;
        }
    }

    /// <summary>Gets or sets the place where the document is signed.</summary>
    public string SigningLocale
    {
        get;
        set
        {
            field = value;
            HasBeenModified = true;
        }
    }

    /// <summary>Gets or sets the identifier of the signature spot, which a signature refers to.</summary>
    public Guid? SpotId
    {
        get;
        set
        {
            field = value;
            HasBeenModified = true;
        }
    }

    /// <summary>Gets or sets the page and position where the signature is shown.</summary>
    public SpotLocation SpotLocation
    {
        get;
        set
        {
            field = value;
            HasBeenModified = true;
        }
    }

    /// <summary>Writes the definition as a SignatureDefinition element.</summary>
    /// <param name="writer">The writer positioned inside the SignatureDefinitions element.</param>
    /// <exception cref="XpsPackagingException">The definition has no spot identifier.</exception>
    internal void WriteXml(XmlWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteStartElement(XpsNames.SignatureDefinition, XpsNames.SignatureDefinitionsNamespace);
        if (SpotId is not { } spotId)
        {
            throw new XpsPackagingException(XpsMessages.SpotIdRequiredAttribute);
        }

        writer.WriteAttributeString(SpotIdAttribute, XmlConvert.EncodeName(spotId.ToString()));
        if (RequestedSigner is not null)
        {
            writer.WriteAttributeString(SignerNameAttribute, RequestedSigner);
        }

        if (Culture is not null)
        {
            writer.WriteAttributeString(LanguageAttribute, XmlLanguage.GetLanguage(Culture.Name).ToString());
        }

        WriteSpotLocation(writer);
        WriteTextElement(writer, IntentElement, Intent);
        WriteTextElement(writer, SignByElement, SignBy is { } signBy ? $"{signBy.ToUniversalTime().ToString("s", DateTimeFormatInfo.InvariantInfo)}Z" : null);
        WriteTextElement(writer, SigningLocationElement, SigningLocale);
        writer.WriteEndElement();
        HasBeenModified = false;
    }

    /// <summary>Reads the definition from a SignatureDefinition element.</summary>
    /// <param name="reader">The reader positioned on the start of the element.</param>
    /// <exception cref="XpsPackagingException">The reader is not on a SignatureDefinition element, or the element has unknown content.</exception>
    internal void ReadXml(XmlReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        if (reader.NodeType != XmlNodeType.Element || reader.Name != XpsNames.SignatureDefinition)
        {
            throw new XpsPackagingException(XpsMessages.NotSignatureDefinitionElement);
        }

        // An empty element has no end tag to wait for.
        var isEmpty = reader.IsEmptyElement;
        ReadAttributes(reader);
        while (!isEmpty && reader.Read())
        {
            if (reader.NodeType == XmlNodeType.Element)
            {
                ReadElement(reader);
            }
            else if (reader.NodeType == XmlNodeType.EndElement && reader.Name == XpsNames.SignatureDefinition)
            {
                return;
            }
        }
    }

    /// <summary>Writes an element that holds text, when there is text.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="name">The local name of the element.</param>
    /// <param name="text">The text, or null to write nothing.</param>
    private static void WriteTextElement(XmlWriter writer, string name, string text)
    {
        if (text is null)
        {
            return;
        }

        writer.WriteStartElement(name);
        writer.WriteString(text);
        writer.WriteEndElement();
    }

    /// <summary>Reads the text of the element the reader is on.</summary>
    /// <param name="reader">The reader positioned on the start of the element.</param>
    /// <returns>The first text node of the element, or null when it has none.</returns>
    private static string ReadText(XmlReader reader)
    {
        if (reader.IsEmptyElement)
        {
            return null;
        }

        while (reader.Read())
        {
            if (reader.NodeType == XmlNodeType.Text)
            {
                return reader.Value;
            }

            if (reader.NodeType == XmlNodeType.EndElement)
            {
                return null;
            }
        }

        return null;
    }

    /// <summary>Writes the spot location element, when the definition has a spot location.</summary>
    /// <param name="writer">The writer.</param>
    private void WriteSpotLocation(XmlWriter writer)
    {
        if (SpotLocation is not { } location)
        {
            return;
        }

        writer.WriteStartElement(SpotLocationElement);
        var page = new Uri(location.PageUri.GetComponents(UriComponents.SerializationInfoString, UriFormat.SafeUnescaped), UriKind.RelativeOrAbsolute);
        writer.WriteAttributeString(PageUriAttribute, page.GetComponents(UriComponents.SerializationInfoString, UriFormat.UriEscaped));
        writer.WriteAttributeString(StartXAttribute, location.StartX.ToString(CultureInfo.InvariantCulture));
        writer.WriteAttributeString(StartYAttribute, location.StartY.ToString(CultureInfo.InvariantCulture));
        writer.WriteEndElement();
    }

    /// <summary>Reads the attributes of the definition element or of its spot location element.</summary>
    /// <param name="reader">The reader positioned on the start of the element.</param>
    private void ReadAttributes(XmlReader reader)
    {
        if (!reader.HasAttributes)
        {
            return;
        }

        var element = reader.Name;
        while (reader.MoveToNextAttribute())
        {
            if (element == XpsNames.SignatureDefinition)
            {
                ReadDefinitionAttribute(reader.Name, reader.Value);
            }
            else if (element == SpotLocationElement)
            {
                ReadSpotLocationAttribute(reader.Name, reader.Value);
            }
        }

        _ = reader.MoveToElement();
    }

    /// <summary>Takes one attribute of the definition element.</summary>
    /// <param name="name">The name of the attribute.</param>
    /// <param name="value">The value of the attribute.</param>
    private void ReadDefinitionAttribute(string name, string value)
    {
        if (name == SignerNameAttribute)
        {
            RequestedSigner = value;
        }
        else if (name == SpotIdAttribute)
        {
            SpotId = Guid.TryParse(XmlConvert.DecodeName(value), out var spotId) ? spotId : null;
        }
        else if (name == LanguageAttribute)
        {
            Culture = new(value);
        }
        else
        {
            throw new XpsPackagingException(XpsMessages.NotValidSignatureDefinitionAttribute(name));
        }
    }

    /// <summary>Takes one attribute of the spot location element.</summary>
    /// <param name="name">The name of the attribute.</param>
    /// <param name="value">The value of the attribute.</param>
    private void ReadSpotLocationAttribute(string name, string value)
    {
        var location = SpotLocation ??= new();
        if (name == StartXAttribute)
        {
            location.StartX = double.Parse(value, CultureInfo.InvariantCulture);
        }
        else if (name == StartYAttribute)
        {
            location.StartY = double.Parse(value, CultureInfo.InvariantCulture);
        }
        else if (name == PageUriAttribute)
        {
            location.PageUri = new(value, UriKind.Relative);
        }
        else
        {
            throw new XpsPackagingException(XpsMessages.NotValidSignatureDefinitionAttribute(name));
        }
    }

    /// <summary>Takes one child element of the definition.</summary>
    /// <param name="reader">The reader positioned on the start of the child element.</param>
    private void ReadElement(XmlReader reader)
    {
        if (reader.Name == SpotLocationElement)
        {
            ReadAttributes(reader);
        }
        else if (reader.Name == IntentElement)
        {
            Intent = ReadText(reader);
        }
        else if (reader.Name == SignByElement)
        {
            SignBy = DateTime.Parse(ReadText(reader), CultureInfo.InvariantCulture);
        }
        else if (reader.Name == SigningLocationElement)
        {
            SigningLocale = ReadText(reader);
        }
        else
        {
            throw new XpsPackagingException(XpsMessages.NotValidSignatureDefinitionElement(reader.Name));
        }
    }
}

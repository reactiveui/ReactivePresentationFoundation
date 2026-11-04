// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from pinned dotnet/wpf 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.Globalization;
using System.IO;
using System.Xml;

namespace System.Printing;

/// <summary>Stores and serializes an XML PrintTicket.</summary>
/// <remarks>
/// This initial portable implementation supports XML loading, preservation, validation,
/// cloning, and serialization. Strongly typed printing settings are not yet implemented.
/// </remarks>
public sealed class PrintTicket
{
    /// <summary>The Print Schema framework namespace.</summary>
    private const string FrameworkNamespace = "http://schemas.microsoft.com/windows/2003/08/printing/printschemaframework";

    /// <summary>The standard printing keywords namespace.</summary>
    private const string KeywordNamespace = "http://schemas.microsoft.com/windows/2003/08/printing/printschemakeywords";

    /// <summary>The XML Schema instance namespace.</summary>
    private const string InstanceNamespace = "http://www.w3.org/2001/XMLSchema-instance";

    /// <summary>The XML Schema namespace.</summary>
    private const string SchemaNamespace = "http://www.w3.org/2001/XMLSchema";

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
        var stream = new MemoryStream();
        _document.Save(stream);
        stream.Position = 0;
        return stream;
    }

    /// <summary>Saves the ticket at the current position of the specified stream.</summary>
    /// <param name="outStream">The output stream; its position is not reset.</param>
    public void SaveTo(Stream outStream)
    {
        ArgumentNullException.ThrowIfNull(outStream);
        _document.Save(outStream);
    }

    /// <summary>Creates a PrintTicket format exception.</summary>
    /// <param name="detail">The validation error.</param>
    /// <param name="innerException">The parser exception, when present.</param>
    /// <returns>The formatted exception.</returns>
    private static FormatException InvalidXml(string detail, Exception? innerException = null) =>
        new($"PrintTicket XML is not well-formed. {detail}", innerException);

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

            if (child is not XmlElement element || child.LocalName is not ("Feature" or "ParameterInit" or "Property"))
            {
                throw InvalidXml($"'{child.Name}' is not a valid child element of root element.");
            }

            if (element.GetAttribute("name", string.Empty).Length == 0)
            {
                throw InvalidXml($"'{child.Name}' child element of root element is missing the required 'name' attribute.");
            }
        }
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

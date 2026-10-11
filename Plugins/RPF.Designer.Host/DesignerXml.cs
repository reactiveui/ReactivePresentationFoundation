// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xml;
using System.Xml.Linq;

namespace RPF.Designer.Host;

/// <summary>Reads project and preview XML without processing document type declarations.</summary>
internal static class DesignerXml
{
    /// <summary>Parses XML text with the requested source-location behavior.</summary>
    internal static XDocument Parse(string text, LoadOptions options = LoadOptions.None)
    {
        using var input = new StringReader(text);
        using var reader = XmlReader.Create(input, CreateSettings());
        return XDocument.Load(reader, options);
    }

    /// <summary>Loads an XML file while retaining its declared encoding.</summary>
    internal static XDocument Load(string file, LoadOptions options = LoadOptions.None)
    {
        using var reader = XmlReader.Create(file, CreateSettings());
        return XDocument.Load(reader, options);
    }

    private static XmlReaderSettings CreateSettings() => new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
    };
}

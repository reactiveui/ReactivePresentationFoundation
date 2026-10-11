// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Windows.Xps.Packaging;
using System.Windows.Xps.Serialization;
using System.Xml.Linq;

namespace RPF.Printing.Tests;

/// <summary>Saves objects into XPS packages in memory and reads the written parts back.</summary>
internal static class XpsSavedPackage
{
    /// <summary>The namespace of fixed page markup.</summary>
    internal static readonly XNamespace Xps = "http://schemas.microsoft.com/xps/2005/06";

    /// <summary>Saves an object into a new package.</summary>
    /// <param name="stream">The stream that receives the package.</param>
    /// <param name="serializedObject">The object to save.</param>
    /// <param name="configure">Subscribes to the events of the manager, or null.</param>
    internal static void Save(MemoryStream stream, object serializedObject, Action<XpsSerializationManager>? configure = null)
    {
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        using var document = new XpsDocument(package);
        var manager = new XpsSerializationManager(new XpsPackagingPolicy(document), false);
        configure?.Invoke(manager);
        manager.SaveAsXaml(serializedObject);
    }

    /// <summary>Opens a sequence, a document and a page through a packaging policy and starts their markup.</summary>
    /// <param name="policy">The policy.</param>
    internal static void StartPage(XpsPackagingPolicy policy)
    {
        policy.AcquireXmlWriterForFixedDocumentSequence().WriteStartElement("FixedDocumentSequence", Xps.NamespaceName);
        policy.AcquireXmlWriterForFixedDocument().WriteStartElement("FixedDocument", Xps.NamespaceName);
        var page = policy.AcquireXmlWriterForFixedPage();
        page.WriteStartElement("FixedPage", Xps.NamespaceName);
        page.WriteAttributeString("Width", "816");
        page.WriteAttributeString("Height", "1056");
        page.WriteAttributeString("xml", "lang", null, "en-US");
    }

    /// <summary>Puts the open page together and releases the page, the document and the sequence.</summary>
    /// <param name="policy">The policy.</param>
    internal static void FinishPage(XpsPackagingPolicy policy)
    {
        policy.PreCommitCurrentPage();
        policy.ReleaseXmlWriterForFixedPage();
        policy.ReleaseXmlWriterForFixedDocument();
        policy.ReleaseXmlWriterForFixedDocumentSequence();
    }

    /// <summary>Reads the number of pages of every document of a package.</summary>
    /// <param name="stream">The package data.</param>
    /// <returns>The page counts, in document order.</returns>
    internal static List<int> ReadPageCounts(MemoryStream stream)
    {
        using var package = Package.Open(stream, FileMode.Open, FileAccess.Read);
        using var document = new XpsDocument(package);
        var counts = new List<int>();
        foreach (var fixedDocument in document.FixedDocumentSequenceReader.FixedDocuments)
        {
            counts.Add(fixedDocument.FixedPages.Count);
        }

        return counts;
    }

    /// <summary>Reads the markup of a page of a package.</summary>
    /// <param name="stream">The package data.</param>
    /// <param name="documentIndex">The zero-based position of the document.</param>
    /// <param name="pageIndex">The zero-based position of the page.</param>
    /// <returns>The root element of the page.</returns>
    internal static XElement ReadPage(MemoryStream stream, int documentIndex, int pageIndex)
    {
        using var package = Package.Open(stream, FileMode.Open, FileAccess.Read);
        using var document = new XpsDocument(package);
        var page = document.FixedDocumentSequenceReader.FixedDocuments[documentIndex].FixedPages[pageIndex];
        return XDocument.Load(page.XmlReader).Root!;
    }

    /// <summary>Reads the part names of the images every page of the first document is related to.</summary>
    /// <param name="stream">The package data.</param>
    /// <returns>The image part names of each page, in page order.</returns>
    internal static List<List<string>> ReadPageImages(MemoryStream stream)
    {
        using var package = Package.Open(stream, FileMode.Open, FileAccess.Read);
        using var document = new XpsDocument(package);
        var result = new List<List<string>>();
        foreach (var page in document.FixedDocumentSequenceReader.FixedDocuments[0].FixedPages)
        {
            var names = new List<string>();
            foreach (var image in page.Images)
            {
                names.Add(image.Uri.OriginalString);
            }

            result.Add(names);
        }

        return result;
    }

    /// <summary>Reads the fonts every page of the first document is related to.</summary>
    /// <param name="stream">The package data.</param>
    /// <returns>The fonts of each page, in page order, with their data as plain font files.</returns>
    internal static List<List<SavedFont>> ReadPageFonts(MemoryStream stream)
    {
        using var package = Package.Open(stream, FileMode.Open, FileAccess.Read);
        using var document = new XpsDocument(package);
        var result = new List<List<SavedFont>>();
        foreach (var page in document.FixedDocumentSequenceReader.FixedDocuments[0].FixedPages)
        {
            var fonts = new List<SavedFont>();
            foreach (var font in page.Fonts)
            {
                using var data = new MemoryStream();
                font.GetStream().CopyTo(data);
                var bytes = data.ToArray();
                if (font.IsObfuscated)
                {
                    XpsFont.ObfuscateFontData(bytes, Guid.Parse(Path.GetFileNameWithoutExtension(font.Uri.OriginalString)));
                }

                fonts.Add(new(font.Uri.OriginalString, font.IsObfuscated, font.IsRestricted, bytes));
            }

            result.Add(fonts);
        }

        return result;
    }

    /// <summary>Counts the elements of a name in page markup.</summary>
    /// <param name="page">The root element of the page.</param>
    /// <param name="name">The local name of the elements.</param>
    /// <returns>The number of elements.</returns>
    internal static int CountElements(XElement page, string name)
    {
        var count = 0;
        foreach (var unused in page.Descendants(Xps + name))
        {
            count++;
        }

        return count;
    }

    /// <summary>Finds the first element of a name in page markup.</summary>
    /// <param name="page">The root element of the page.</param>
    /// <param name="name">The local name of the element.</param>
    /// <returns>The element.</returns>
    internal static XElement First(XElement page, string name)
    {
        using var elements = page.Descendants(Xps + name).GetEnumerator();
        return elements.MoveNext() ? elements.Current : throw new InvalidOperationException($"The page has no '{name}' element.");
    }

    /// <summary>Reads an attribute of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="name">The attribute name.</param>
    /// <returns>The value, or null when the element has no such attribute.</returns>
    internal static string? Attribute(XElement element, string name) => (string?)element.Attribute(name);

    /// <summary>A font part read back from a package.</summary>
    /// <param name="Uri">The part name.</param>
    /// <param name="IsObfuscated">Whether the part is stored obfuscated.</param>
    /// <param name="IsRestricted">Whether the document marks the font as restricted.</param>
    /// <param name="Data">The font data, with the obfuscation undone.</param>
    internal sealed record SavedFont(string Uri, bool IsObfuscated, bool IsRestricted, byte[] Data);
}

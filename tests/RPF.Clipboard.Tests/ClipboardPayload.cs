// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Compression;
using System.Text;

namespace RPF.Clipboard.Tests;

/// <summary>Supplies distinct representations for native cross-process transfer.</summary>
internal static class ClipboardPayload
{
    /// <summary>The encoded one-pixel image used by standard image and RTF representations.</summary>
    private const string ImageBase64 = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=";

    /// <summary>Builds independent rich-text and binary representations.</summary>
    /// <param name="nonce">Identifies this transfer so stale clipboard contents cannot pass.</param>
    /// <returns>The expected raw payloads.</returns>
    internal static Dictionary<string, byte[]> Create(string nonce) => new(StringComparer.Ordinal)
    {
        ["UnicodeText"] = Encoding.UTF8.GetBytes($"RPF {nonce} café λ"),
        ["Rich Text Format"] = RichText(nonce),
        ["HTML Format"] = Encoding.UTF8.GetBytes($"<p data-transfer=\"{nonce}\">RPF <b>café</b></p>"),
        ["Xaml"] = Encoding.UTF8.GetBytes($"<Section xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"><Paragraph>{nonce}</Paragraph></Section>"),
        ["XamlPackage"] = Package(nonce),
        ["Bitmap"] = Convert.FromBase64String(ImageBase64),
    };

    /// <summary>Transfers an encoded rich document, including font/color tables, Unicode, links and an image.</summary>
    /// <param name="nonce">The transfer identifier.</param>
    /// <returns>The exact UTF-8 encoded RTF document bytes expected from the OS pasteboard.</returns>
    private static byte[] RichText(string nonce)
    {
        var image = Convert.ToHexString(Convert.FromBase64String(ImageBase64));
        return Encoding.UTF8.GetBytes($$$"""
            {\rtf1\ansi\ansicpg1252\uc1\deff0{\fonttbl{\f0\fnil Arial;}}{\colortbl;\red18\green52\blue86;}
            \pard\f0\fs24 RPF {{{nonce}}} \b bold\b0\par
            caf\'e9 \u955? \u-10179?\u-8638?\par
            {\field{\*\fldinst HYPERLINK "https://example.com/rpf"}{\fldrslt\ul\cf1 linked text}}
            {\pict\pngblip {{{image}}}}
            }
            """);
    }

    /// <summary>Creates a deterministic OPC package containing a rich document.</summary>
    /// <param name="nonce">The transfer identifier.</param>
    /// <returns>The packaged XAML bytes.</returns>
    private static byte[] Package(string nonce)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
        {
            Add(
                archive,
                "[Content_Types].xml",
                "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">"
                + "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>"
                + "<Default Extension=\"xaml\" ContentType=\"application/vnd.ms-wpf.xaml+xml\"/></Types>");
            Add(
                archive,
                "_rels/.rels",
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
                + "<Relationship Id=\"document\" Type=\"http://schemas.microsoft.com/wpf/2005/10/xaml/entry\" Target=\"/Xaml/Document.xaml\"/></Relationships>");
            Add(archive, "Xaml/Document.xaml", $"<Section xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"><Paragraph><Bold>{nonce}</Bold></Paragraph></Section>");
        }

        return stream.ToArray();
    }

    /// <summary>Adds one package part with a stable timestamp.</summary>
    /// <param name="archive">The package archive.</param>
    /// <param name="name">The package part name.</param>
    /// <param name="content">The XML content.</param>
    private static void Add(ZipArchive archive, string name, string content)
    {
        var entry = archive.CreateEntry(name, CompressionLevel.NoCompression);
        entry.LastWriteTime = new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Compression;
using System.Text;
using System.Windows.Media.Imaging;
using System.Xml;
using System.Xml.Linq;

namespace System.Windows.Documents;

/// <summary>Reads and writes the OPC layout emitted by WPF TextRange XamlPackage.</summary>
internal static class RichXamlPackageCodec
{
    /// <summary>The OPC relationship namespace.</summary>
    private const string RelationshipsNamespace = "http://schemas.openxmlformats.org/package/2006/relationships";

    /// <summary>The WPF document entry relationship.</summary>
    private const string EntryRelationship = "http://schemas.microsoft.com/wpf/2005/10/xaml/entry";

    /// <summary>The WPF embedded component relationship.</summary>
    private const string ComponentRelationship = "http://schemas.microsoft.com/wpf/2005/10/xaml/component";

    /// <summary>The content-types namespace.</summary>
    private const string ContentTypesNamespace = "http://schemas.openxmlformats.org/package/2006/content-types";

    /// <summary>The standard document part.</summary>
    private const string DocumentPart = "Xaml/Document.xaml";

    /// <summary>Reads bounded parts and resolves only declared package-local image relationships.</summary>
    /// <param name = "bytes">The package bytes.</param>
    /// <returns>The parsed fragment.</returns>
    internal static FlowDocument Read(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length > RichXamlCodec.MaximumBytes)
        {
            throw new FormatException("The package exceeds the document payload limit.");
        }

        using var input = new MemoryStream(bytes.ToArray(), false);
        using var archive = new ZipArchive(input, ZipArchiveMode.Read);
        ValidateArchive(archive);
        var entry = ReadDocumentRelationship(archive);
        var documentPart = ResolveTarget(string.Empty, entry);
        ValidateContentType(archive, documentPart, "application/vnd.ms-wpf.xaml+xml");
        var imageTargets = new HashSet<string>(StringComparer.Ordinal);
        var lastSlash = documentPart.LastIndexOf('/');
        var directory = lastSlash < 0 ? string.Empty : documentPart[..(lastSlash + 1)];
        var relsPart = $"{directory}_rels/{documentPart[(lastSlash + 1)..]}.rels";
        if (archive.GetEntry(relsPart)is not null)
        {
            foreach (var relationship in ReadRelationships(archive, relsPart, directory).Elements())
            {
                if (relationship.Attribute(nameof(Type))?.Value == ComponentRelationship)
                {
                    _ = imageTargets.Add(ResolveTarget(directory, relationship));
                }
            }
        }

        var xaml = Encoding.UTF8.GetString(ReadPart(archive, documentPart));
        return RichXamlCodec.Read(xaml, source =>
        {
            var target = NormalizePart(directory, source);
            if (!imageTargets.Contains(target))
            {
                throw new FormatException("The image source has no local component relationship.");
            }

            ValidateContentType(archive, target, "image/png");
            return RichImageCodec.ReadPng(ReadPart(archive, target));
        });
    }

    /// <summary>Creates a package with independently owned image parts.</summary>
    /// <param name = "document">The selected fragment.</param>
    /// <param name = "preserveTextElements">Whether custom element types keep their own name.</param>
    /// <returns>The OPC package bytes.</returns>
    internal static byte[] Write(FlowDocument document, bool preserveTextElements = false) => Create(document, preserveTextElements, false)!;

    /// <summary>Creates a package for a fragment that holds images, as WPF creates the package of a copy only when the content needs a container for its images.</summary>
    /// <param name = "document">The selected fragment.</param>
    /// <returns>The OPC package bytes, or null when the fragment holds no image.</returns>
    internal static byte[]? WriteIfImages(FlowDocument document) => Create(document, false, true);

    /// <summary>Creates a package with independently owned image parts.</summary>
    /// <param name = "document">The selected fragment.</param>
    /// <param name = "preserveTextElements">Whether custom element types keep their own name.</param>
    /// <param name = "requireImages">Whether a fragment without images has no package.</param>
    /// <returns>The OPC package bytes, or null when images are required and the fragment holds none.</returns>
    private static byte[]? Create(FlowDocument document, bool preserveTextElements, bool requireImages)
    {
        var bitmaps = new List<BitmapSource>();
        var xaml = RichXamlCodec.Write(
            document,
            bitmap =>
            {
                bitmaps.Add(bitmap);
                return $"./Image{bitmaps.Count}.png";
            },
            preserveTextElements);
        if (requireImages && bitmaps.Count == 0)
        {
            return null;
        }

        var images = new List<string>(bitmaps.Count);
        using var output = new MemoryStream();
        using (var archive = new ZipArchive(output, ZipArchiveMode.Create, true))
        {
            for (var index = 0; index < bitmaps.Count; index++)
            {
                var name = $"Image{index + 1}.png";
                WritePart(archive, $"Xaml/{name}", RichImageCodec.WritePng(bitmaps[index]));
                images.Add(name);
            }

            WritePart(archive, DocumentPart, Encoding.UTF8.GetBytes(xaml));
            var rootRelationships = CreateRelationships();
            rootRelationships.Add(Relationship("rDocument", EntryRelationship, $"/{DocumentPart}"));
            WriteXmlPart(archive, "_rels/.rels", rootRelationships);
            if (images.Count > 0)
            {
                var imageRelationships = CreateRelationships();
                foreach (var image in images)
                {
                    imageRelationships.Add(Relationship($"r{image}", ComponentRelationship, $"/Xaml/{image}"));
                }

                WriteXmlPart(archive, "Xaml/_rels/Document.xaml.rels", imageRelationships);
            }

            var contentTypes = new XElement(
                XName.Get("Types", ContentTypesNamespace),
                ContentType("xaml", "application/vnd.ms-wpf.xaml+xml"),
                ContentType("rels", "application/vnd.openxmlformats-package.relationships+xml"));
            if (images.Count > 0)
            {
                contentTypes.Add(ContentType("png", "image/png"));
            }

            WriteXmlPart(archive, "[Content_Types].xml", contentTypes);
        }

        return output.ToArray();
    }

    /// <summary>Creates an OPC default content-type declaration.</summary>
    /// <param name = "extension">The file extension.</param>
    /// <param name = "contentType">The MIME type.</param>
    /// <returns>The XML element.</returns>
    private static XElement ContentType(string extension, string contentType) => new(
        XName.Get("Default", ContentTypesNamespace),
        new XAttribute("Extension", extension),
        new XAttribute(nameof(ContentType), contentType));

    /// <summary>Requires a bare extension for a content-type default.</summary>
    /// <param name="declaration">The default declaration.</param>
    /// <returns>The validated extension.</returns>
    private static string ContentTypeExtension(XElement declaration)
    {
        var extension = declaration.Attribute("Extension")?.Value;
        if (string.IsNullOrWhiteSpace(extension) || extension.Contains('/') || extension.Contains('.'))
        {
            throw new FormatException("The package has an invalid content-type default.");
        }

        return extension;
    }

    /// <summary>Validates a default extension or absolute override name.</summary>
    /// <param name = "declaration">The content-type declaration.</param>
    /// <returns>The unambiguous lookup key.</returns>
    private static string ContentTypeKey(XElement declaration)
    {
        if (declaration.Name == XName.Get("Default", ContentTypesNamespace))
        {
            return ContentTypeExtension(declaration);
        }

        if (declaration.Name != XName.Get("Override", ContentTypesNamespace))
        {
            throw new FormatException("The package has an unsupported content-type declaration.");
        }

        var part = declaration.Attribute("PartName")?.Value;
        if (part?.StartsWith('/') != true)
        {
            throw new FormatException("The content-type override has no absolute part name.");
        }

        if (part != $"/{NormalizePart(string.Empty, part)}")
        {
            throw new FormatException("The package has an invalid content-type override.");
        }

        return part;
    }

    /// <summary>Creates the package relationships container.</summary>
    /// <returns>The XML root.</returns>
    private static XElement CreateRelationships() => new(XName.Get("Relationships", RelationshipsNamespace));

    /// <summary>Normalizes safe package-local relative URIs.</summary>
    /// <param name = "directory">The source directory.</param>
    /// <param name = "target">The relative or package-absolute target.</param>
    /// <returns>The normalized part name.</returns>
    private static string NormalizePart(string directory, string target)
    {
        var value = Uri.UnescapeDataString(target);
        ValidateLocalTarget(value);

        value = value.StartsWith('/') ? value[1..] : $"{directory}{value}";
        var parts = new List<string>();
        foreach (var part in value.Split('/'))
        {
            if (part == ".")
            {
                continue;
            }

            if (part == ".." || part.Length == 0)
            {
                throw new FormatException("The package target contains an invalid path segment.");
            }

            parts.Add(part);
        }

        return string.Join('/', parts);
    }

    /// <summary>Checks content-type roots and unambiguous part declarations.</summary>
    /// <param name = "archive">The package.</param>
    /// <returns>The default extensions and absolute part overrides.</returns>
    private static Dictionary<string, string> ReadContentTypes(ZipArchive archive)
    {
        var root = ReadXmlPart(archive, "[Content_Types].xml");
        if (root.Name != XName.Get("Types", ContentTypesNamespace))
        {
            throw new FormatException("The package content-types root is invalid.");
        }

        var types = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var declaration in root.Elements())
        {
            var contentType = declaration.Attribute(nameof(ContentType))?.Value;
            if (string.IsNullOrWhiteSpace(contentType))
            {
                throw new FormatException("A package content type is missing.");
            }

            var key = ContentTypeKey(declaration);
            if (!types.TryAdd(key, contentType))
            {
                throw new FormatException("The package has duplicate content-type declarations.");
            }
        }

        return types;
    }

    /// <summary>Requires exactly one WPF document entry relationship.</summary>
    /// <param name = "archive">The package.</param>
    /// <returns>The document entry relationship.</returns>
    private static XElement ReadDocumentRelationship(ZipArchive archive)
    {
        var relationships = ReadRelationships(archive, "_rels/.rels", string.Empty);
        XElement? entry = null;
        foreach (var relationship in relationships.Elements())
        {
            if (relationship.Attribute(nameof(Type))?.Value != EntryRelationship)
            {
                continue;
            }

            if (entry is not null)
            {
                throw new FormatException("The package has duplicate WPF document entry relationships.");
            }

            entry = relationship;
        }

        return entry ?? throw new FormatException("The package has no WPF document entry relationship.");
    }

    /// <summary>Reads one part under the expanded-size limit.</summary>
    /// <param name = "archive">The package.</param>
    /// <param name = "name">The part name.</param>
    /// <returns>The part bytes.</returns>
    private static byte[] ReadPart(ZipArchive archive, string name)
    {
        var part = archive.GetEntry(name) ?? throw new FormatException("A referenced package part is missing.");
        using var stream = part.Open();
        return RichDocumentFormats.ReadBounded(stream);
    }

    /// <summary>Validates relationship roots, identifiers, and local targets.</summary>
    /// <param name = "archive">The package.</param>
    /// <param name = "name">The relationships part name.</param>
    /// <param name = "directory">The source part directory.</param>
    /// <returns>The validated relationships root.</returns>
    private static XElement ReadRelationships(ZipArchive archive, string name, string directory)
    {
        var root = ReadXmlPart(archive, name);
        if (root.Name != XName.Get("Relationships", RelationshipsNamespace))
        {
            throw new FormatException("The package relationships root is invalid.");
        }

        var identifiers = new HashSet<string>(StringComparer.Ordinal);
        foreach (var relationship in root.Elements())
        {
            var id = relationship.Attribute("Id")?.Value;
            var type = relationship.Attribute(nameof(Type))?.Value;
            if (relationship.Name != XName.Get(nameof(Relationship), RelationshipsNamespace) || string.IsNullOrWhiteSpace(id) || !identifiers.Add(id) || string.IsNullOrWhiteSpace(type))
            {
                throw new FormatException("The package has invalid or duplicate relationship declarations.");
            }

            var target = ResolveTarget(directory, relationship);
            if (archive.GetEntry(target)is null)
            {
                throw new FormatException("A package relationship target is missing.");
            }
        }

        return root;
    }

    /// <summary>Parses package XML without external entity resolution.</summary>
    /// <param name = "archive">The package.</param>
    /// <param name = "name">The XML part name.</param>
    /// <returns>The XML root.</returns>
    private static XElement ReadXmlPart(ZipArchive archive, string name)
    {
        using var input = new MemoryStream(ReadPart(archive, name), false);
        using var reader = XmlReader.Create(input, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = RichXamlCodec.MaximumBytes,
            MaxCharactersFromEntities = 0,
        });
        return XElement.Load(reader);
    }

    /// <summary>Creates an internal WPF relationship.</summary>
    /// <param name = "id">The relationship identifier.</param>
    /// <param name = "type">The relationship type.</param>
    /// <param name = "target">The package-absolute target.</param>
    /// <returns>The XML element.</returns>
    private static XElement Relationship(string id, string type, string target) => new(
        XName.Get(nameof(Relationship), RelationshipsNamespace),
        new XAttribute("Id", id),
        new XAttribute(nameof(Type), type),
        new XAttribute("Target", target));

    /// <summary>Resolves a relationship while rejecting external targets.</summary>
    /// <param name = "directory">The source part directory.</param>
    /// <param name = "relationship">The relationship.</param>
    /// <returns>The normalized part name.</returns>
    private static string ResolveTarget(string directory, XElement relationship)
    {
        if (relationship.Attribute("TargetMode")is { } mode && mode.Value != "Internal")
        {
            throw new FormatException("External package relationships are not supported.");
        }

        return NormalizePart(directory, relationship.Attribute("Target")?.Value ?? throw new FormatException("The package relationship has no target."));
    }

    /// <summary>Checks expanded size, part names, and duplicate ZIP entries.</summary>
    /// <param name = "archive">The package.</param>
    private static void ValidateArchive(ZipArchive archive)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long totalLength = 0;
        if (archive.Entries.Count > 1024)
        {
            throw new FormatException("The package has too many parts.");
        }

        foreach (var entry in archive.Entries)
        {
            if (entry.Length > RichXamlCodec.MaximumBytes - totalLength || !names.Add(entry.FullName) || NormalizePart(string.Empty, entry.FullName) != entry.FullName)
            {
                throw new FormatException("The package part names or expanded size are invalid.");
            }

            totalLength += entry.Length;
        }
    }

    /// <summary>Validates an OPC content-type declaration.</summary>
    /// <param name = "archive">The package.</param>
    /// <param name = "part">The part name.</param>
    /// <param name = "expected">The required content type.</param>
    private static void ValidateContentType(ZipArchive archive, string part, string expected)
    {
        var types = ReadContentTypes(archive);
        var key = $"/{part}";
        if (!types.TryGetValue(key, out var declared))
        {
            _ = types.TryGetValue(Path.GetExtension(part).TrimStart('.'), out declared);
        }

        if (declared == expected)
        {
            return;
        }

        throw new FormatException("The package part content type is unsupported.");
    }

    /// <summary>Rejects external URI and fragment syntax in package targets.</summary>
    /// <param name="target">The decoded target.</param>
    private static void ValidateLocalTarget(string target)
    {
        if (!target.Contains('\\') && !target.Contains(':') && !target.Contains('?') && !target.Contains('#'))
        {
            return;
        }

        throw new FormatException("The package target is not a local part URI.");
    }

    /// <summary>Writes a compressed package part.</summary>
    /// <param name = "archive">The destination package.</param>
    /// <param name = "name">The part name.</param>
    /// <param name = "bytes">The part bytes.</param>
    private static void WritePart(ZipArchive archive, string name, byte[] bytes)
    {
        using var stream = archive.CreateEntry(name, CompressionLevel.Optimal).Open();
        stream.Write(bytes);
    }

    /// <summary>Writes an XML package part.</summary>
    /// <param name = "archive">The destination package.</param>
    /// <param name = "name">The part name.</param>
    /// <param name = "root">The XML root.</param>
    private static void WriteXmlPart(ZipArchive archive, string name, XElement root) => WritePart(archive, name, Encoding.UTF8.GetBytes(root.ToString(SaveOptions.DisableFormatting)));
}

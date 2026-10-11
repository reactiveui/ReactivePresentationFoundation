// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Xml;
using System.Xml.Linq;

namespace RPF.Platform.Linux;

/// <summary>Adds files to the recently used list of the desktop, <c>recently-used.xbel</c>, as the desktop bookmark specification describes it.</summary>
internal sealed class RecentlyUsedXbel
{
    /// <summary>The owner of the metadata, as the specification names it.</summary>
    private const string MetadataOwner = "http://freedesktop.org";

    /// <summary>The type that is recorded for a file whose type is not known.</summary>
    private const string UnknownType = "application/octet-stream";

    /// <summary>The format of the times of a bookmark.</summary>
    private const string TimeFormat = "yyyy-MM-dd'T'HH:mm:ss'Z'";

    /// <summary>The name of the element of a bookmark.</summary>
    private const string BookmarkElement = "bookmark";

    /// <summary>The name of the attribute with the URI of a bookmark.</summary>
    private const string HrefAttribute = "href";

    /// <summary>The name of the attribute with the time of the last change.</summary>
    private const string ModifiedAttribute = "modified";

    /// <summary>The name of the attribute with the number of uses.</summary>
    private const string CountAttribute = "count";

    /// <summary>The name of the attribute with the name of an application.</summary>
    private const string NameAttribute = "name";

    /// <summary>The XML reader's entity expansion limit for this desktop file.</summary>
    private const long MaximumEntityCharacters = 10_000_000;

    /// <summary>The namespace of the application list in a bookmark.</summary>
    private static readonly XNamespace Bookmark = "http://www.freedesktop.org/standards/desktop-bookmarks";

    /// <summary>The namespace of the type of the file.</summary>
    private static readonly XNamespace Mime = "http://www.freedesktop.org/standards/shared-mime-info";

    /// <summary>Synchronizes the writers of the file in this process.</summary>
    private static readonly Lock WriteLock = new();

    /// <summary>The path of the list.</summary>
    private readonly string _path;

    /// <summary>The name of the application that opened the files.</summary>
    private readonly string _applicationName;

    /// <summary>The command line that opens a file, with <c>%u</c> for its URI.</summary>
    private readonly string _exec;

    /// <summary>Tells the time.</summary>
    private readonly TimeProvider _time;

    /// <summary>Initializes a new instance of the <see cref="RecentlyUsedXbel"/> class.</summary>
    /// <param name="path">The path of the list.</param>
    /// <param name="applicationName">The name of the application.</param>
    /// <param name="exec">The command line that opens a file; <c>%u</c> stands for its URI.</param>
    /// <param name="time">Tells the time.</param>
    internal RecentlyUsedXbel(string path, string applicationName, string exec, TimeProvider time)
    {
        _path = path;
        _applicationName = applicationName;
        _exec = exec;
        _time = time;
    }

    /// <summary>Finds the list of the user: below <c>XDG_DATA_HOME</c>, or <c>~/.local/share</c> when it is not set.</summary>
    /// <param name="read">Reads a variable of the environment.</param>
    /// <param name="home">The home folder of the user.</param>
    /// <returns>The path of the list.</returns>
    internal static string DefaultPath(Func<string, string?> read, string home)
    {
        var data = read("XDG_DATA_HOME");
        return Path.Combine(string.IsNullOrEmpty(data) || !Path.IsPathRooted(data) ? Path.Combine(home, ".local", "share") : data, "recently-used.xbel");
    }

    /// <summary>Adds a file to the list, or records another use of it when it is listed.</summary>
    /// <param name="fullPath">The full path of the file.</param>
    internal void Add(string fullPath)
    {
        var href = new Uri(fullPath).AbsoluteUri;
        var stamp = _time.GetUtcNow().UtcDateTime.ToString(TimeFormat, CultureInfo.InvariantCulture);
        lock (WriteLock)
        {
            _ = Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var temporary = $"{_path}.{Environment.ProcessId}.tmp";
            try
            {
                if (!TryRewrite(temporary, href, stamp))
                {
                    using var writer = XmlWriter.Create(temporary);
                    writer.WriteStartElement("xbel");
                    writer.WriteAttributeString("version", "1.0");
                    writer.WriteAttributeString("xmlns", "bookmark", null, Bookmark.NamespaceName);
                    writer.WriteAttributeString("xmlns", "mime", null, Mime.NamespaceName);
                    WriteNewBookmark(writer, href, stamp);
                    writer.WriteEndElement();
                }

                File.Move(temporary, _path, true);
            }
            finally
            {
                File.Delete(temporary);
            }
        }
    }

    /// <summary>Copies optional document metadata and finds the root element.</summary>
    /// <param name="reader">The source list.</param>
    /// <param name="writer">The temporary list.</param>
    /// <returns>Whether this is a desktop bookmark list.</returns>
    private static bool ReadRoot(XmlReader reader, XmlWriter writer)
    {
        _ = reader.Read();
        while (!reader.EOF && reader.NodeType != XmlNodeType.Element)
        {
            if (reader.NodeType == XmlNodeType.XmlDeclaration)
            {
                _ = reader.Read();
            }
            else
            {
                writer.WriteNode(reader, true);
            }
        }

        return reader.NodeType == XmlNodeType.Element && reader.LocalName == "xbel";
    }

    /// <summary>Creates a bookmark with the standard desktop metadata.</summary>
    /// <param name="href">The URI of the file.</param>
    /// <param name="stamp">The time the file was added.</param>
    /// <returns>The bookmark.</returns>
    private static XElement NewBookmark(string href, string stamp) => new(
        BookmarkElement,
        new XAttribute(HrefAttribute, href),
        new XAttribute("added", stamp),
        new XAttribute(ModifiedAttribute, stamp),
        new XAttribute("visited", stamp),
        new XElement(
            "info",
            new XElement(
                "metadata",
                new XAttribute("owner", MetadataOwner),
                new XElement(Mime + "mime-type", new XAttribute("type", UnknownType)),
                new XElement(Bookmark + "applications"))));

    /// <summary>Rewrites a valid list, reading only the matching bookmark into memory.</summary>
    /// <param name="temporary">The temporary output path.</param>
    /// <param name="href">The URI of the file.</param>
    /// <param name="stamp">The time the bookmark was used.</param>
    /// <returns>Whether the input was a valid bookmark list.</returns>
    private bool TryRewrite(string temporary, string href, string stamp)
    {
        FileStream input;
        try
        {
            input = File.OpenRead(_path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }

        using (input)
        {
            using var reader = XmlReader.Create(input, new()
            {
                DtdProcessing = DtdProcessing.Parse,
                MaxCharactersFromEntities = MaximumEntityCharacters,
                XmlResolver = null,
            });
            using var writer = XmlWriter.Create(temporary);
            try
            {
                return Rewrite(reader, writer, href, stamp);
            }
            catch (XmlException)
            {
                return false;
            }
        }
    }

    /// <summary>Copies metadata and bookmarks, updating the first matching entry.</summary>
    /// <param name="reader">The source list.</param>
    /// <param name="writer">The temporary list.</param>
    /// <param name="href">The URI of the file.</param>
    /// <param name="stamp">The time the bookmark was used.</param>
    /// <returns>Whether the source had a valid root.</returns>
    private bool Rewrite(XmlReader reader, XmlWriter writer, string href, string stamp)
    {
        if (!ReadRoot(reader, writer))
        {
            return false;
        }

        writer.WriteStartElement(reader.Prefix, reader.LocalName, reader.NamespaceURI);
        writer.WriteAttributes(reader, true);
        var empty = reader.IsEmptyElement;
        _ = reader.Read();
        if (empty || !RewriteBookmarks(reader, writer, href, stamp))
        {
            WriteNewBookmark(writer, href, stamp);
        }

        writer.WriteEndElement();
        if (!empty)
        {
            _ = reader.Read();
        }

        while (!reader.EOF)
        {
            writer.WriteNode(reader, true);
        }

        return true;
    }

    /// <summary>Streams unmodified entries and updates only the first matching bookmark.</summary>
    /// <param name="reader">The source list.</param>
    /// <param name="writer">The temporary list.</param>
    /// <param name="href">The URI of the file.</param>
    /// <param name="stamp">The time the bookmark was used.</param>
    /// <returns>Whether the matching bookmark was found.</returns>
    private bool RewriteBookmarks(XmlReader reader, XmlWriter writer, string href, string stamp)
    {
        var updated = false;
        while (reader.NodeType != XmlNodeType.EndElement)
        {
            if (!updated && reader.NodeType == XmlNodeType.Element && reader.Name == BookmarkElement &&
                reader.NamespaceURI.Length == 0 && reader.GetAttribute(HrefAttribute) == href)
            {
                var bookmark = (XElement)XNode.ReadFrom(reader);
                Touch(bookmark, stamp);
                bookmark.WriteTo(writer);
                updated = true;
            }
            else
            {
                writer.WriteNode(reader, true);
            }
        }

        return updated;
    }

    /// <summary>Writes a single newly used bookmark.</summary>
    /// <param name="writer">The temporary list.</param>
    /// <param name="href">The URI of the file.</param>
    /// <param name="stamp">The time the bookmark was used.</param>
    private void WriteNewBookmark(XmlWriter writer, string href, string stamp)
    {
        var bookmark = NewBookmark(href, stamp);
        Touch(bookmark, stamp);
        bookmark.WriteTo(writer);
    }

    /// <summary>Records a use of the file by this application.</summary>
    /// <param name="bookmark">The bookmark of the file.</param>
    /// <param name="stamp">The time of the use.</param>
    private void Touch(XElement bookmark, string stamp)
    {
        bookmark.SetAttributeValue(ModifiedAttribute, stamp);
        bookmark.SetAttributeValue("visited", stamp);
        var applications = bookmark.Element("info")!.Element("metadata")!.Element(Bookmark + "applications")!;
        var application = FindApplication(applications);
        if (application is null)
        {
            applications.Add(NewApplication(stamp));
            return;
        }

        var count = int.TryParse((string?)application.Attribute(CountAttribute), NumberStyles.None, CultureInfo.InvariantCulture, out var used) ? used : 0;
        application.SetAttributeValue(CountAttribute, count + 1);
        application.SetAttributeValue(ModifiedAttribute, stamp);
    }

    /// <summary>Finds the entry of this application in the application list of a bookmark.</summary>
    /// <param name="applications">The application list.</param>
    /// <returns>The entry, or null when this application did not open the file yet.</returns>
    private XElement? FindApplication(XElement applications)
    {
        foreach (var candidate in applications.Elements(Bookmark + "application"))
        {
            if ((string?)candidate.Attribute(NameAttribute) == _applicationName)
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>Creates the entry of this application, which opened the file once.</summary>
    /// <param name="stamp">The time of the use.</param>
    /// <returns>The entry.</returns>
    private XElement NewApplication(string stamp) => new(
        Bookmark + "application",
        new XAttribute(NameAttribute, _applicationName),
        new XAttribute("exec", $"'{_exec}'"),
        new XAttribute(ModifiedAttribute, stamp),
        new XAttribute(CountAttribute, 1));
}

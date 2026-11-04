// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace System.Windows.Documents.Serialization;

/// <summary>Provides a persistent per-user catalog for systems without the Windows registry.</summary>
internal sealed class PortableSerializerCatalog : ISerializerCatalog
{
    /// <summary>The serializer element name.</summary>
    private const string SerializerElement = "serializer";

    /// <summary>The registration identity attribute name.</summary>
    private const string KeyAttribute = "key";

    /// <summary>The absolute catalog file path.</summary>
    private readonly string _path;

    /// <summary>The cross-process mutex derived from the catalog path.</summary>
    private readonly string _mutexName;

    /// <summary>Initializes a new instance of the <see cref="PortableSerializerCatalog"/> class.</summary>
    /// <param name="path">The catalog file path; plug-in metadata never contributes to this path.</param>
    internal PortableSerializerCatalog(string path)
    {
        _path = Path.GetFullPath(path);
        var identity = OperatingSystem.IsWindows() ? _path.ToUpperInvariant() : _path;
        _mutexName = $"RPF.SerializerCatalog.{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)))}";
    }

    /// <summary>Gets the additive portable catalog's per-user application-data location.</summary>
    internal static string DefaultPath
    {
        get
        {
            var userData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create);
            if (string.IsNullOrEmpty(userData))
            {
                throw new IOException("The current user's application-data directory is unavailable.");
            }

            return Path.Combine(userData, "RPF", "Serializers", "catalog.xml");
        }
    }

    /// <inheritdoc/>
    public IReadOnlyList<SerializerCatalogEntry> ReadEntries() => WithLock(() =>
    {
        List<SerializerCatalogEntry> entries = [];
        foreach (var element in ReadDocument().Root!.Elements(SerializerElement))
        {
            if (ReadEntry(element) is { } entry)
            {
                entries.Add(entry);
            }
        }

        return entries.AsReadOnly();
    });

    /// <inheritdoc/>
    public void Register(SerializerCatalogEntry entry, bool overwrite) => WithLock(() =>
    {
        var document = ReadDocument();
        var existing = FindEntry(document, entry.Key);
        if (existing is not null && !overwrite)
        {
            throw entry.AlreadyRegistered();
        }

        var element = new XElement(SerializerElement, new XAttribute(KeyAttribute, entry.Key));
        foreach (var name in SerializerCatalogEntry.ValueNames)
        {
            element.Add(new XElement(name, entry[name]));
        }

        if (existing is null)
        {
            document.Root!.Add(element);
        }
        else
        {
            existing.ReplaceWith(element);
        }

        WriteDocument(document);
        return true;
    });

    /// <inheritdoc/>
    public void Unregister(SerializerCatalogEntry entry) => WithLock(() =>
    {
        var document = ReadDocument();
        var existing = FindEntry(document, entry.Key) ?? throw entry.NotRegistered();
        existing.Remove();
        WriteDocument(document);
        return true;
    });

    /// <summary>Finds a registration using the registry's case-insensitive key comparison.</summary>
    /// <param name="document">The catalog snapshot.</param>
    /// <param name="registrationKey">The registration identity.</param>
    /// <returns>The matching element, or null.</returns>
    private static XElement? FindEntry(XDocument document, string registrationKey)
    {
        foreach (var element in document.Root!.Elements(SerializerElement))
        {
            if (string.Equals((string?)element.Attribute(KeyAttribute), registrationKey, StringComparison.OrdinalIgnoreCase))
            {
                return element;
            }
        }

        return null;
    }

    /// <summary>Reads complete metadata without interpreting URI, version or assembly strings.</summary>
    /// <param name="element">The persisted registration.</param>
    /// <returns>The snapshot, or null when a required value is absent.</returns>
    private static SerializerCatalogEntry? ReadEntry(XElement element)
    {
        var registrationKey = (string?)element.Attribute(KeyAttribute);
        if (registrationKey is null)
        {
            return null;
        }

        Dictionary<string, string> values = [with(comparer: StringComparer.Ordinal)];
        foreach (var name in SerializerCatalogEntry.ValueNames)
        {
            var value = element.Element(name);
            if (value is null)
            {
                return null;
            }

            values.Add(name, value.Value);
        }

        return new(values, registrationKey);
    }

    /// <summary>Reads the supported catalog format and rejects external entities.</summary>
    /// <returns>The persisted document or an empty initial document.</returns>
    private XDocument ReadDocument()
    {
        if (!File.Exists(_path))
        {
            return new(new XElement("serializers", new XAttribute("version", "1")));
        }

        using var stream = File.OpenRead(_path);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        var document = XDocument.Load(reader, LoadOptions.PreserveWhitespace);
        if (document.Root?.Name != "serializers" || (string?)document.Root.Attribute("version") != "1")
        {
            throw new InvalidDataException("The serializer catalog format is not supported.");
        }

        return document;
    }

    /// <summary>Replaces the catalog only after the complete temporary file is flushed.</summary>
    /// <param name="document">The complete next catalog snapshot.</param>
    private void WriteDocument(XDocument document)
    {
        var directory = Path.GetDirectoryName(_path)!;
        _ = Directory.CreateDirectory(directory);
        var temporaryPath = Path.Combine(directory, $".{Path.GetFileName(_path)}.{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                document.Save(stream, SaveOptions.DisableFormatting);
                stream.Flush(true);
            }

            File.Move(temporaryPath, _path, true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    /// <summary>Serializes a complete read or read-modify-write operation across catalog instances.</summary>
    /// <typeparam name="T">The operation result type.</typeparam>
    /// <param name="operation">The synchronous operation to execute while owning the mutex.</param>
    /// <returns>The operation result.</returns>
    private T WithLock<T>(Func<T> operation)
    {
        using var mutex = new Mutex(false, _mutexName);
        try
        {
            _ = mutex.WaitOne();
        }
        catch (AbandonedMutexException)
        {
            // The previous writer exited. Atomic replacement leaves a complete old or new file.
        }

        try
        {
            return operation();
        }
        finally
        {
            mutex.ReleaseMutex();
        }
    }
}

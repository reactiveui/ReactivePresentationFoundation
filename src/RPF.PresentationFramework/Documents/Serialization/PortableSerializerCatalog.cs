// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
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

    /// <summary>The document root element.</summary>
    private const string RootElement = "serializers";

    /// <summary>The document format version attribute.</summary>
    private const string VersionAttribute = "version";

    /// <summary>The original XML-text format version.</summary>
    private const string LegacyVersion = "1";

    /// <summary>The lossless UTF-16 format version.</summary>
    private const string CurrentVersion = "2";

    /// <summary>The document encoding attribute.</summary>
    private const string EncodingAttribute = "encoding";

    /// <summary>The explicit little-endian UTF-16 code-unit representation.</summary>
    private const string MetadataEncoding = "base64-utf16le";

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
    public void Register(SerializerCatalogEntry entry, bool overwrite)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Register(entry.Key, overwrite, setValue =>
        {
            foreach (var name in SerializerCatalogEntry.ValueNames)
            {
                setValue(name, entry[name]);
            }
        });
    }

    /// <inheritdoc/>
    public void Register(string registrationKey, bool overwrite, Action<SerializerMetadataSetter> writeMetadata)
    {
        ArgumentNullException.ThrowIfNull(registrationKey);
        ArgumentNullException.ThrowIfNull(writeMetadata);
        _ = WithLock(() =>
        {
            var document = ReadDocument();
            var existing = FindEntry(document, registrationKey);
            if (existing is not null && !overwrite)
            {
                throw SerializerCatalogEntry.AlreadyRegistered(registrationKey);
            }

            var element = existing is null
                ? new XElement(SerializerElement, new XAttribute(KeyAttribute, Encode(registrationKey)))
                : new XElement(existing);
            writeMetadata((name, value) =>
            {
                ArgumentNullException.ThrowIfNull(value);
                var encoded = Encode(value.ToString()!);
                if (element.Element(name) is { } field)
                {
                    SetEncodedValue(field, encoded);
                }
                else
                {
                    element.Add(new XElement(name, encoded));
                }
            });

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
    }

    /// <inheritdoc/>
    public void Unregister(string registrationKey) => WithLock(() =>
    {
        var document = ReadDocument();
        var existing = FindEntry(document, registrationKey) ?? throw SerializerCatalogEntry.NotRegistered(registrationKey);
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
            if (element.Attribute(KeyAttribute) is { } key && string.Equals(Decode(key.Value), registrationKey, StringComparison.OrdinalIgnoreCase))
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
        if (element.Attribute(KeyAttribute) is not { } key)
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

            values.Add(name, Decode(value.Value));
        }

        return new(values, Decode(key.Value));
    }

    /// <summary>Encodes raw UTF-16 code units without replacement of unpaired surrogates.</summary>
    /// <param name="value">The exact metadata or registration identity.</param>
    /// <returns>Base64 of little-endian UTF-16 code units.</returns>
    private static string Encode(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var bytes = new byte[checked(value.Length * sizeof(char))];
        for (var index = 0; index < value.Length; index++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(index * sizeof(char)), value[index]);
        }

        return Convert.ToBase64String(bytes);
    }

    /// <summary>Decodes exact UTF-16 code units and rejects malformed or truncated binary values.</summary>
    /// <param name="value">The encoded metadata or registration identity.</param>
    /// <returns>The exact original UTF-16 string.</returns>
    private static string Decode(string value)
    {
        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(value);
        }
        catch (FormatException exception)
        {
            throw new InvalidDataException("The serializer catalog contains invalid Base64 metadata.", exception);
        }

        if (bytes.Length % sizeof(char) != 0)
        {
            throw new InvalidDataException("The serializer catalog contains a truncated UTF-16 code unit.");
        }

        return string.Create(bytes.Length / sizeof(char), bytes, static (characters, data) =>
        {
            for (var index = 0; index < characters.Length; index++)
            {
                characters[index] = (char)BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(index * sizeof(char)));
            }
        });
    }

    /// <summary>Replaces field text while retaining comments and processing instructions.</summary>
    /// <param name="field">The metadata element.</param>
    /// <param name="encoded">The encoded replacement text.</param>
    private static void SetEncodedValue(XElement field, string encoded)
    {
        var node = field.FirstNode;
        while (node is not null)
        {
            var next = node.NextNode;
            if (node is XText)
            {
                node.Remove();
            }

            node = next;
        }

        field.AddFirst(new XText(encoded));
    }

    /// <summary>Upgrades legacy text in memory without discarding incomplete or unknown records.</summary>
    /// <param name="root">The legacy document root.</param>
    private static void UpgradeLegacy(XElement root)
    {
        if (root.Attribute(EncodingAttribute) is not null)
        {
            throw new InvalidDataException("The legacy serializer catalog already uses the reserved encoding attribute.");
        }

        foreach (var element in root.Elements(SerializerElement))
        {
            if (element.Attribute(KeyAttribute) is { } key)
            {
                key.Value = Encode(key.Value);
            }

            foreach (var name in SerializerCatalogEntry.ValueNames)
            {
                foreach (var field in element.Elements(name))
                {
                    if (field.HasElements)
                    {
                        throw new InvalidDataException("The legacy serializer catalog contains nested metadata.");
                    }

                    SetEncodedValue(field, Encode(field.Value));
                }
            }
        }

        root.SetAttributeValue(VersionAttribute, CurrentVersion);
        root.SetAttributeValue(EncodingAttribute, MetadataEncoding);
    }

    /// <summary>Validates encoded fields even in incomplete records before any mutation can proceed.</summary>
    /// <param name="root">The current-format document root.</param>
    private static void ValidateEncoding(XElement root)
    {
        HashSet<string> keys = [with(comparer: StringComparer.OrdinalIgnoreCase)];
        foreach (var element in root.Elements(SerializerElement))
        {
            if (element.Attribute(KeyAttribute) is { } key && !keys.Add(Decode(key.Value)))
            {
                throw new InvalidDataException("The serializer catalog contains duplicate registration identities.");
            }

            ValidateFields(element);
        }
    }

    /// <summary>Validates all occurrences of known values, including incomplete registrations.</summary>
    /// <param name="element">The serializer registration element.</param>
    private static void ValidateFields(XElement element)
    {
        foreach (var name in SerializerCatalogEntry.ValueNames)
        {
            var count = 0;
            foreach (var field in element.Elements(name))
            {
                count++;
                if (field.HasElements || count > 1)
                {
                    throw new InvalidDataException("The serializer catalog contains nested or duplicate metadata.");
                }

                _ = Decode(field.Value);
            }
        }
    }

    /// <summary>Reads the supported catalog format and rejects external entities.</summary>
    /// <returns>The persisted document or an empty initial document.</returns>
    private XDocument ReadDocument()
    {
        if (!File.Exists(_path))
        {
            return new(new XElement(RootElement, new XAttribute(VersionAttribute, CurrentVersion), new XAttribute(EncodingAttribute, MetadataEncoding)));
        }

        using var stream = File.OpenRead(_path);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        var document = XDocument.Load(reader, LoadOptions.PreserveWhitespace);
        var root = document.Root;
        if (root?.Name != RootElement)
        {
            throw new InvalidDataException("The serializer catalog format is not supported.");
        }

        var version = (string?)root.Attribute(VersionAttribute);
        if (version == LegacyVersion)
        {
            UpgradeLegacy(root);
        }
        else if (version != CurrentVersion || (string?)root.Attribute(EncodingAttribute) != MetadataEncoding)
        {
            throw new InvalidDataException("The serializer catalog format is not supported.");
        }

        ValidateEncoding(root);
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

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Packaging;
using System.Text;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks complete data-space mappings and compound-reference path validation.</summary>
public sealed class EncryptedPackageDataSpaceMapTests
{
    /// <summary>The map's two-integer header.</summary>
    private const int HeaderSize = 2 * sizeof(int);

    /// <summary>A deliberately unsupported reference component kind.</summary>
    private const int UnsupportedKind = 2;

    /// <summary>The entry-length, reference-count and component-kind prefix.</summary>
    private const int ReferencePrefixSize = 3 * sizeof(int);

    /// <summary>A representative storage name.</summary>
    private const string DocumentsName = "Documents";

    /// <summary>A representative nested storage name.</summary>
    private const string PagesName = "Pages";

    /// <summary>A representative stream name.</summary>
    private const string ContentName = "Content";

    /// <summary>Dangling references are structurally valid and require no target resolution.</summary>
    /// <param name="scenario">The reference shape.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("root")]
    [Arguments("storage")]
    [Arguments("nested-storage")]
    [Arguments("stream")]
    [Arguments("nested-stream")]
    [Arguments("storage-path")]
    public async Task ValidReferencesNeedNoExistingTarget(string scenario)
    {
        var storage = new MapStorage(CreateMap(Components(scenario)));
        EncryptedPackageDataSpaceReader.Validate(storage);
        await Assert.That(storage.OpenCount).IsEqualTo(1);
    }

    /// <summary>Reference component kinds and ordering have distinct corruption checks.</summary>
    /// <param name="scenario">The invalid reference shape.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("unknown-kind")]
    [Arguments("storage-after-stream")]
    [Arguments("multiple-streams")]
    public async Task InvalidReferenceComponentsThrowFileFormat(string scenario)
    {
        var storage = new MapStorage(CreateMap(Components(scenario)));
        await Assert.That(() => EncryptedPackageDataSpaceReader.Validate(storage)).ThrowsExactly<FileFormatException>();
    }

    /// <summary>Reference path errors preserve the constructor's argument names.</summary>
    /// <param name="scenario">The malformed path.</param>
    /// <param name="parameter">The expected argument name.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("empty-stream", "fullName")]
    [Arguments("leading-delimiter", "fullName")]
    [Arguments("empty-path-element", "backSlashPath")]
    [Arguments("leading-space", null)]
    [Arguments("trailing-space", null)]
    [Arguments("empty-storage-component", "Path array element")]
    [Arguments("storage-component-delimiter", "testString")]
    public async Task InvalidPathsPreserveArgumentName(string scenario, string? parameter)
    {
        var storage = new MapStorage(CreateMap(Components(scenario)));
        var error = await Assert.That(() => EncryptedPackageDataSpaceReader.Validate(storage)).ThrowsExactly<ArgumentException>();
        await Assert.That(error!.ParamName).IsEqualTo(parameter);
    }

    /// <summary>The entry's declared byte count must include reference and label bytes exactly.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MismatchedEntryLengthThrowsIOException()
    {
        var storage = new MapStorage(CreateMap(Components("nested-stream"), extraDeclaredBytes: sizeof(int)));
        await Assert.That(() => EncryptedPackageDataSpaceReader.Validate(storage)).ThrowsExactly<IOException>();
    }

    /// <summary>Negative reference counts are rejected before reading components.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NegativeReferenceCountThrowsFileFormat()
    {
        var storage = new MapStorage(CreateMap([], referenceCount: -1));
        await Assert.That(() => EncryptedPackageDataSpaceReader.Validate(storage)).ThrowsExactly<FileFormatException>();
    }

    /// <summary>Every advertised component is consumed even when the entry has a valid prefix.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TruncatedComponentThrowsEndOfStream()
    {
        var bytes = CreateMap(Components("stream"));
        var storage = new MapStorage(bytes[..(HeaderSize + ReferencePrefixSize)]);
        await Assert.That(() => EncryptedPackageDataSpaceReader.Validate(storage)).ThrowsExactly<EndOfStreamException>();
    }

    /// <summary>Returns representative ordered reference components.</summary>
    /// <param name="scenario">The reference shape.</param>
    /// <returns>The serialized component kinds and names.</returns>
    private static (int Kind, string Name)[] Components(string scenario) => scenario switch
    {
        "root" => [],
        "storage" => [(1, DocumentsName)],
        "nested-storage" => [(1, DocumentsName), (1, PagesName)],
        "stream" => [(0, "EncryptedPackage")],
        "nested-stream" => [(1, DocumentsName), (1, PagesName), (0, ContentName)],
        "storage-path" => [(1, "Documents\\Pages")],
        "unknown-kind" => [(UnsupportedKind, ContentName)],
        "storage-after-stream" => [(0, ContentName), (1, DocumentsName)],
        "multiple-streams" => [(0, "First"), (0, "Second")],
        "empty-stream" => [(0, string.Empty)],
        "leading-delimiter" => [(0, "\\Content")],
        "empty-path-element" => [(0, "Documents\\\\Content")],
        "leading-space" => [(0, " Content")],
        "trailing-space" => [(0, "Content ")],
        "empty-storage-component" => [(1, string.Empty), (1, PagesName)],
        "storage-component-delimiter" => [(1, "Documents\\Pages"), (1, "More")],
        _ => throw new ArgumentOutOfRangeException(nameof(scenario)),
    };

    /// <summary>Writes one complete map entry with a dangling data-space label.</summary>
    /// <param name="components">The ordered reference components.</param>
    /// <param name="extraDeclaredBytes">An intentional entry-length mismatch.</param>
    /// <param name="referenceCount">An optional malformed component count.</param>
    /// <returns>The independent serialized map.</returns>
    private static byte[] CreateMap((int Kind, string Name)[] components, int extraDeclaredBytes = 0, int? referenceCount = null)
    {
        using var entry = new MemoryStream();
        using (var writer = new BinaryWriter(entry, Encoding.Unicode, leaveOpen: true))
        {
            writer.Write(referenceCount ?? components.Length);
            foreach (var component in components)
            {
                writer.Write(component.Kind);
                WriteString(writer, component.Name);
            }

            WriteString(writer, "MissingDataSpace");
        }

        using var map = new MemoryStream();
        using (var writer = new BinaryWriter(map, Encoding.Unicode, leaveOpen: true))
        {
            writer.Write(HeaderSize);
            writer.Write(1);
            writer.Write(checked((int)entry.Length + sizeof(int) + extraDeclaredBytes));
            writer.Write(entry.ToArray());
        }

        return map.ToArray();
    }

    /// <summary>Writes a byte-length-prefixed UTF-16 string padded to four bytes.</summary>
    /// <param name="writer">The metadata writer.</param>
    /// <param name="value">The string.</param>
    private static void WriteString(BinaryWriter writer, string value)
    {
        var bytes = Encoding.Unicode.GetBytes(value);
        writer.Write(bytes.Length);
        writer.Write(bytes);
        var padding = (sizeof(int) - (bytes.Length % sizeof(int))) % sizeof(int);
        writer.Write(new byte[padding]);
    }

    /// <summary>Supplies a mapping with no target or definition storages.</summary>
    /// <param name="map">The independent serialized map.</param>
    private sealed class MapStorage(byte[] map) : EncryptedPackageDataSpaceReader.IDataSpaceStorage
    {
        /// <summary>Gets the number of successful map opens.</summary>
        internal int OpenCount { get; private set; }

        /// <inheritdoc/>
        public Stream? OpenStream(string name)
        {
            if (name != "DataSpaceMap")
            {
                return null;
            }

            OpenCount++;
            return new MemoryStream(map, writable: false);
        }

        /// <inheritdoc/>
        public EncryptedPackageDataSpaceReader.IDataSpaceStorage? OpenStorage(string name) => null;

        /// <inheritdoc/>
        public IEnumerable<string> GetStreamNames() => [];

        /// <inheritdoc/>
        public IEnumerable<string> GetStorageNames() => GetStreamNames();
    }
}

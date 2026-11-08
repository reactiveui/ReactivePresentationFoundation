// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Globalization;
using System.IO;
using System.IO.Packaging;
using System.Reflection;
using System.Text;

namespace EncryptedPackageEnvelopeOracle;

/// <summary>Observes native compound storage detection.</summary>
public sealed partial class EnvelopeOracleTests
{
    /// <summary>Empty native DataSpaces storage shape.</summary>
    private const string EmptyDataSpaces = "empty-storage";

    /// <summary>Native malformed DataSpaceMap payload shape.</summary>
    private const string GarbageMap = "map-garbage";

    /// <summary>Normal native stream callback behavior.</summary>
    private const string NormalStream = "normal";

    /// <summary>Native nested transform definition shape.</summary>
    private const string NestedTransform = "nested-transform";

    /// <summary>Native nested data-space definition shape.</summary>
    private const string NestedInfo = "nested-info";

    /// <summary>Marker native directory name.</summary>
    private const string MarkerDirectoryName = "EncryptedPackage\0";

    /// <summary>Unrelated native directory name.</summary>
    private const string UnrelatedName = "Unrelated\0";

    /// <summary>Native fixture probe constant.</summary>
    private const int SectorSize = 512;

    /// <summary>Native fixture probe constant.</summary>
    private const int InitialPosition = 17;

    /// <summary>Native fixture probe constant.</summary>
    private const int SignatureSize = 8;

    /// <summary>Native fixture probe constant.</summary>
    private const int TwoSectors = 1024;

    /// <summary>Native fixture probe constant.</summary>
    private const string RootStream = "root-stream";

    /// <summary>Native fixture probe constant.</summary>
    private const string NeutralName = "EncryptedPackagx";

    /// <summary>Generated fixture directory.</summary>
    private const string FixturesFolder = "fixtures";

    /// <summary>Lowercase native fixture shape.</summary>
    private const string LowerStream = "lower-stream";

    /// <summary>Root fixture filename.</summary>
    private const string RootFixture = "root-stream.ole";

    /// <summary>UTF16 directory name byte count.</summary>
    private const int NameBytes = 32;

    /// <summary>Last name code unit byte offset.</summary>
    private const int LastNameOffset = 30;

    /// <summary>Generates independent native OLE fixtures and records probe outcomes.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task Inspect()
    {
        var output = new StringBuilder();
        var rootType = typeof(EncryptedPackageEnvelope).Assembly.GetType("System.IO.Packaging.StorageRoot")!;
        var factory = rootType.GetMethod("CreateOnStream", BindingFlags.Static | BindingFlags.NonPublic, [typeof(Stream), typeof(FileMode)])!;
        var folder = Path.Combine(AppContext.BaseDirectory, FixturesFolder);
        _ = Directory.CreateDirectory(folder);
        foreach (var shape in new[] { "empty", RootStream, LowerStream, "root-storage", "nested-stream" })
        {
            await using var buffer = new MemoryStream();
            var root = (StorageInfo)factory.Invoke(null, [buffer, FileMode.Create])!;
            if (shape == RootStream || shape == LowerStream)
            {
                _ = root.CreateStream(shape == RootStream ? NeutralName : "encryptedpackagx");
            }
            else if (shape == "root-storage")
            {
                _ = root.CreateSubStorage(NeutralName);
            }
            else if (shape == "nested-stream")
            {
                _ = root.CreateSubStorage("Nested").CreateStream(NeutralName);
            }

            AddUnrelated(shape, root);

            _ = rootType.GetMethod("Close", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.Invoke(root, null);
            var bytes = buffer.ToArray();
            Rename(bytes);
            var path = Path.Combine(folder, $"{shape}.ole");
            await File.WriteAllBytesAsync(path, bytes);
            Record(output, $"{shape} path", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(path));
            await using var stream = new MemoryStream(bytes, writable: false);
            stream.Position = InitialPosition;
            Record(output, $"{shape} stream", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
            await Assert.That(EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).IsEqualTo(shape is RootStream or LowerStream);
            await Assert.That(stream.CanRead).IsTrue();
            _ = output.AppendLine(CultureInfo.InvariantCulture, $"{shape} position={stream.Position} readable={stream.CanRead}");
        }

        Record(output, "null-stream", static () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope((Stream)null!));
        Record(output, "null-path", static () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope((string)null!));
        Record(output, "missing-path", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(Path.Combine(folder, "absent")));
        Record(output, "empty-path", static () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(string.Empty));
        foreach (var length in new[] { 0, 1, SignatureSize - 1, SignatureSize, SectorSize - 1, SectorSize, TwoSectors })
        {
            await using var stream = new MemoryStream(new byte[length]);
            Record(output, $"zero-{length}", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
            _ = output.AppendLine(CultureInfo.InvariantCulture, $"zero-{length} position={stream.Position} readable={stream.CanRead}");
        }

        var valid = await File.ReadAllBytesAsync(Path.Combine(folder, RootFixture));
        foreach (var length in new[] { SignatureSize, SectorSize - 1, SectorSize, TwoSectors, valid.Length - 1 })
        {
            await using var stream = new MemoryStream(valid[..length]);
            Record(output, $"truncated-{length}", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
            _ = output.AppendLine(CultureInfo.InvariantCulture, $"truncated-{length} position={stream.Position} readable={stream.CanRead}");
        }

        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "oracle-observations.txt"), output.ToString());
        await Assert.That(valid.Length).IsGreaterThan(SectorSize);
    }

    /// <summary>Records stream capabilities and callback exception behavior.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [DependsOn(nameof(Inspect))]
    public async Task StreamCapabilities()
    {
        var report = new StringBuilder();
        var fixture = Path.Combine(AppContext.BaseDirectory, FixturesFolder, RootFixture);
        var bytes = await File.ReadAllBytesAsync(fixture);
        foreach (var behavior in new[]
        {
            "late-read", "late-seek", "unreadable", "nonseekable", "throw-read", "throw-seek", "throw-read-io",
            "throw-seek-io", "throw-read-unsupported", "throw-seek-unsupported", NormalStream,
        })
        {
            await using var stream = new ProbeStream(bytes, behavior);
            Record(report, behavior, () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
            _ = report.AppendLine(CultureInfo.InvariantCulture, $"{behavior} readable={stream.CanRead} position={stream.Position}");
        }

        await using var disposed = new MemoryStream(bytes);
        disposed.Close();
        Record(report, "disposed", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(disposed));
        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "stream-observations.txt"), report.ToString());
        await Assert.That(bytes.Length).IsGreaterThan(SectorSize);
    }

    /// <summary>Records malformed full-sized compound header behavior.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [DependsOn(nameof(Inspect))]
    public async Task CorruptHeaders()
    {
        const int majorVersion = 26;
        const int byteOrder = 28;
        const int sectorShift = 30;
        var report = new StringBuilder();
        var fixture = Path.Combine(AppContext.BaseDirectory, FixturesFolder, RootFixture);
        var valid = await File.ReadAllBytesAsync(fixture);
        foreach (var offset in new[] { majorVersion, byteOrder, sectorShift })
        {
            var bytes = (byte[])valid.Clone();
            bytes[offset] = 0;
            await using var stream = new MemoryStream(bytes, writable: false);
            Record(report, $"corrupt-offset-{offset}", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
        }

        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "corrupt-observations.txt"), report.ToString());
        await Assert.That(valid.Length).IsGreaterThan(SectorSize);
    }

    /// <summary>Records string overload rejection of malformed native files.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [DependsOn(nameof(Inspect))]
    public async Task FileFailures()
    {
        const int sectorShift = 30;
        var report = new StringBuilder();
        var folder = Path.Combine(AppContext.BaseDirectory, FixturesFolder);
        var valid = await File.ReadAllBytesAsync(Path.Combine(folder, RootFixture));
        foreach (var length in new[] { SignatureSize, SectorSize - 1, SectorSize, TwoSectors, valid.Length - 1 })
        {
            var path = Path.Combine(folder, $"truncated-{length}.ole");
            await File.WriteAllBytesAsync(path, valid[..length]);
            Record(report, $"file-truncated-{length}", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(path));
        }

        valid[sectorShift] = 0;
        var corruptPath = Path.Combine(folder, "corrupt.ole");
        await File.WriteAllBytesAsync(corruptPath, valid);
        Record(report, "file-corrupt-sector", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(corruptPath));
        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "file-observations.txt"), report.ToString());
        await Assert.That(valid.Length).IsGreaterThan(SectorSize);
    }

    /// <summary>Records whether marker detection reads unrelated content chains.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [DependsOn(nameof(Inspect))]
    public async Task DeferredContentValidation()
    {
        const int startOffset = 116;
        const int sizeOffset = 120;
        const int childOffset = 76;
        const int miniFatStart = 60;
        const int miniFatCount = 64;
        var report = new StringBuilder();
        var folder = Path.Combine(AppContext.BaseDirectory, FixturesFolder);
        var rootBytes = await File.ReadAllBytesAsync(Path.Combine(folder, RootFixture));
        var markerOffset = rootBytes.AsSpan().IndexOf(Encoding.Unicode.GetBytes(MarkerDirectoryName));
        foreach (var mutation in new[] { "marker-size1", "marker-start-invalid", "minifat-start", "minifat-count", "minifat-both" })
        {
            var bytes = (byte[])rootBytes.Clone();
            var offset = mutation switch
            {
                "marker-size1" => markerOffset + sizeOffset,
                "marker-start-invalid" => markerOffset + startOffset,
                "minifat-start" => miniFatStart,
                _ => miniFatCount,
            };
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset), mutation == "marker-start-invalid" ? int.MaxValue : 1);
            if (mutation == "minifat-both")
            {
                BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(miniFatStart), int.MaxValue);
            }

            await using var stream = new MemoryStream(bytes, writable: false);
            Record(report, mutation, () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
        }

        var unrelatedOffset = rootBytes.AsSpan().IndexOf(Encoding.Unicode.GetBytes(UnrelatedName));
        BinaryPrimitives.WriteInt32LittleEndian(rootBytes.AsSpan(unrelatedOffset + childOffset), int.MaxValue);
        await using var withMarker = new MemoryStream(rootBytes, writable: false);
        Record(report, "marker-and-unrelated-invalid-child", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(withMarker));

        var nestedBytes = await File.ReadAllBytesAsync(Path.Combine(folder, "nested-stream.ole"));
        var nestedOffset = nestedBytes.AsSpan().IndexOf(Encoding.Unicode.GetBytes("Nested\0"));
        BinaryPrimitives.WriteInt32LittleEndian(nestedBytes.AsSpan(nestedOffset + childOffset), int.MaxValue);
        await using var nested = new MemoryStream(nestedBytes, writable: false);
        Record(report, "unrelated-storage-invalid-child", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(nested));
        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "deferred-observations.txt"), report.ToString());
        await Assert.That(markerOffset).IsGreaterThan(SectorSize);
    }

    /// <summary>Distinguishes trailing partial sectors from referenced sector truncation.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [DependsOn(nameof(Inspect))]
    public async Task TrailingBytes()
    {
        const int firstTrailing = 1537;
        const int secondTrailing = 1538;
        const int almostFourthSector = 2047;
        const int truncated = 1535;
        var valid = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, FixturesFolder, RootFixture));
        var report = new StringBuilder();
        foreach (var length in new[] { truncated, firstTrailing, secondTrailing, almostFourthSector })
        {
            var bytes = new byte[length];
            valid.AsSpan(0, Math.Min(valid.Length, length)).CopyTo(bytes);
            await using var stream = new MemoryStream(bytes, writable: false);
            Record(report, $"length-{length}", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
            _ = report.AppendLine(CultureInfo.InvariantCulture, $"position={stream.Position}");
        }

        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "trailing-observations.txt"), report.ToString());
        await Assert.That(valid.Length).IsLessThan(firstTrailing);
    }

    /// <summary>Records absent and mismatched miniFAT chain declarations.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [DependsOn(nameof(Inspect))]
    public async Task MiniFatDeclarations()
    {
        const int miniFatStart = 60;
        const int miniFatCount = 64;
        const int headerFat = 76;
        const int end = -2;
        const int first = -1;
        const int fat = -3;
        const int difat = -4;
        const int appendedSector = 2;
        var valid = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, FixturesFolder, RootFixture));
        var report = new StringBuilder();
        foreach (var start in new[] { first, end, fat, difat, 0 })
        {
            var bytes = (byte[])valid.Clone();
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(miniFatStart), start);
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(miniFatCount), 0);
            await using var stream = new MemoryStream(bytes, writable: false);
            Record(report, $"absent-start-{start}", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
        }

        foreach (var count in new[] { 0, 1, appendedSector })
        {
            var bytes = new byte[valid.Length + SectorSize];
            valid.CopyTo(bytes, 0);
            bytes.AsSpan(valid.Length).Fill(byte.MaxValue);
            var fatOffset = (BinaryPrimitives.ReadInt32LittleEndian(valid.AsSpan(headerFat)) + 1) * SectorSize;
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(fatOffset + (appendedSector * sizeof(int))), end);
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(miniFatStart), appendedSector);
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(miniFatCount), count);
            await using var stream = new MemoryStream(bytes, writable: false);
            Record(report, $"real-chain1-declared-{count}", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
        }

        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "minifat-observations.txt"), report.ToString());
        await Assert.That(valid.Length).IsGreaterThan(SectorSize);
    }

    /// <summary>Records native handling of short successful stream reads.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [DependsOn(nameof(Inspect))]
    public async Task ShortReads()
    {
        const int middleChunk = 16;
        const int halfSector = 256;
        var valid = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, FixturesFolder, RootFixture));
        var report = new StringBuilder();
        foreach (var chunk in new[] { 1, middleChunk, halfSector, SectorSize - 1, SectorSize })
        {
            await using var stream = new ProbeStream(valid, $"chunk-{chunk}");
            Record(report, $"chunk-{chunk}", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
            _ = report.AppendLine(CultureInfo.InvariantCulture, $"position={stream.Position} readable={stream.CanRead}");
            await using var later = new ProbeStream(valid, $"later-{chunk}");
            Record(report, $"later-{chunk}", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(later));
            _ = report.AppendLine(CultureInfo.InvariantCulture, $"position={later.Position} readable={later.CanRead}");
        }

        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "short-read-observations.txt"), report.ToString());
        await Assert.That(valid.Length).IsGreaterThan(SectorSize);
    }

    /// <summary>Records unrelated directory metadata corruption tolerance.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [DependsOn(nameof(Inspect))]
    public async Task UnrelatedDirectoryMetadata()
    {
        const int nameLengthOffset = 64;
        const int typeOffset = 66;
        const int leftOffset = 68;
        const int rightOffset = 72;
        const int entrySize = 128;
        const int directorySector = 48;
        const ushort excessiveNameLength = 66;
        const ushort oddNameLength = 3;
        const string oddName = "odd-name";
        var valid = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, FixturesFolder, RootFixture));
        var unrelatedOffset = valid.AsSpan().IndexOf(Encoding.Unicode.GetBytes(UnrelatedName));
        var directoryOffset = (BinaryPrimitives.ReadInt32LittleEndian(valid.AsSpan(directorySector)) + 1) * SectorSize;
        var entryIndex = (unrelatedOffset - directoryOffset) / entrySize;
        var report = new StringBuilder();
        foreach (var mutation in new[] { oddName, "long-name", "unterminated", "invalid-type", "left-cycle", "right-cycle" })
        {
            var bytes = (byte[])valid.Clone();
            if (mutation == oddName || mutation == "long-name")
            {
                var length = mutation == oddName ? oddNameLength : excessiveNameLength;
                BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(unrelatedOffset + nameLengthOffset), length);
            }
            else if (mutation == "unterminated")
            {
                bytes[unrelatedOffset + Encoding.Unicode.GetByteCount("Unrelated")] = (byte)'X';
            }
            else if (mutation == "invalid-type")
            {
                bytes[unrelatedOffset + typeOffset] = byte.MaxValue;
            }
            else
            {
                var offset = mutation == "left-cycle" ? leftOffset : rightOffset;
                BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(unrelatedOffset + offset), entryIndex);
            }

            await using var stream = new MemoryStream(bytes, writable: false);
            Record(report, mutation, () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
        }

        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "unrelated-observations.txt"), report.ToString());
        await Assert.That(unrelatedOffset).IsGreaterThan(SectorSize);
    }

    /// <summary>Records exact native read and seek callback ordering.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [DependsOn(nameof(Inspect))]
    public async Task CallbackTrace()
    {
        var valid = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, FixturesFolder, RootFixture));
        var report = new StringBuilder();
        foreach (var behavior in new[] { NormalStream, "first-16", "later-16", "zero" })
        {
            await using var stream = new ProbeStream(behavior == "zero" ? new byte[SectorSize] : valid, behavior);
            Record(report, behavior, () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
            _ = report.AppendLine(stream.OperationTrace);
        }

        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "callback-trace.txt"), report.ToString());
        await Assert.That(valid.Length).IsGreaterThan(SectorSize);
    }

    /// <summary>Records root marker and unrelated tree pointer variants.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [DependsOn(nameof(Inspect))]
    public async Task RootPointerMatrix()
    {
        var valid = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, FixturesFolder, RootFixture));
        var report = new StringBuilder();
        var reportPath = Path.Combine(AppContext.BaseDirectory, "pointer-observations.txt");
        foreach (var mutation in new[]
        {
            "marker-left-self", "marker-right-self", "marker-left-max", "marker-right-max", "unrelated-left-max", "unrelated-right-max",
            "marker-name-odd", "marker-name-long", "marker-type-invalid",
        })
        {
            var bytes = (byte[])valid.Clone();
            MutateDirectory(bytes, mutation);

            await using var stream = new MemoryStream(bytes, writable: false);
            Record(report, mutation, () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
            await File.WriteAllTextAsync(reportPath, report.ToString());
        }

        await Assert.That(valid.Length).IsGreaterThan(SectorSize);
    }

    /// <summary>Tests whether the initial tree lookup targets the DataSpaces storage.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [DependsOn(nameof(Inspect))]
    public async Task DataSpacesLookupPath()
    {
        const int nameLength = 64;
        const int leftPointer = 68;
        const int rightPointer = 72;
        var valid = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, FixturesFolder, RootFixture));
        var report = new StringBuilder();
        foreach (var name in new[] { "UnrelatedLong", "\u0006DataSpaces" })
        {
            foreach (var pointer in new[] { leftPointer, rightPointer })
            {
                var bytes = (byte[])valid.Clone();
                var offset = bytes.AsSpan().IndexOf(Encoding.Unicode.GetBytes(UnrelatedName));
                bytes.AsSpan(offset, nameLength).Clear();
                var written = Encoding.Unicode.GetBytes(name + '\0', bytes.AsSpan(offset, nameLength));
                BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset + nameLength), checked((ushort)written));
                BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset + pointer), int.MaxValue);
                await using var stream = new MemoryStream(bytes, writable: false);
                Record(report, $"name={name} pointer={pointer}", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
            }
        }

        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "dataspaces-observations.txt"), report.ToString());
        await Assert.That(valid.Length).IsGreaterThan(SectorSize);
    }

    /// <summary>Records eager DataSpaces stream parsing before marker detection.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task DataSpacesInitialization()
    {
        var report = new StringBuilder();
        foreach (var shape in new[]
        {
            EmptyDataSpaces, "version-empty", "version-garbage", "map-empty", GarbageMap, "wrong-type",
            NestedTransform, NestedInfo, "wrong-info", "wrong-transform",
        })
        {
            var bytes = await CreateDataSpacesFixture(shape);
            await using var stream = new MemoryStream(bytes, writable: false);
            Record(report, shape, () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
        }

        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "dataspaces-init-observations.txt"), report.ToString());
        await Assert.That(report.Length).IsGreaterThan(0);
    }

    /// <summary>Records marker lookup failure after a successful absent DataSpaces lookup.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [DependsOn(nameof(Inspect))]
    public async Task MarkerLookupFailures()
    {
        const int nameLength = 64;
        const int rightPointer = 72;
        var bytes = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, FixturesFolder, RootFixture));
        var offset = bytes.AsSpan().IndexOf(Encoding.Unicode.GetBytes(MarkerDirectoryName));
        bytes.AsSpan(offset, nameLength).Clear();
        var written = Encoding.Unicode.GetBytes("MiddleNameXX\0", bytes.AsSpan(offset, nameLength));
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset + nameLength), checked((ushort)written));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset + rightPointer), int.MaxValue);
        var report = new StringBuilder();
        await using var stream = new MemoryStream(bytes, writable: false);
        Record(report, "marker-invalid-right-after-dataspaces-absent", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
        var metadata = await CreateDataSpacesFixture(GarbageMap);
        foreach (var behavior in new[] { "metadata-read", "metadata-seek", "metadata-read-io", "metadata-seek-io", "metadata-read-unsupported", "metadata-seek-unsupported" })
        {
            await using var custom = new ProbeStream(metadata, behavior);
            Record(report, behavior, () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(custom));
            _ = report.AppendLine(custom.OperationTrace);
        }

        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "phase-observations.txt"), report.ToString());
        await Assert.That(bytes.Length).IsGreaterThan(SectorSize);
    }

    /// <summary>Records errors when metadata storages cannot enumerate their children.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task MetadataChildrenFailures()
    {
        const int childPointer = 76;
        var report = new StringBuilder();
        foreach (var shape in new[] { NestedInfo, NestedTransform })
        {
            var bytes = await CreateDataSpacesFixture(shape);
            var name = shape == NestedInfo ? "DataSpaceInfo\0" : "TransformInfo\0";
            var offset = bytes.AsSpan().IndexOf(Encoding.Unicode.GetBytes(name));
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset + childPointer), int.MaxValue);
            await using var stream = new MemoryStream(bytes, writable: false);
            Record(report, shape, () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
        }

        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "children-observations.txt"), report.ToString());
        await Assert.That(report.Length).IsGreaterThan(0);
    }

    /// <summary>Records malformed names of enumerated metadata definitions.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task MetadataEntryNameFailures()
    {
        const int nameLengthOffset = 64;
        const ushort oddLength = 3;
        const ushort emptyNameLength = 2;
        const ushort singleCharacterLength = 4;
        const ushort excessiveLength = 66;
        var report = new StringBuilder();
        foreach (var shape in new[] { NestedInfo, NestedTransform })
        {
            var valid = await CreateDataSpacesFixture(shape);
            await File.WriteAllBytesAsync(Path.Combine(AppContext.BaseDirectory, $"{shape}.ole"), valid);
            var entryOffset = valid.AsSpan().IndexOf(Encoding.Unicode.GetBytes("Unused\0"));
            foreach (var length in new ushort[] { 0, oddLength, excessiveLength, emptyNameLength, singleCharacterLength })
            {
                var bytes = (byte[])valid.Clone();
                BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(entryOffset + nameLengthOffset), length);
                await using var stream = new MemoryStream(bytes, writable: false);
                Record(report, $"{shape} nameLength={length}", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
                _ = report.AppendLine(CultureInfo.InvariantCulture, $"position={stream.Position}");
            }
        }

        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "metadata-name-observations.txt"), report.ToString());
        await Assert.That(report.Length).IsGreaterThan(0);
    }

    /// <summary>Records native positions when referenced directory sectors are absent.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [DependsOn(nameof(Inspect))]
    public async Task MissingDirectorySectors()
    {
        const int headerDirectoryStart = 48;
        const int headerFatStart = 76;
        const int nextSector = 2;
        var valid = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, FixturesFolder, RootFixture));
        var report = new StringBuilder();
        foreach (var mutation in new[] { "directory-start2", "directory-chain2" })
        {
            var bytes = (byte[])valid.Clone();
            var directorySector = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(headerDirectoryStart));
            var fatOffset = (BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(headerFatStart)) + 1) * SectorSize;
            var offset = mutation == "directory-start2" ? headerDirectoryStart : fatOffset + (directorySector * sizeof(int));
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset), nextSector);
            await using var stream = new ProbeStream(bytes, NormalStream);
            Record(report, mutation, () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
            _ = report.AppendLine(CultureInfo.InvariantCulture, $"position={stream.Position}");
            _ = report.AppendLine(stream.OperationTrace);
        }

        foreach (var length in new[] { SectorSize, TwoSectors, valid.Length - 1 })
        {
            await using var stream = new ProbeStream(valid[..length], NormalStream);
            Record(report, $"truncated-{length}", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
            _ = report.AppendLine(CultureInfo.InvariantCulture, $"position={stream.Position}");
            _ = report.AppendLine(stream.OperationTrace);
        }

        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "missing-sector-observations.txt"), report.ToString());
        await Assert.That(valid.Length).IsGreaterThan(SectorSize);
    }

    /// <summary>Records validation order for invalid sector sizing and absent FAT sectors.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [DependsOn(nameof(Inspect))]
    public async Task PreflightOrder()
    {
        const int sectorShift = 30;
        const int fatCount = 44;
        const int headerFat = 76;
        const int missingSector = 2;
        var valid = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, FixturesFolder, RootFixture));
        var report = new StringBuilder();
        foreach (var shape in new[] { "sector-shift0", "fat-sector2", "fat-count2", "swapped-fat-absent", "swapped-fat-partial", "swapped-fat-complete" })
        {
            var bytes = (byte[])valid.Clone();
            if (shape.StartsWith("swapped", StringComparison.Ordinal))
            {
                bytes = SwapDirectoryAndFat(valid);
                var length = shape switch
                {
                    "swapped-fat-absent" => TwoSectors,
                    "swapped-fat-partial" => valid.Length - 1,
                    _ => valid.Length,
                };
                bytes = bytes[..length];
            }
            else if (shape == "sector-shift0")
            {
                bytes[sectorShift] = 0;
            }
            else
            {
                BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(shape == "fat-sector2" ? headerFat : fatCount), missingSector);
            }

            await using var stream = new ProbeStream(bytes, NormalStream);
            Record(report, shape, () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
            _ = report.AppendLine(CultureInfo.InvariantCulture, $"finalPosition={stream.Position}");
            _ = report.AppendLine(stream.OperationTrace);
        }

        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "preflight-observations.txt"), report.ToString());
        await Assert.That(valid.Length).IsGreaterThan(SectorSize);
    }

    /// <summary>Records Length callback failures and capability checks before any content read.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [DependsOn(nameof(Inspect))]
    public async Task LengthFailures()
    {
        const int shortLength = 7;
        var valid = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, FixturesFolder, RootFixture));
        var report = new StringBuilder();
        foreach (var bytes in new[] { valid, Array.Empty<byte>(), new byte[shortLength], new byte[SectorSize] })
        {
            foreach (var behavior in new[] { "length", "length-io", "length-unsupported", "unreadable-length-io", "nonseekable-length-io" })
            {
                await using var stream = new ProbeStream(bytes, behavior);
                Record(report, $"length={bytes.Length} behavior={behavior}", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
                _ = report.AppendLine(stream.OperationTrace);
            }
        }

        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "length-observations.txt"), report.ToString());
        await Assert.That(valid.Length).IsGreaterThan(SectorSize);
    }

    /// <summary>Records native header count and negative directory-chain edge cases.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [DependsOn(nameof(Inspect))]
    public async Task HeaderEdges()
    {
        const int fatCount = 44;
        const int directoryStart = 48;
        const int end = -2;
        const int fatSector = -3;
        const int difatSector = -4;
        var valid = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, FixturesFolder, RootFixture));
        var report = new StringBuilder();
        foreach (var value in new[] { -1, end, fatSector, difatSector, 0, 1 })
        {
            foreach (var shape in new[] { "directory-start", "directory-next", "fat-self" })
            {
                var bytes = (byte[])valid.Clone();
                var offset = shape switch
                {
                    "directory-start" => directoryStart,
                    "directory-next" => SectorSize + sizeof(int),
                    _ => SectorSize,
                };
                BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset), value);
                await using var stream = new ProbeStream(bytes, NormalStream);
                Record(report, $"{shape}={value}", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
                _ = report.AppendLine(CultureInfo.InvariantCulture, $"finalPosition={stream.Position}");
            }
        }

        BinaryPrimitives.WriteInt32LittleEndian(valid.AsSpan(fatCount), 0);
        await using var zeroFat = new ProbeStream(valid, NormalStream);
        Record(report, "fat-count0", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(zeroFat));
        _ = report.AppendLine(CultureInfo.InvariantCulture, $"finalPosition={zeroFat.Position}");
        _ = report.AppendLine(zeroFat.OperationTrace);
        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "header-edge-observations.txt"), report.ToString());
        await Assert.That(valid.Length).IsGreaterThan(SectorSize);
    }

    /// <summary>Records native failure mapping when later Length callbacks throw.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [DependsOn(nameof(Inspect))]
    public async Task LaterLengthFailures()
    {
        var valid = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, FixturesFolder, RootFixture));
        var report = new StringBuilder();
        foreach (var behavior in new[]
        {
            "length2", "length3", "length4", "length5", "length6", "length2-io", "length3-io", "length4-io", "length5-io", "length6-io",
            "length2-unsupported", "length3-unsupported", "length4-unsupported", "length5-unsupported", "length6-unsupported",
        })
        {
            await using var stream = new ProbeStream(valid, behavior);
            Record(report, behavior, () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
            _ = report.AppendLine(CultureInfo.InvariantCulture, $"position={stream.Position}");
            _ = report.AppendLine(stream.OperationTrace);
        }

        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "later-length-observations.txt"), report.ToString());
        await Assert.That(valid.Length).IsGreaterThan(SectorSize);
    }

    /// <summary>Records later Length checks relative to eager DataSpaces parsing failures.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task MetadataLengthPhases()
    {
        var report = new StringBuilder();
        foreach (var shape in new[] { EmptyDataSpaces, "map-empty", GarbageMap, NestedInfo, NestedTransform })
        {
            var bytes = await CreateDataSpacesFixture(shape);
            foreach (var behavior in new[] { "length4", "length5", "length6", NormalStream })
            {
                await using var stream = new ProbeStream(bytes, behavior);
                Record(report, $"{shape} {behavior}", () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
                _ = report.AppendLine(CultureInfo.InvariantCulture, $"position={stream.Position}");
                _ = report.AppendLine(stream.OperationTrace);
            }
        }

        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "metadata-length-observations.txt"), report.ToString());
        await Assert.That(report.Length).IsGreaterThan(0);
    }

    /// <summary>Records bounded native reads of cyclic or missing metadata chains.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task CyclicMetadataChains()
    {
        var valid = await CreateDataSpacesFixture("nested-info-payload");
        var report = new StringBuilder();
        var reportPath = Path.Combine(AppContext.BaseDirectory, "cycle-observations.txt");
        foreach (var shape in new[]
        {
            NormalStream, "mini-payload-self", "mini-payload-max", "root-payload-self", "root-payload-max", "minifat-self", "minifat-max",
        })
        {
            var bytes = (byte[])valid.Clone();
            if (shape != NormalStream)
            {
                MutateMetadataChain(bytes, shape);
            }

            await using var stream = new ProbeStream(bytes, NormalStream);
            Record(report, shape, () => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream));
            _ = report.AppendLine(CultureInfo.InvariantCulture, $"position={stream.Position}");
            _ = report.AppendLine(stream.OperationTrace);
            await File.WriteAllTextAsync(reportPath, report.ToString());
        }

        await Assert.That(valid.Length).IsGreaterThan(SectorSize);
    }

    /// <summary>Moves native FAT to sector1 and directory to sector0.</summary>
    /// <param name="valid">The native sector0 FAT/sector1 directory fixture.</param>
    /// <returns>A logically equivalent compound layout.</returns>
    private static byte[] SwapDirectoryAndFat(byte[] valid)
    {
        const int directory = 48;
        const int fat = 76;
        const int end = -2;
        const int fatType = -3;
        var bytes = (byte[])valid.Clone();
        valid.AsSpan(TwoSectors, SectorSize).CopyTo(bytes.AsSpan(SectorSize, SectorSize));
        valid.AsSpan(SectorSize, SectorSize).CopyTo(bytes.AsSpan(TwoSectors, SectorSize));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(directory), 0);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(fat), 1);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(TwoSectors), end);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(TwoSectors + sizeof(int)), fatType);
        return bytes;
    }

    /// <summary>Creates a native fixture with marker and selected DataSpaces metadata.</summary>
    /// <param name="shape">The selected metadata.</param>
    /// <returns>The native compound bytes with neutral storage name renamed.</returns>
    private static async Task<byte[]> CreateDataSpacesFixture(string shape)
    {
        const string neutral = "DataSpacesX";
        var rootType = typeof(EncryptedPackageEnvelope).Assembly.GetType("System.IO.Packaging.StorageRoot")!;
        var factory = rootType.GetMethod("CreateOnStream", BindingFlags.Static | BindingFlags.NonPublic, [typeof(Stream), typeof(FileMode)])!;
        await using var buffer = new MemoryStream();
        var root = (StorageInfo)factory.Invoke(null, [buffer, FileMode.Create])!;
        _ = root.CreateStream(NeutralName);
        if (shape == "wrong-type")
        {
            _ = root.CreateStream(neutral);
        }
        else
        {
            var storage = root.CreateSubStorage(neutral);
            await AddDataSpacesContent(storage, shape);
        }

        _ = rootType.GetMethod("Close", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.Invoke(root, null);
        var bytes = buffer.ToArray();
        Rename(bytes);
        var offset = bytes.AsSpan().IndexOf(Encoding.Unicode.GetBytes(neutral + '\0'));
        _ = Encoding.Unicode.GetBytes("\u0006DataSpaces\0", bytes.AsSpan(offset));
        return bytes;
    }

    /// <summary>Creates metadata entries below the native neutral DataSpaces storage.</summary>
    /// <param name="storage">The native metadata storage.</param>
    /// <param name="shape">The metadata shape.</param>
    /// <returns>The asynchronous operation.</returns>
    private static async Task AddDataSpacesContent(StorageInfo storage, string shape)
    {
        const int garbageLength = 16;
        if (shape == EmptyDataSpaces)
        {
            return;
        }

        if (shape.StartsWith("nested", StringComparison.Ordinal))
        {
            var info = shape.StartsWith(NestedInfo, StringComparison.Ordinal);
            var nested = storage.CreateSubStorage(info ? "DataSpaceInfo" : "TransformInfo");
            if (info)
            {
                var definition = nested.CreateStream("Unused");
                if (shape.EndsWith("payload", StringComparison.Ordinal))
                {
                    await WriteDefinitionPayload(definition);
                }
            }
            else
            {
                _ = nested.CreateSubStorage("Unused");
            }

            return;
        }

        if (shape.StartsWith("wrong", StringComparison.Ordinal))
        {
            _ = storage.CreateStream(shape == "wrong-info" ? "DataSpaceInfo" : "TransformInfo");
            return;
        }

        var name = shape.StartsWith("version", StringComparison.Ordinal) ? "Version" : "DataSpaceMap";
        await using var content = storage.CreateStream(name).GetStream();
        if (!shape.EndsWith("garbage", StringComparison.Ordinal))
        {
            return;
        }

        await content.WriteAsync(new byte[garbageLength]);
    }

    /// <summary>Writes a valid large unreferenced data-space definition.</summary>
    /// <param name="definition">The native definition stream.</param>
    /// <returns>The asynchronous write.</returns>
    private static async Task WriteDefinitionPayload(StreamInfo definition)
    {
        const int definitionLength = 1024;
        var bytes = new byte[definitionLength];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, definitionLength);
        await using var stream = definition.GetStream();
        await stream.WriteAsync(bytes);
    }

    /// <summary>Mutates one metadata chain next-sector field.</summary>
    /// <param name="bytes">The independent native compound bytes.</param>
    /// <param name="shape">The chain and invalid pointer variant.</param>
    private static void MutateMetadataChain(byte[] bytes, string shape)
    {
        const int headerFat = 76;
        const int headerMiniFat = 60;
        const int entryStart = 116;
        var miniFatSector = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(headerMiniFat));
        var fatSector = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(headerFat));
        var tableOffset = (fatSector + 1) * SectorSize;
        var entryIndex = miniFatSector;
        if (shape.StartsWith("mini-payload", StringComparison.Ordinal))
        {
            tableOffset = (miniFatSector + 1) * SectorSize;
            var offset = bytes.AsSpan().IndexOf(Encoding.Unicode.GetBytes("Unused\0"));
            entryIndex = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(offset + entryStart));
        }
        else if (shape.StartsWith("root-payload", StringComparison.Ordinal))
        {
            var offset = bytes.AsSpan().IndexOf(Encoding.Unicode.GetBytes("Root Entry\0"));
            entryIndex = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(offset + entryStart));
        }

        var next = shape.EndsWith("self", StringComparison.Ordinal) ? entryIndex : int.MaxValue;
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(tableOffset + (entryIndex * sizeof(int))), next);
    }

    /// <summary>Mutates one native directory tree field.</summary>
    /// <param name="bytes">The fixture.</param>
    /// <param name="mutation">The mutation.</param>
    private static void MutateDirectory(byte[] bytes, string mutation)
    {
        const int nameLength = 64;
        const int entryType = 66;
        const int leftPointer = 68;
        const int rightPointer = 72;
        const int directoryOffset = 1024;
        const int entrySize = 128;
        const ushort odd = 3;
        const ushort excessive = 66;
        var name = mutation.StartsWith("marker", StringComparison.Ordinal) ? MarkerDirectoryName : UnrelatedName;
        var offset = bytes.AsSpan().IndexOf(Encoding.Unicode.GetBytes(name));
        if (mutation.Contains("name", StringComparison.Ordinal))
        {
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset + nameLength), mutation.EndsWith("odd", StringComparison.Ordinal) ? odd : excessive);
        }
        else if (mutation.Contains("type", StringComparison.Ordinal))
        {
            bytes[offset + entryType] = byte.MaxValue;
        }
        else
        {
            var pointer = mutation.Contains("left", StringComparison.Ordinal) ? leftPointer : rightPointer;
            var value = mutation.EndsWith("self", StringComparison.Ordinal) ? (offset - directoryOffset) / entrySize : int.MaxValue;
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset + pointer), value);
        }
    }

    /// <summary>Adds native unrelated nested content to the marker fixture.</summary>
    /// <param name="shape">The fixture shape.</param>
    /// <param name="root">The native storage root.</param>
    private static void AddUnrelated(string shape, StorageInfo root)
    {
        if (shape != RootStream)
        {
            return;
        }

        _ = root.CreateSubStorage("Unrelated").CreateStream("Child");
    }

    /// <summary>Renames the neutral native directory entry.</summary>
    /// <param name="bytes">Native OLE bytes.</param>
    private static void Rename(byte[] bytes)
    {
            for (var index = 0; index + NameBytes <= bytes.Length; index++)
            {
                if (Encoding.Unicode.GetString(bytes, index, NameBytes).Equals(NeutralName, StringComparison.OrdinalIgnoreCase))
                {
                    bytes[index + LastNameOffset] = (byte)'e';
                }
            }
    }

    /// <summary>Records a native outcome.</summary>
    /// <param name="output">The report.</param>
    /// <param name="label">The case.</param>
    /// <param name="operation">The probe.</param>
    private static void Record(StringBuilder output, string label, Func<bool> operation)
    {
        try
        {
            var result = operation();
            _ = output.AppendLine(CultureInfo.InvariantCulture, $"{label}: {result}");
        }
        catch (Exception exception)
        {
            _ = output.AppendLine(
                CultureInfo.InvariantCulture,
                $"{label}: {exception.GetType().FullName} param={(exception as ArgumentException)?.ParamName} HResult={exception.HResult:X8} {exception.Message}");
            _ = output.AppendLine(CultureInfo.InvariantCulture, $"inner={exception.InnerException}");
        }
    }
}

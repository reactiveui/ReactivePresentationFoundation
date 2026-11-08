// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.IO.Packaging;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace EncryptedPackageEnvelopeOracle;

/// <summary>Observes native encrypted envelope opening and lifecycle.</summary>
public sealed partial class EnvelopeOracleTests
{
    /// <summary>The WPF rights-management transform class identifier.</summary>
    private const string RightsManagementTransform = "{C73DFACD-061F-43B0-8B64-0C620D2A8B50}";

    /// <summary>The first rights-management transform instance name.</summary>
    private const string FirstTransform = "FirstTransform";

    /// <summary>An ordinary stream visible through storage enumeration.</summary>
    private const string VisibleStream = "Visible";

    /// <summary>A map reference that sorts after Visible and can be rewritten in place.</summary>
    private const string VisibleAlias = "vISIBLx";

    /// <summary>Native open uses caller stream capabilities and leaves the stream open after closing.</summary>
    /// <param name="writable">Whether the caller stream is writable.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OpenStreamResolvesTransformAndPreservesCallerOwnership(bool writable)
    {
        await using var stream = new MemoryStream(CreateOpenFixture(RootStream, [FirstTransform]), writable);
        stream.Position = InitialPosition;
        using var envelope = EncryptedPackageEnvelope.Open(stream);
        var storage = envelope.StorageInfo;
        var properties = envelope.PackageProperties;
        var rights = envelope.RightsManagementInformation;

        await Assert.That(envelope.FileOpenAccess).IsEqualTo(writable ? FileAccess.ReadWrite : FileAccess.Read);
        await Assert.That(ReferenceEquals(storage, envelope.StorageInfo)).IsTrue();
        await Assert.That(ReferenceEquals(properties, envelope.PackageProperties)).IsTrue();
        await Assert.That(ReferenceEquals(rights, envelope.RightsManagementInformation)).IsTrue();
        await Assert.That(storage.StreamExists(VisibleStream)).IsTrue();
        var streams = storage.GetStreams();
        await Assert.That(Array.ConvertAll(streams, static item => item.Name)).IsEquivalentTo([VisibleStream, MarkerDirectoryName.TrimEnd('\0')]);
        var marker = storage.GetStreamInfo(MarkerDirectoryName.TrimEnd('\0'));
        await Assert.That(marker.EncryptionOption).IsEqualTo(EncryptionOption.RightsManagement);
        await Assert.That(marker.CompressionOption).IsEqualTo(CompressionOption.NotCompressed);
        await Assert.That(properties.Title).IsNull();
        await Assert.That(rights.CryptoProvider).IsNull();

        envelope.Flush();
        var failure = await Assert.That(envelope.GetPackage).ThrowsExactly<InvalidOperationException>();
        await Assert.That(failure!.Message).IsEqualTo("Stream transformation failed due to uninitialized data transform objects.");
        envelope.Flush();
        envelope.Close();
        envelope.Dispose();
        envelope.Close();

        await Assert.That(stream.CanRead).IsTrue();
        await Assert.That(stream.CanWrite).IsEqualTo(writable);
        await Assert.That(stream.CanSeek).IsTrue();
        await Assert.That(storage.GetStreams).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(() => properties.Title).ThrowsExactly<ObjectDisposedException>();
        var disposed = await Assert.That(envelope.Flush).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(disposed!.Message).IsEqualTo("EncryptedPackageEnvelope object was disposed.");
        await Assert.That(() => envelope.FileOpenAccess).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(() => envelope.StorageInfo).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(() => envelope.PackageProperties).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(() => envelope.RightsManagementInformation).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(envelope.GetPackage).ThrowsExactly<ObjectDisposedException>();
    }

    /// <summary>Open requires a root marker and exactly one mapped rights-management transform.</summary>
    /// <param name="shape">The marker placement.</param>
    /// <param name="transformCount">The number of mapped rights-management transforms.</param>
    /// <param name="message">The expected file format diagnostic.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments("empty", 0, "Document does not contain a package.")]
    [Arguments("nested-stream", 0, "Document does not contain a package.")]
    [Arguments("root-storage", 0, "Document does not contain a package.")]
    [Arguments(RootStream, 0, "Document does not contain any rights management-protected streams.")]
    [Arguments(RootStream, 2, "Document contains multiple Rights Management Encryption Transforms.")]
    public async Task OpenRejectsMissingMarkerOrInvalidTransformCount(string shape, int transformCount, string message)
    {
        var transforms = new[] { FirstTransform, "SecondTransform" }[..transformCount];
        await using var stream = new MemoryStream(CreateOpenFixture(shape, transforms), writable: false);
        var exception = await Assert.That(() => EncryptedPackageEnvelope.Open(stream)).ThrowsExactly<FileFormatException>();
        await Assert.That(exception!.Message).IsEqualTo(message);
        await Assert.That(exception.InnerException).IsNull();
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Open parses the data-space map before checking whether the root marker exists.</summary>
    /// <param name="withMarker">Whether the root marker is present.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task OpenRejectsMalformedDataSpaceMapBeforeCheckingMarker(bool withMarker)
    {
        var bytes = await CreateDataSpacesFixture(GarbageMap);
        if (!withMarker)
        {
            var markerOffset = bytes.AsSpan().IndexOf(Encoding.Unicode.GetBytes(MarkerDirectoryName));
            _ = Encoding.Unicode.GetBytes(NeutralName, bytes.AsSpan(markerOffset));
        }

        await using var stream = new MemoryStream(bytes, writable: false);
        var exception = await Assert.That(() => EncryptedPackageEnvelope.Open(stream)).ThrowsExactly<FileFormatException>();
        await Assert.That(exception!.Message).IsEqualTo("File contains corrupted data.");
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Open defers reading an unrelated storage's corrupt child directory.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task OpenDefersCorruptUnrelatedStorageChildren()
    {
        const int childPointer = 76;
        const string unrelated = "Unrelated";
        var bytes = CreateOpenFixture(RootStream, [FirstTransform], unrelated);
        var storageOffset = bytes.AsSpan().IndexOf(Encoding.Unicode.GetBytes(unrelated + '\0'));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(storageOffset + childPointer), int.MaxValue);

        await using var stream = new MemoryStream(bytes, writable: false);
        using var envelope = EncryptedPackageEnvelope.Open(stream);
        await Assert.That(envelope.FileOpenAccess).IsEqualTo(FileAccess.Read);
        await Assert.That(envelope.StorageInfo.StreamExists(VisibleStream)).IsTrue();
        await Assert.That(envelope.StorageInfo.SubStorageExists(unrelated)).IsTrue();

        var storage = envelope.StorageInfo.GetSubStorageInfo(unrelated);
        var failure = await Assert.That(storage.GetStreams).ThrowsExactly<COMException>();
        await Assert.That(failure!.HResult).IsEqualTo(unchecked((int)0x80030109));

        envelope.Flush();
        envelope.Close();
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Open defers reading an unrelated stream with an invalid mini sector reference.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task OpenDefersCorruptUnrelatedStreamPayload()
    {
        const int startSector = 116;
        const int streamSize = 120;
        var bytes = CreateOpenFixture(RootStream, [FirstTransform]);
        var streamOffset = bytes.AsSpan().IndexOf(Encoding.Unicode.GetBytes(VisibleStream + '\0'));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(streamOffset + startSector), int.MaxValue);
        BinaryPrimitives.WriteInt64LittleEndian(bytes.AsSpan(streamOffset + streamSize), 1);

        await using var stream = new MemoryStream(bytes, writable: false);
        using var envelope = EncryptedPackageEnvelope.Open(stream);
        await Assert.That(envelope.FileOpenAccess).IsEqualTo(FileAccess.Read);
        await Assert.That(envelope.StorageInfo.StreamExists(VisibleStream)).IsTrue();
        var streams = envelope.StorageInfo.GetStreams();
        await Assert.That(Array.ConvertAll(streams, static item => item.Name)).IsEquivalentTo([VisibleStream, MarkerDirectoryName.TrimEnd('\0')]);

        envelope.Flush();
        await using (var malformed = envelope.StorageInfo.GetStreamInfo(VisibleStream).GetStream())
        {
            await Assert.That(malformed.Length).IsEqualTo(1L);
            await Assert.That(malformed.ReadByte).ThrowsExactly<COMException>();
        }

        envelope.Flush();
        envelope.Close();
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>The last case-insensitively equal map entry determines a stream's transform options.</summary>
    /// <param name="duplicate">Whether the later map reference is rewritten to match the earlier one.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OpenUsesLastCaseInsensitiveMapEntry(bool duplicate)
    {
        var bytes = CreateOpenFixture(RootStream, [FirstTransform], visibleMappings: true);
        if (duplicate)
        {
            var aliasOffset = bytes.AsSpan().IndexOf(Encoding.Unicode.GetBytes(VisibleAlias));
            _ = Encoding.Unicode.GetBytes("vISIBLE", bytes.AsSpan(aliasOffset));
        }

        await using var stream = new MemoryStream(bytes, writable: false);
        using var envelope = EncryptedPackageEnvelope.Open(stream);
        var visible = envelope.StorageInfo.GetStreamInfo(VisibleStream);
        await Assert.That(visible.EncryptionOption).IsEqualTo(duplicate ? EncryptionOption.RightsManagement : EncryptionOption.None);
        await Assert.That(visible.CompressionOption).IsEqualTo(duplicate ? CompressionOption.NotCompressed : CompressionOption.Maximum);
    }

    /// <summary>Open reports caller stream validation and native storage failures.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task OpenRejectsUnsupportedStreamsAndNonCompoundContent()
    {
        var nullStream = await Assert.That(static () => EncryptedPackageEnvelope.Open((Stream)null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(nullStream!.ParamName).IsEqualTo("envelopeStream");

        await using var unreadable = new ProbeStream([], "unreadable");
        var noRead = await Assert.That(() => EncryptedPackageEnvelope.Open(unreadable)).ThrowsExactly<ArgumentException>();
        await Assert.That(noRead!.ParamName).IsNull();

        await using var nonseekable = new ProbeStream([], "nonseekable");
        var noSeek = await Assert.That(() => EncryptedPackageEnvelope.Open(nonseekable)).ThrowsExactly<NotSupportedException>();
        await Assert.That(noSeek!.Message).IsEqualTo("Streams for exposure as ILockBytes must be seekable.");
        await Assert.That(nonseekable.CanRead).IsTrue();

        await using var empty = new MemoryStream();
        var nonCompound = await Assert.That(() => EncryptedPackageEnvelope.Open(empty)).ThrowsExactly<IOException>();
        var nativeFailure = await Assert.That(nonCompound!.InnerException).IsTypeOf<COMException>();
        await Assert.That(nativeFailure!.HResult).IsEqualTo(unchecked((int)0x80030050));
        await Assert.That(empty.CanRead).IsTrue();
        await Assert.That(empty.Length).IsEqualTo(0L);
    }

    /// <summary>File opens honor access and release the native storage handle on close.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task OpenPathHonorsAccessAndReleasesFileOnClose()
    {
        var nullPath = await Assert.That(static () => EncryptedPackageEnvelope.Open((string)null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(nullPath!.ParamName).IsEqualTo("envelopeFileName");
        var emptyPath = await Assert.That(static () => EncryptedPackageEnvelope.Open(string.Empty)).ThrowsExactly<ArgumentException>();
        await Assert.That(emptyPath!.ParamName).IsEqualTo("Path");

        var directory = Directory.CreateTempSubdirectory();
        var path = Path.Combine(directory.FullName, "envelope.ole");
        try
        {
            await File.WriteAllBytesAsync(path, CreateOpenFixture(RootStream, [FirstTransform]));
            using (var envelope = EncryptedPackageEnvelope.Open(path))
            {
                await Assert.That(envelope.FileOpenAccess).IsEqualTo(FileAccess.ReadWrite);
                envelope.PackageProperties.Title = "Envelope title";
                envelope.Flush();
                await Assert.That(() => EncryptedPackageEnvelope.Open(path, FileAccess.Read)).ThrowsExactly<IOException>();
            }

            using (var readEnvelope = EncryptedPackageEnvelope.Open(path, FileAccess.Read, FileShare.Read))
            {
                await Assert.That(readEnvelope.FileOpenAccess).IsEqualTo(FileAccess.Read);
                await Assert.That(readEnvelope.PackageProperties.Title).IsEqualTo("Envelope title");
            }

            File.Delete(path);
            await Assert.That(() => EncryptedPackageEnvelope.Open(path)).ThrowsExactly<FileNotFoundException>();
        }
        finally
        {
            File.Delete(path);
            directory.Delete();
        }

        var missingDirectory = await Assert.That(() => EncryptedPackageEnvelope.Open(path)).ThrowsExactly<IOException>();
        var nativeFailure = await Assert.That(missingDirectory!.InnerException).IsTypeOf<COMException>();
        await Assert.That(nativeFailure!.HResult).IsEqualTo(unchecked((int)0x80030003));
    }

    /// <summary>Creates native compound storage with a marker and optional RMS transform metadata.</summary>
    /// <param name="shape">The marker placement.</param>
    /// <param name="transforms">The mapped transform instance names.</param>
    /// <param name="unrelated">The name of an optional unrelated root storage.</param>
    /// <param name="visibleMappings">Whether to add distinct plain and protected mappings for the visible stream and its alias.</param>
    /// <returns>The compound file bytes.</returns>
    private static byte[] CreateOpenFixture(string shape, string[] transforms, string? unrelated = null, bool visibleMappings = false)
    {
        const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
        const string dataSpace = "Protected";
        var assembly = typeof(EncryptedPackageEnvelope).Assembly;
        var rootType = assembly.GetType("System.IO.Packaging.StorageRoot")!;
        var factory = rootType.GetMethod("CreateOnStream", BindingFlags.Static | BindingFlags.NonPublic, [typeof(Stream), typeof(FileMode)])!;
        using var buffer = new MemoryStream();
        var root = (StorageInfo)factory.Invoke(null, [buffer, FileMode.Create])!;
        _ = root.CreateStream(VisibleStream);
        if (shape == RootStream)
        {
            _ = root.CreateStream(NeutralName);
        }
        else if (shape == "root-storage")
        {
            _ = root.CreateSubStorage(NeutralName);
        }
        else if (shape == "nested-stream")
        {
            _ = root.CreateSubStorage("Nested").CreateStream(NeutralName);
        }

        if (unrelated is not null)
        {
            _ = root.CreateSubStorage(unrelated).CreateStream("Child");
        }

        if (transforms.Length > 0)
        {
            var manager = rootType.GetMethod("GetDataSpaceManager", instance)!.Invoke(root, null)!;
            var managerType = manager.GetType();
            var define = managerType.GetMethod("DefineTransform", instance, [typeof(string), typeof(string)])!;
            foreach (var name in transforms)
            {
                _ = define.Invoke(manager, [RightsManagementTransform, name]);
            }

            var defineSpace = managerType.GetMethod("DefineDataSpace", instance, [typeof(string[]), typeof(string)])!;
            _ = defineSpace.Invoke(manager, [transforms, dataSpace]);
            var referenceType = assembly.GetType("MS.Internal.IO.Packaging.CompoundFile.CompoundFileStreamReference")!;
            var reference = Activator.CreateInstance(referenceType, MarkerDirectoryName.TrimEnd('\0'));
            var map = managerType.GetMethod("CreateDataSpaceMapping", instance)!;
            _ = map.Invoke(manager, [reference, dataSpace]);
            if (visibleMappings)
            {
                const string compressionTransform = "{86DE7F2B-DDCE-486d-B016-405BBE82B8BC}";
                const string compressionLabel = "Compression";
                const string plainDataSpace = "Plain";
                _ = define.Invoke(manager, [compressionTransform, compressionLabel]);
                _ = defineSpace.Invoke(manager, [new[] { compressionLabel }, plainDataSpace]);
                _ = map.Invoke(manager, [Activator.CreateInstance(referenceType, VisibleStream), plainDataSpace]);
                _ = map.Invoke(manager, [Activator.CreateInstance(referenceType, VisibleAlias), dataSpace]);
            }
        }

        _ = rootType.GetMethod("Close", instance)!.Invoke(root, null);
        var bytes = buffer.ToArray();
        Rename(bytes);
        return bytes;
    }
}

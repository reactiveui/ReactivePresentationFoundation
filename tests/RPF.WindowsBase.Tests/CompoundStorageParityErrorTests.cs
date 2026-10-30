// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Packaging;
using System.Reflection;
using System.Runtime.ExceptionServices;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the validation order, exception types and disposal rules of the compound storage parity surface.</summary>
public sealed class CompoundStorageParityErrorTests
{
    /// <summary>The name of the compression option type in the WindowsBase assembly.</summary>
    private const string CompressionOptionName = "System.IO.Packaging.CompressionOption";

    /// <summary>The name of the encryption option type in the WindowsBase assembly.</summary>
    private const string EncryptionOptionName = "System.IO.Packaging.EncryptionOption";

    /// <summary>A name longer than the 31 characters a compound file element can hold.</summary>
    private const int OverlongNameLength = 32;

    /// <summary>The length of a corrupt container image.</summary>
    private const int CorruptImageLength = 1024;

    /// <summary>A single byte, used as a buffer length.</summary>
    private const int OneByte = 1;

    /// <summary>Two bytes, used as an over-long read count.</summary>
    private const int TwoBytes = 2;

    /// <summary>A negative position or length.</summary>
    private const int NegativeOne = -1;

    /// <summary>The sector size of a container file that uses 512-byte sectors.</summary>
    private const int SectorSize512 = CompoundFileConstants.SectorSize512;

    /// <summary>The name used for the stream that the access test writes.</summary>
    private const string RulesName = "rules";

    /// <summary>The name used for the packed stream of the option test.</summary>
    private const string PackedName = "packed";

    /// <summary>The name used for the secret stream of the option test.</summary>
    private const string SecretName = "secret";

    /// <summary>The name used for the reserved encrypted package stream.</summary>
    private const string ReservedName = "encryptedpackage";

    /// <summary>The name of the stream that the read-only test creates.</summary>
    private const string ExistingName = "existing";

    /// <summary>A name that the compound file cannot hold.</summary>
    private static readonly string OverlongName = new('n', OverlongNameLength);

    /// <summary>Null and empty names are rejected with the same exception types as WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullAndEmptyNamesAreRejectedWithWpfExceptionTypes()
    {
        await using var stream = new MemoryStream();
        var root = CompoundStorageParityHelpers.CreateContainer(stream).Root;
        await Assert.That(() => root.CreateStream(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => root.CreateStream(string.Empty)).Throws<ArgumentException>();
        await Assert.That(() => root.GetStreamInfo(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => root.StreamExists(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => root.CreateSubStorage(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Missing elements and duplicate creations raise IOException, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingAndDuplicateElementsRaiseIOException()
    {
        await using var stream = new MemoryStream();
        var root = CompoundStorageParityHelpers.CreateContainer(stream).Root;
        await Assert.That(() => root.GetStreamInfo("missing")).Throws<IOException>();
        await Assert.That(() => root.GetSubStorageInfo("missing-storage")).Throws<IOException>();
        _ = root.CreateStream("once");
        _ = root.CreateSubStorage("store");
        await Assert.That(() => root.CreateStream("once")).Throws<IOException>();
        await Assert.That(() => root.CreateSubStorage("store")).Throws<IOException>();
    }

    /// <summary>A name already used by an element of the other kind raises InvalidOperationException.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NameUsedByTheOtherKindRaisesInvalidOperationException()
    {
        await using var stream = new MemoryStream();
        var root = CompoundStorageParityHelpers.CreateContainer(stream).Root;
        _ = root.CreateSubStorage("shared");
        await Assert.That(() => root.CreateStream("shared")).Throws<InvalidOperationException>();
    }

    /// <summary>Deleting an element that does not exist does nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeletingMissingElementsIsSilent()
    {
        await using var stream = new MemoryStream();
        var root = CompoundStorageParityHelpers.CreateContainer(stream).Root;
        root.DeleteStream("none-stream");
        root.DeleteSubStorage("none-storage");
        await Assert.That(root.StreamExists("none-stream")).IsFalse();
    }

    /// <summary>Compression and rights management are reported as not supported rather than silently ignored.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompressionAndRightsManagementAreReportedAsNotSupported()
    {
        await using var stream = new MemoryStream();
        var root = CompoundStorageParityHelpers.CreateContainer(stream).Root;
        await Assert.That(() => InvokeCreateStream(root, PackedName, "Normal", "None")).Throws<NotSupportedException>();
        await Assert.That(() => InvokeCreateStream(root, SecretName, "NotCompressed", "RightsManagement")).Throws<NotSupportedException>();
        await Assert.That(root.StreamExists(PackedName)).IsFalse();
    }

    /// <summary>The stream name reserved for encrypted packages is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReservedEncryptedPackageNameIsRejected()
    {
        await using var stream = new MemoryStream();
        var root = CompoundStorageParityHelpers.CreateContainer(stream).Root;
        await Assert.That(() => root.CreateStream(ReservedName)).Throws<ArgumentException>();
    }

    /// <summary>After a container is closed, its storages and streams report disposal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisposedContainerRejectsHandleUse()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var root = container.Root;
        var info = root.CreateStream("live");
        container.Close();
        await Assert.That(() => root.StreamExists("live")).Throws<ObjectDisposedException>();
        await Assert.That(info.Name).IsEqualTo(string.Empty);
        await Assert.That(() => info.GetStream()).Throws<ObjectDisposedException>();
    }

    /// <summary>Stream access, mode and argument rules match the WPF stream.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StreamAccessAndArgumentRulesAreEnforced()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var info = container.Root.CreateStream(RulesName);
        CompoundStorageParityHelpers.WriteStream(info, CompoundStorageParityHelpers.Pattern(OneByte, 0));
        await using (var reader = info.GetStream(FileMode.Open, FileAccess.Read))
        {
            await Assert.That(reader.CanWrite).IsFalse();
            await Assert.That(() => reader.Write(new byte[OneByte], 0, OneByte)).Throws<NotSupportedException>();
            await Assert.That(() => reader.SetLength(0)).Throws<NotSupportedException>();
        }

        await using (var writer = info.GetStream(FileMode.OpenOrCreate, FileAccess.Write))
        {
            await Assert.That(writer.CanRead).IsFalse();
            await Assert.That(() => writer.Read(new byte[OneByte], 0, OneByte)).Throws<NotSupportedException>();
        }

        await Assert.That(() => info.GetStream(FileMode.Append)).Throws<ArgumentException>();
        await Assert.That(() => info.GetStream(FileMode.CreateNew)).Throws<ArgumentException>();
        await using var seekable = info.GetStream();
        await Assert.That(() => seekable.Seek(NegativeOne, SeekOrigin.Begin)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => seekable.Position = NegativeOne).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => seekable.SetLength(NegativeOne)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => seekable.Read(null!, 0, 0)).Throws<ArgumentNullException>();
        await Assert.That(() => seekable.Read(new byte[OneByte], 0, TwoBytes)).Throws<ArgumentException>();
        container.Close();
    }

    /// <summary>A stream handle whose element was deleted reports disposal and refuses to open a stream.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeletedStreamHandleReportsDisposal()
    {
        await using var stream = new MemoryStream();
        var container = CompoundStorageParityHelpers.CreateContainer(stream);
        var handle = container.Root.CreateStream("placeholder");
        container.Root.DeleteStream("placeholder");
        await Assert.That(handle.Name).IsEqualTo(string.Empty);
        await Assert.That(() => handle.GetStream(FileMode.Open)).Throws<ObjectDisposedException>();
        container.Close();
    }

    /// <summary>A container opened read-only refuses creation and deletion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlyContainerRefusesChanges()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Path.GetRandomFileName()}.cfb");
        try
        {
            var writer = CompoundFileContainerFactory.Open(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None, SectorSize512);
            _ = writer.Root.CreateStream(ExistingName);
            writer.Close();

            var reader = CompoundFileContainerFactory.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read, SectorSize512);
            await Assert.That(() => reader.Root.CreateStream("added")).Throws<IOException>();
            await Assert.That(() => reader.Root.DeleteStream(ExistingName)).Throws<UnauthorizedAccessException>();
            reader.Close();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>A stream that is not a compound file is rejected as an IOException.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CorruptImageIsRejectedAsIOException()
    {
        await using var stream = new MemoryStream(new byte[CorruptImageLength]);
        await Assert.That(() => CompoundFileContainerFactory.CreateOnStream(stream)).Throws<IOException>();
    }

    /// <summary>A name longer than a compound file element can hold is rejected as an IOException.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OverlongNameIsRejectedAsIOException()
    {
        await using var stream = new MemoryStream();
        var root = CompoundStorageParityHelpers.CreateContainer(stream).Root;
        await Assert.That(() => root.CreateStream(OverlongName)).Throws<IOException>();
        await Assert.That(root.StreamExists(OverlongName)).IsFalse();
    }

    /// <summary>Calls CreateStream with the compression and encryption options named as strings, through the WindowsBase enum types.</summary>
    /// <param name="root">The storage to create the stream in.</param>
    /// <param name="name">The stream name.</param>
    /// <param name="compression">The name of the compression option.</param>
    /// <param name="encryption">The name of the encryption option.</param>
    /// <returns>The created stream handle.</returns>
    private static object InvokeCreateStream(StorageInfo root, string name, string compression, string encryption)
    {
        var assembly = typeof(StorageInfo).Assembly;
        var compressionType = assembly.GetType(CompressionOptionName)!;
        var encryptionType = assembly.GetType(EncryptionOptionName)!;
        var method = typeof(StorageInfo).GetMethod(nameof(StorageInfo.CreateStream), [typeof(string), compressionType, encryptionType])!;
        var arguments = new object[] { name, Enum.Parse(compressionType, compression), Enum.Parse(encryptionType, encryption) };
        try
        {
            return method.Invoke(root, arguments)!;
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }
}

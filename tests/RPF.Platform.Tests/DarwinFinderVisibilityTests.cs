// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;

namespace RPF.Platform.Tests;

/// <summary>Checks packed Finder metadata and the native no-follow visibility policy.</summary>
public sealed partial class DarwinFinderVisibilityTests
{
    /// <summary>The reply size: the u_int32_t length followed by the 32-byte FinderInfo.</summary>
    private const int ResponseSize = 36;

    /// <summary>The Finder flags offset: the length field plus the flags offset inside FileInfo and FolderInfo.</summary>
    private const int FlagsOffset = 12;

    /// <summary>The size of the zero-filled test buffers, leaving room past the expected reply.</summary>
    private const int BufferSize = ResponseSize * 2;

    /// <summary>The attrlist reserved-field offset.</summary>
    private const int ReservedOffset = 2;

    /// <summary>The attrlist common-mask offset.</summary>
    private const int CommonMaskOffset = 4;

    /// <summary>The offset of the attrlist volume, directory, file and fork masks.</summary>
    private const int OtherGroupsOffset = 8;

    /// <summary>The attrlist bitmap count, ATTR_BIT_MAP_COUNT.</summary>
    private const ushort AttributeGroupCount = 5;

    /// <summary>The FinderInfo attribute, ATTR_CMN_FNDRINFO.</summary>
    private const uint FinderInfoAttribute = 0x00004000;

    /// <summary>An arbitrary inode.</summary>
    private const ulong SampleInode = 3;

    /// <summary>Darwin ENOTSUP.</summary>
    private const int NotSupported = 45;

    /// <summary>Darwin ENOSYS.</summary>
    private const int NotImplemented = 78;

    /// <summary>Darwin EACCES.</summary>
    private const int AccessDenied = 13;

    /// <summary>Darwin EIO.</summary>
    private const int IoError = 5;

    /// <summary>Darwin ENOENT.</summary>
    private const int NoEntry = 2;

    /// <summary>FinderInfo is big endian even though its containing attribute buffer is little endian.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParsesBigEndianFlags()
    {
        var bytes = Response(ResponseSize);
        bytes[FlagsOffset] = 0x40;
        bytes[FlagsOffset + 1] = 0x01;
        await Assert.That(DarwinFinderVisibility.TryParse(bytes, out var flags)).IsTrue();
        await Assert.That(flags).IsEqualTo((ushort)0x4001);
        var entry = new UnixFolderSnapshotIdentity.EntryMetadata(0x4000, 1, 0, SampleInode, 0, flags);
        await Assert.That(UnixFolderSnapshotIdentity.IsVisible(entry, false)).IsFalse();
        await Assert.That(UnixFolderSnapshotIdentity.IsVisible(entry, true)).IsTrue();
    }

    /// <summary>The kernel zero-fills FinderInfo for an entry without it, which leaves the entry visible.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ZeroFilledFinderInfoIsVisible()
    {
        await Assert.That(DarwinFinderVisibility.TryParse(Response(ResponseSize), out var flags)).IsTrue();
        await Assert.That(flags).IsEqualTo((ushort)0);
        var entry = new UnixFolderSnapshotIdentity.EntryMetadata(0x4000, 1, 0, SampleInode, 0, flags);
        await Assert.That(UnixFolderSnapshotIdentity.IsVisible(entry, false)).IsTrue();
    }

    /// <summary>Only the exact length of the requested reply is accepted.</summary>
    /// <param name="length">The reported length.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0U)]
    [Arguments(4U)]
    [Arguments(24U)]
    [Arguments(35U)]
    [Arguments(37U)]
    [Arguments(56U)]
    public async Task RejectsUnexpectedLengths(uint length) =>
        await Assert.That(DarwinFinderVisibility.TryParse(Response(length), out _)).IsFalse();

    /// <summary>A buffer shorter than the reply is rejected even when its length field matches.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectsTruncatedBuffer()
    {
        var bytes = new byte[ResponseSize - 1];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, ResponseSize);
        await Assert.That(DarwinFinderVisibility.TryParse(bytes, out _)).IsFalse();
    }

    /// <summary>The request asks only for FinderInfo, so the kernel zero-fills it for an entry without any.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RequestAsksOnlyForFinderInfo()
    {
        var request = new byte[DarwinFinderVisibility.RequestSize];
        request.AsSpan().Fill(0xff);
        DarwinFinderVisibility.WriteRequest(request);
        var bitmapCount = BinaryPrimitives.ReadUInt16LittleEndian(request);
        var reserved = BinaryPrimitives.ReadUInt16LittleEndian(request.AsSpan(ReservedOffset));
        var common = BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(CommonMaskOffset));
        var otherGroupsClear = request.AsSpan(OtherGroupsOffset).IndexOfAnyExcept((byte)0) < 0;
        await Assert.That(bitmapCount).IsEqualTo(AttributeGroupCount);
        await Assert.That(reserved).IsEqualTo((ushort)0);
        await Assert.That(common).IsEqualTo(FinderInfoAttribute);
        await Assert.That(otherGroupsClear).IsTrue();
    }

    /// <summary>Access, I/O, and missing-entry errors must not be confused with unavailable filesystem metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OnlyExplicitUnsupportedErrorsAreAccepted()
    {
        await Assert.That(DarwinFinderVisibility.IsUnsupported(NotSupported)).IsTrue();
        await Assert.That(DarwinFinderVisibility.IsUnsupported(NotImplemented)).IsTrue();
        await Assert.That(DarwinFinderVisibility.IsUnsupported(AccessDenied)).IsFalse();
        await Assert.That(DarwinFinderVisibility.IsUnsupported(IoError)).IsFalse();
        await Assert.That(DarwinFinderVisibility.IsUnsupported(NoEntry)).IsFalse();
    }

    /// <summary>Actual read sequences reject replacement and flag mutation and preserve native failures.</summary>
    /// <param name="scenario">The simulated concurrent filesystem operation.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("stable")]
    [Arguments("replacement")]
    [Arguments("final-replacement")]
    [Arguments("flags")]
    [Arguments("finder-missing")]
    [Arguments("stat-missing")]
    [Arguments("io")]
    public async Task CheckedReadsRejectRacesAndPreserveErrors(string scenario)
    {
        var original = new UnixFolderSnapshotIdentity.EntryMetadata(0xa000, 1, 0, SampleInode, 0);
        var result = original;
        var metadataReads = 0;
        var finderReads = 0;
        var success = UnixFolderSnapshotIdentity.TryReadFinderMetadata(ref result, ReadMetadata, ReadFinder, out var error);
        await Assert.That(success).IsEqualTo(scenario == "stable");
        var expectedError = scenario switch { "finder-missing" or "stat-missing" => NoEntry, "io" => IoError, _ => 0 };
        await Assert.That(error).IsEqualTo(expectedError);

        bool ReadMetadata(out UnixFolderSnapshotIdentity.EntryMetadata metadata, out int nativeError)
        {
            metadataReads++;
            metadata = original;
            nativeError = scenario == "stat-missing" ? NoEntry : 0;
            if (scenario == "replacement" || (scenario == "final-replacement" && metadataReads > 1))
            {
                metadata = metadata with { Inode = SampleInode + 1 };
            }

            return nativeError == 0;
        }

        bool ReadFinder(out ushort flags, out int nativeError)
        {
            finderReads++;
            flags = scenario == "flags" && finderReads > 1 ? (ushort)0x4000 : (ushort)0;
            nativeError = scenario switch { "finder-missing" => NoEntry, "io" => IoError, _ => 0 };
            return nativeError == 0;
        }
    }

    /// <summary>Actual Darwin metadata hides a directory while its visible symbolic link remains navigable.</summary>
    /// <param name="fallback">Whether to exercise the path fallback.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NativeSnapshotDoesNotUseTargetFinderFlags(bool fallback)
    {
        if (!OperatingSystem.IsMacOS())
        {
            Skip.Test("Requires Darwin FinderInfo syscalls.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-finder-");
        try
        {
            var target = Directory.CreateDirectory(Path.Combine(root.FullName, "hidden-target")).FullName;
            var link = Path.Combine(root.FullName, "visible-link");
            _ = Directory.CreateSymbolicLink(link, target);
            var hiddenLink = Path.Combine(root.FullName, "hidden-link");
            _ = Directory.CreateSymbolicLink(hiddenLink, target);
            await Assert.That(SetInvisible(target)).IsEqualTo(0);
            await Assert.That(SetInvisible(hiddenLink)).IsEqualTo(0);
            var success = fallback
                ? UnixFolderDialogRootEntries.ReadExistingFallbackForTesting(root.FullName, false, out var children, out var links)
                : UnixFolderDialogRootEntries.Read(root.FullName, false, out children, out links);
            await Assert.That(success).IsTrue();
            await Assert.That(children.Length == 1 && children[0] == link).IsTrue();
            await Assert.That(links).IsTrue();
            await Assert.That(UnixFolderDialogRootEntries.Read(root.FullName, true, out children, out links)).IsTrue();
            await Assert.That(children.Length == 3 && new HashSet<string>(children, StringComparer.Ordinal).SetEquals([target, link, hiddenLink])).IsTrue();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>Creates a zero-filled reply with the given length field and room past the expected size.</summary>
    /// <param name="length">The reported length.</param>
    /// <returns>The response buffer.</returns>
    private static byte[] Response(uint length)
    {
        var bytes = new byte[BufferSize];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, length);
        return bytes;
    }

    /// <summary>Writes only Finder's invisible bit using the native extended-attribute ABI.</summary>
    /// <param name="path">The entry path.</param>
    /// <returns>The native status.</returns>
    private static unsafe int SetInvisible(string path)
    {
        Span<byte> bytes = stackalloc byte[32];
        bytes.Clear();
        bytes[8] = 0x40;
        fixed (byte* data = bytes)
        {
            return NativeMethods.SetAttribute(path, "com.apple.FinderInfo", data, (nuint)bytes.Length, 0, 1);
        }
    }

    /// <summary>Darwin extended-attribute operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Sets FinderInfo without following a final link.</summary>
        /// <param name="path">The entry path.</param>
        /// <param name="name">The attribute name.</param>
        /// <param name="value">The attribute bytes.</param>
        /// <param name="size">The byte count.</param>
        /// <param name="position">The zero resource-fork position.</param>
        /// <param name="options">XATTR_NOFOLLOW.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "setxattr", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        internal static unsafe partial int SetAttribute(string path, string name, byte* value, nuint size, uint position, int options);
    }
}

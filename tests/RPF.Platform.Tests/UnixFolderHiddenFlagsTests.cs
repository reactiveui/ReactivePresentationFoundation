// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;

namespace RPF.Platform.Tests;

/// <summary>Checks BSD hidden flags without treating link targets as the displayed entries.</summary>
public sealed partial class UnixFolderHiddenFlagsTests
{
    /// <summary>The reason native tests require Darwin.</summary>
    private const string DarwinRequired = "Requires macOS BSD hidden flags.";

    /// <summary>The simulated inode.</summary>
    private const ulong SimulatedInode = 123;

    /// <summary>Simulated Darwin metadata checks the LP64 flags offset independently of the host OS.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DarwinFlagsUseStat64Offset()
    {
        const int ModeOffset = 4;
        const int InodeOffset = 8;
        const int BlockSizeOffset = 112;
        const int FlagsOffset = 116;
        const int GenerationOffset = 120;
        const uint BlockSize = 4096;
        const uint Generation = 99;
        var bytes = new byte[256];
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(ModeOffset), 0xa000);
        BinaryPrimitives.WriteUInt64LittleEndian(bytes.AsSpan(InodeOffset), SimulatedInode);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(BlockSizeOffset), BlockSize);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(FlagsOffset), 0x8001);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(GenerationOffset), Generation);
        var metadata = MemoryMarshal.Read<UnixFolderSnapshotIdentity.DarwinStat>(bytes);
        await Assert.That(metadata.Mode).IsEqualTo((ushort)0xa000);
        await Assert.That(metadata.Inode).IsEqualTo(SimulatedInode);
        await Assert.That(metadata.Flags).IsEqualTo(0x8001U);
    }

    /// <summary>Only UF_HIDDEN affects native entry visibility and show-hidden overrides it.</summary>
    /// <param name="flags">Simulated no-follow flags.</param>
    /// <param name="visible">Expected visibility with hidden entries disabled.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0U, true)]
    [Arguments(1U, true)]
    [Arguments(0x8000U, false)]
    [Arguments(0x8001U, false)]
    public async Task EntryFlagsDetermineVisibility(uint flags, bool visible)
    {
        var entry = new UnixFolderSnapshotIdentity.EntryMetadata(0xa000, 1, 0, SimulatedInode, flags);
        await Assert.That(UnixFolderSnapshotIdentity.IsVisible(entry, false)).IsEqualTo(visible);
        await Assert.That(UnixFolderSnapshotIdentity.IsVisible(entry, true)).IsTrue();
    }

    /// <summary>A flags-only mutation invalidates the link metadata used for race detection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FlagsParticipateInEntryEquality()
    {
        var original = new UnixFolderSnapshotIdentity.EntryMetadata(0xa000, 1, 0, SimulatedInode, 0);
        await Assert.That(original == original with { Flags = UnixFolderSnapshotIdentity.DarwinHidden }).IsFalse();
        await Assert.That(original == original with { Flags = 1 }).IsFalse();
    }

    /// <summary>Actual Darwin flags hide directories and links while a visible link can target a hidden directory.</summary>
    /// <param name="fallback">Whether to exercise unsupported-identity path classification.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DarwinSnapshotUsesEntryVisibility(bool fallback)
    {
        if (!OperatingSystem.IsMacOS())
        {
            Skip.Test(DarwinRequired);
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-hidden-flags-");
        try
        {
            var parent = Directory.CreateDirectory(Path.Combine(root.FullName, "parent")).FullName;
            var target = Directory.CreateDirectory(Path.Combine(root.FullName, "target")).FullName;
            var hidden = Directory.CreateDirectory(Path.Combine(parent, "hidden")).FullName;
            var visible = Directory.CreateDirectory(Path.Combine(parent, "visible")).FullName;
            var dot = Directory.CreateDirectory(Path.Combine(parent, ".dot")).FullName;
            var hiddenLink = Path.Combine(parent, "hidden-link");
            var visibleLink = Path.Combine(parent, "visible-link");
            _ = Directory.CreateSymbolicLink(hiddenLink, visible);
            _ = Directory.CreateSymbolicLink(visibleLink, target);
            await Assert.That(NativeMethods.ChangeFlags(hidden, UnixFolderSnapshotIdentity.DarwinHidden)).IsEqualTo(0);
            await Assert.That(NativeMethods.ChangeFlags(target, UnixFolderSnapshotIdentity.DarwinHidden)).IsEqualTo(0);
            await Assert.That(NativeMethods.ChangeLinkFlags(hiddenLink, UnixFolderSnapshotIdentity.DarwinHidden)).IsEqualTo(0);
            var success = fallback
                ? UnixFolderDialogRootEntries.ReadExistingFallbackForTesting(parent, false, out var children, out var hasLinks)
                : UnixFolderDialogRootEntries.Read(parent, false, out children, out hasLinks);
            await Assert.That(success).IsTrue();
            await Assert.That(children).IsEquivalentTo(new[] { visible, visibleLink });
            await Assert.That(hasLinks).IsTrue();
            success = fallback
                ? UnixFolderDialogRootEntries.ReadExistingFallbackForTesting(parent, true, out children, out hasLinks)
                : UnixFolderDialogRootEntries.Read(parent, true, out children, out hasLinks);
            await Assert.That(success).IsTrue();
            await Assert.That(children).IsEquivalentTo(new[] { hidden, visible, dot, hiddenLink, visibleLink });
            await Assert.That(hasLinks).IsTrue();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>A hidden dangling link is skipped before target resolution and does not mark visible links.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DarwinHiddenLinkDoesNotFollowTarget()
    {
        if (!OperatingSystem.IsMacOS())
        {
            Skip.Test(DarwinRequired);
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-hidden-link-");
        try
        {
            var link = Path.Combine(root.FullName, "hidden-link");
            _ = File.CreateSymbolicLink(link, Path.Combine(root.FullName, "absent"));
            await Assert.That(NativeMethods.ChangeLinkFlags(link, UnixFolderSnapshotIdentity.DarwinHidden)).IsEqualTo(0);
            var followed = false;
            var success = UnixFolderDialogRootEntries.Read(root.FullName, false, out var children, out var hasLinks, afterLinkFollow: _ => followed = true);
            await Assert.That(success).IsTrue();
            await Assert.That(children.Length).IsEqualTo(0);
            await Assert.That(hasLinks).IsFalse();
            await Assert.That(followed).IsFalse();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>A link becoming hidden during target resolution invalidates the snapshot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DarwinLinkFlagsMutationRejectsSnapshot()
    {
        if (!OperatingSystem.IsMacOS())
        {
            Skip.Test(DarwinRequired);
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-hidden-link-race-");
        try
        {
            var parent = Directory.CreateDirectory(Path.Combine(root.FullName, "parent")).FullName;
            var target = Directory.CreateDirectory(Path.Combine(root.FullName, "target")).FullName;
            var link = Path.Combine(parent, "link");
            _ = Directory.CreateSymbolicLink(link, target);
            var changed = -1;
            var success = UnixFolderDialogRootEntries.Read(parent, false, out var children, out var hasLinks, afterLinkFollow: _ =>
                changed = NativeMethods.ChangeLinkFlags(link, UnixFolderSnapshotIdentity.DarwinHidden));
            await Assert.That(changed).IsEqualTo(0);
            await Assert.That(success).IsFalse();
            await Assert.That(children.Length).IsEqualTo(0);
            await Assert.That(hasLinks).IsFalse();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>Darwin flag mutation operations used by native tests.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Sets flags on a directory.</summary>
        /// <param name="path">The directory path.</param>
        /// <param name="flags">The BSD flags.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "chflags", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        internal static partial int ChangeFlags(string path, uint flags);

        /// <summary>Sets flags on a link without following its target.</summary>
        /// <param name="path">The link path.</param>
        /// <param name="flags">The BSD flags.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "lchflags", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        internal static partial int ChangeLinkFlags(string path, uint flags);
    }
}

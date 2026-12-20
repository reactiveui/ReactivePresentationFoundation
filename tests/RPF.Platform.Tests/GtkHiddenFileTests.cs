// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using RPF.Platform;

namespace RPF.Platform.Tests;

/// <summary>Checks literal GTK hidden-file policy without applying that policy to Cocoa.</summary>
public sealed partial class GtkHiddenFileTests
{
    /// <summary>A literal entry listed by multiple test policies.</summary>
    private const string Listed = "listed";

    /// <summary>The GTK policy filename.</summary>
    private const string HiddenFile = ".hidden";

    /// <summary>Reason for skipping Linux descriptor tests on other systems.</summary>
    private const string RequiresLinuxDescriptors = "Requires Linux directory descriptors.";

    /// <summary>Linux hidden lists preserve whitespace, CR, case, comments, BOM and invalid byte identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FiltersLiteralNamesWithoutNormalization()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(RequiresLinuxDescriptors);
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-hidden-literal-");
        try
        {
            string[] names = [Listed, " Listed ", "listed-cr", "listed-cr\r", "Case", "case", "#literal", "bom", "\uFEFFbom", "replacement-\uFFFD", "ordinary~", ".dot"];
            foreach (var name in names)
            {
                _ = Directory.CreateDirectory(Path.Combine(root.FullName, name));
            }

            const byte Newline = 10;
            byte[] content = [.. "listed\n Listed \nlisted-cr\r\nCase\n#literal\n\uFEFFbom\nreplacement-"u8, 0xff, Newline];
            await File.WriteAllBytesAsync(Path.Combine(root.FullName, HiddenFile), content);
            await Assert.That(UnixFolderDialogRootEntries.ReadExisting(root.FullName, false, out var children, out _)).IsTrue();
            foreach (var name in new[] { Listed, " Listed ", "listed-cr\r", "Case", "#literal", "\uFEFFbom", ".dot" })
            {
                await Assert.That(children.Contains(Path.Combine(root.FullName, name))).IsFalse();
            }

            foreach (var name in new[] { "listed-cr", "case", "bom", "replacement-\uFFFD", "ordinary~" })
            {
                await Assert.That(children.Contains(Path.Combine(root.FullName, name))).IsTrue();
            }

            await Assert.That(UnixFolderDialogRootEntries.ReadExisting(root.FullName, true, out var all, out _)).IsTrue();
            await Assert.That(all.Length).IsEqualTo(names.Length);
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>A NUL terminates the GLib C string and nested folders have their own policy.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StopsAtNullAndDoesNotInheritParentList()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(RequiresLinuxDescriptors);
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-hidden-scope-");
        try
        {
            var listed = Directory.CreateDirectory(Path.Combine(root.FullName, Listed));
            var visible = Directory.CreateDirectory(Path.Combine(root.FullName, "visible"));
            var nested = Directory.CreateDirectory(Path.Combine(visible.FullName, Listed));
            await File.WriteAllBytesAsync(Path.Combine(root.FullName, HiddenFile), "listed\0\nvisible"u8.ToArray());
            await Assert.That(UnixFolderDialogRootEntries.ReadExisting(root.FullName, false, out var children, out _)).IsTrue();
            await Assert.That(children.Contains(listed.FullName)).IsFalse();
            await Assert.That(children.Contains(visible.FullName)).IsTrue();
            await Assert.That(UnixFolderDialogRootEntries.ReadExisting(visible.FullName, false, out var descendants, out _)).IsTrue();
            await Assert.That(descendants.Contains(nested.FullName)).IsTrue();
            await Assert.That(UnixFolderDialogRootEntries.ReadExistingFallbackForTesting(root.FullName, false, out var fallback, out _)).IsTrue();
            await Assert.That(fallback.Contains(listed.FullName)).IsFalse();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>Policy symlink targets may be zero-size proc files and need periodic refresh.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadsZeroSizeRegularPolicyTargetAndTracksItsLink()
    {
        const string Target = "/proc/sys/kernel/hostname";
        if (!OperatingSystem.IsLinux() || !File.Exists(Target))
        {
            Skip.Test("Requires Linux procfs hostname.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-hidden-proc-");
        try
        {
            var name = (await File.ReadAllTextAsync(Target)).TrimEnd('\n');
            var child = Directory.CreateDirectory(Path.Combine(root.FullName, name));
            _ = File.CreateSymbolicLink(Path.Combine(root.FullName, HiddenFile), Target);
            await Assert.That(new FileInfo(Target).Length).IsEqualTo(0L);
            await Assert.That(UnixFolderDialogRootEntries.ReadExisting(root.FullName, false, out var children, out var hasLinks)).IsTrue();
            await Assert.That(children.Contains(child.FullName)).IsFalse();
            await Assert.That(hasLinks).IsTrue();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>Both absent libc exports and denied syscalls fall back to descriptor metadata.</summary>
    /// <param name="missingExport">Whether statx is absent rather than returning an error.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReadsRegularPolicyWithoutStatx(bool missingExport)
    {
        if (!OperatingSystem.IsLinux() || RuntimeInformation.ProcessArchitecture is not (Architecture.X64 or Architecture.Arm64))
        {
            Skip.Test("Requires the supported Linux fstat fallback ABI.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-hidden-stat-fallback-");
        try
        {
            await File.WriteAllTextAsync(Path.Combine(root.FullName, HiddenFile), Listed);
            var names = ReadPolicy(root.FullName, out var refresh, () =>
                missingExport ? throw new EntryPointNotFoundException() : false);
            await Assert.That(names?.Contains(Listed) == true).IsTrue();
            await Assert.That(refresh).IsTrue();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>A regular entry replaced by a symlink after lookup still requests periodic rechecking.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RechecksPolicyReplacedWithSymlinkBeforeOpen()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(RequiresLinuxDescriptors);
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-hidden-replace-");
        try
        {
            var path = Path.Combine(root.FullName, HiddenFile);
            var target = Path.Combine(root.FullName, "target");
            await File.WriteAllTextAsync(path, "original");
            await File.WriteAllTextAsync(target, Listed);
            var names = ReadPolicy(root.FullName, out var refresh, static () => true, () =>
            {
                File.Delete(path);
                _ = File.CreateSymbolicLink(path, target);
            });
            await Assert.That(names?.Contains(Listed) == true).IsTrue();
            await Assert.That(refresh).IsTrue();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>A dangling policy link appearing during lookup still requests periodic refresh.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RechecksDanglingPolicyCreatedBeforeOpen()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(RequiresLinuxDescriptors);
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-hidden-dangling-");
        var external = Directory.CreateTempSubdirectory("rpf-hidden-target-");
        try
        {
            var target = Path.Combine(external.FullName, "target");
            var missing = ReadPolicy(root.FullName, out var missingRefresh, static () => true);
            await Assert.That(missing).IsNull();
            await Assert.That(missingRefresh).IsFalse();

            var names = ReadPolicy(root.FullName, out var refresh, static () => true, () =>
                _ = File.CreateSymbolicLink(Path.Combine(root.FullName, HiddenFile), target));
            await Assert.That(names).IsNull();
            await Assert.That(refresh).IsTrue();

            await File.WriteAllTextAsync(target, Listed);
            var resolved = ReadPolicy(root.FullName, out _, static () => true);
            await Assert.That(resolved?.Contains(Listed) == true).IsTrue();
        }
        finally
        {
            root.Delete(true);
            external.Delete(true);
        }
    }

    /// <summary>An isolated process can open the policy as descriptor zero after stdin closes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadsPolicyWhenOpenReturnsDescriptorZero()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_TEST_CLOSED_STDIN") != "1")
        {
            Skip.Test("Requires an isolated Linux process with disposable standard input.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-hidden-fd-zero-");
        try
        {
            await File.WriteAllTextAsync(Path.Combine(root.FullName, HiddenFile), Listed);
            var names = ReadPolicy(root.FullName, out _, static () => true, static () => _ = NativeMethods.Close(0));
            await Assert.That(names?.Contains(Listed) == true).IsTrue();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>The readable descriptor may also be zero after the pin and proc directory are open.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadsPolicyWhenReadableOpenReturnsDescriptorZero()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_TEST_CLOSED_STDIN") != "1")
        {
            Skip.Test("Requires an isolated Linux process with disposable standard input.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-hidden-readable-fd-zero-");
        try
        {
            await File.WriteAllTextAsync(Path.Combine(root.FullName, HiddenFile), Listed);
            var names = ReadPolicy(root.FullName, out _, static () => true, hooks: new() { BeforeReadableOpen = static () => _ = NativeMethods.Close(0) });
            await Assert.That(names?.Contains(Listed) == true).IsTrue();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>Fallback metadata rejects nonblocking FIFOs and devices before attempting to read.</summary>
    /// <param name="fifo">Whether to create a FIFO rather than a device symlink.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RejectsSpecialPolicyWithoutStatx(bool fifo)
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Requires Linux special files.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-hidden-special-");
        try
        {
            var path = Path.Combine(root.FullName, HiddenFile);
            if (fifo)
            {
                await Assert.That(NativeMethods.MakeFifo(path, 0x180)).IsEqualTo(0);
            }
            else
            {
                _ = File.CreateSymbolicLink(path, "/dev/zero");
            }

            var reopened = false;
            var names = ReadPolicy(root.FullName, out _, static () => false, hooks: new() { BeforeReopen = () => reopened = true });
            await Assert.That(names).IsNull();
            await Assert.That(reopened).IsFalse();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>Replacing the pathname after classification cannot redirect the pinned read.</summary>
    /// <param name="fifo">Whether the replacement is a FIFO rather than a device link.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReadsPinnedPolicyWhenReplacedWithSpecialFile(bool fifo)
    {
        if (!OperatingSystem.IsLinux() || !Directory.Exists("/proc/self/fd"))
        {
            Skip.Test("Requires Linux procfs descriptors.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-hidden-pin-");
        try
        {
            var path = Path.Combine(root.FullName, HiddenFile);
            await File.WriteAllTextAsync(path, Listed);
            var replacementResult = -1;
            var names = ReadPolicy(root.FullName, out var refresh, static () => true, hooks: new()
            {
                BeforeReopen = () =>
                {
                    File.Delete(path);
                    replacementResult = ReplaceWithSpecialFile(path, fifo);
                },
            });
            await Assert.That(replacementResult).IsEqualTo(0);
            await Assert.That(names?.Contains(Listed) == true).IsTrue();
            await Assert.That(refresh).IsTrue();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>When procfs is unavailable, a direct open remains functional and rechecks the opened type.</summary>
    /// <param name="replace">Whether the policy is replaced with a FIFO.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FallsBackWhenProcIsUnavailable(bool replace)
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(RequiresLinuxDescriptors);
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-hidden-no-proc-");
        try
        {
            var path = Path.Combine(root.FullName, HiddenFile);
            await File.WriteAllTextAsync(path, Listed);
            var replacementResult = 0;
            var names = ReadPolicy(root.FullName, out var refresh, static () => true, hooks: new()
            {
                BeforeReopen = () => replacementResult = ReplaceWithFifoIfRequested(path, replace),
                ProcAvailable = static () => false,
            });
            await Assert.That(replacementResult).IsEqualTo(0);
            await Assert.That(names?.Contains(Listed) == true).IsEqualTo(!replace);
            await Assert.That(refresh).IsTrue();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>The pathname fallback must not read a different regular file after classification.</summary>
    /// <param name="statx">Whether statx is available.</param>
    /// <param name="replace">Whether another regular policy replaces the pinned file.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, false)]
    [Arguments(true, true)]
    [Arguments(false, false)]
    [Arguments(false, true)]
    public async Task FallbackChecksRegularFileIdentity(bool statx, bool replace)
    {
        if (!OperatingSystem.IsLinux() || RuntimeInformation.ProcessArchitecture is not (Architecture.X64 or Architecture.Arm64))
        {
            Skip.Test("Requires the supported Linux metadata ABI.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-hidden-identity-");
        try
        {
            var path = Path.Combine(root.FullName, HiddenFile);
            await File.WriteAllTextAsync(path, Listed);
            var names = ReadPolicy(root.FullName, out var refresh, () => statx, hooks: new()
            {
                ProcAvailable = static () => false,
                BeforeReadableOpen = () =>
                {
                    if (!replace)
                    {
                        return;
                    }

                    File.Delete(path);
                    File.WriteAllText(path, "replacement");
                },
            });
            await Assert.That(names?.Contains(Listed) == true).IsEqualTo(!replace);
            await Assert.That(names?.Contains("replacement") == true).IsFalse();
            await Assert.That(refresh).IsTrue();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>A failed procfs reopen does not retry the pathname, even if it now names a readable file.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DoesNotFallBackWhenPinnedReopenFails()
    {
        if (!OperatingSystem.IsLinux() || !Directory.Exists("/proc/self/fd"))
        {
            Skip.Test("Requires Linux procfs descriptors.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-hidden-reopen-fail-");
        try
        {
            await File.WriteAllTextAsync(Path.Combine(root.FullName, HiddenFile), Listed);
            var attempted = false;
            var names = ReadPolicy(root.FullName, out var refresh, static () => true, hooks: new()
            {
                ReopenPinned = () =>
                {
                    attempted = true;
                    return -1;
                },
            });
            await Assert.That(attempted).IsTrue();
            await Assert.That(names).IsNull();
            await Assert.That(refresh).IsTrue();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>Creates the selected special-file replacement.</summary>
    /// <param name="path">The policy path.</param>
    /// <param name="fifo">Whether to create a FIFO.</param>
    /// <returns>The native result.</returns>
    private static int ReplaceWithSpecialFile(string path, bool fifo)
    {
        if (fifo)
        {
            return NativeMethods.MakeFifo(path, 0x180);
        }

        _ = File.CreateSymbolicLink(path, "/dev/zero");
        return 0;
    }

    /// <summary>Optionally replaces a policy with a FIFO.</summary>
    /// <param name="path">The policy path.</param>
    /// <param name="replace">Whether to replace the policy.</param>
    /// <returns>The native result.</returns>
    private static int ReplaceWithFifoIfRequested(string path, bool replace)
    {
        if (!replace)
        {
            return 0;
        }

        File.Delete(path);
        return NativeMethods.MakeFifo(path, 0x180);
    }

    /// <summary>Retains the parent descriptor for the duration of the policy read.</summary>
    /// <param name="path">The parent directory path.</param>
    /// <param name="refresh">Whether periodic refresh is required.</param>
    /// <param name="available">The metadata availability callback.</param>
    /// <param name="beforeOpen">An optional replacement callback.</param>
    /// <param name="hooks">Optional reopening hooks.</param>
    /// <returns>The policy names.</returns>
    private static HashSet<string>? ReadPolicy(string path, out bool refresh, Func<bool> available, Action? beforeOpen = null, GtkHiddenFile.TestHooks? hooks = null)
    {
        const int CurrentWorkingDirectory = -100;
        var descriptor = NativeMethods.OpenAt(CurrentWorkingDirectory, path, GtkHiddenFile.DirectoryFlag | 0x80000);
        if (descriptor < 0)
        {
            throw new IOException("Could not open test directory.");
        }

        try
        {
            return GtkHiddenFile.ReadForTesting(descriptor, out refresh, available, beforeOpen, hooks);
        }
        finally
        {
            _ = NativeMethods.Close(descriptor);
        }
    }

    /// <summary>Native Linux test fixture operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Opens a directory descriptor.</summary>
        /// <param name="parent">The parent descriptor.</param>
        /// <param name="path">The path.</param>
        /// <param name="flags">The open flags.</param>
        /// <returns>The descriptor or minus one.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "openat", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial int OpenAt(int parent, string path, int flags);

        /// <summary>Creates a FIFO without a writer.</summary>
        /// <param name="path">The FIFO path.</param>
        /// <param name="mode">The file permissions.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "mkfifo", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial int MakeFifo(string path, uint mode);

        /// <summary>Closes an owned descriptor.</summary>
        /// <param name="descriptor">The descriptor.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "close")]
        internal static partial int Close(int descriptor);
    }
}

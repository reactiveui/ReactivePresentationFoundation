// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks the Linux directory identity used by the GTK tree.</summary>
public sealed class GtkFolderIdentityTests
{
    /// <summary>The statx buffer size.</summary>
    private const int StatxSize = 256;

    /// <summary>The mode offset.</summary>
    private const int ModeOffset = 28;

    /// <summary>The inode offset.</summary>
    private const int InodeOffset = 32;

    /// <summary>The device major offset.</summary>
    private const int DeviceMajorOffset = 136;

    /// <summary>The device minor offset.</summary>
    private const int DeviceMinorOffset = 140;

    /// <summary>The successful identity status.</summary>
    private const string AvailableStatus = "Available";

    /// <summary>The unsupported identity status.</summary>
    private const string UnsupportedStatus = "Unsupported";

    /// <summary>The temporarily unavailable identity status.</summary>
    private const string UnavailableStatus = "Unavailable";

    /// <summary>Linux statx uses a fixed 256-byte ABI and the expected field offsets.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StatxBufferMatchesLinuxAbi()
    {
        var buffer = IdentityType().GetNestedType("StatxBuffer", BindingFlags.NonPublic)!;
        await Assert.That(Marshal.SizeOf(buffer)).IsEqualTo(StatxSize);
        await Assert.That(Marshal.OffsetOf(buffer, "_mask").ToInt32()).IsEqualTo(0);
        await Assert.That(Marshal.OffsetOf(buffer, "_mode").ToInt32()).IsEqualTo(ModeOffset);
        await Assert.That(Marshal.OffsetOf(buffer, "_inode").ToInt32()).IsEqualTo(InodeOffset);
        await Assert.That(Marshal.OffsetOf(buffer, "_deviceMajor").ToInt32()).IsEqualTo(DeviceMajorOffset);
        await Assert.That(Marshal.OffsetOf(buffer, "_deviceMinor").ToInt32()).IsEqualTo(DeviceMinorOffset);
    }

    /// <summary>A link identifies its target, and replacing either target or directory changes identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LinuxIdentityFollowsLinksAndDetectsReplacements()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Requires Linux statx and symbolic links.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-folder-identity-");
        try
        {
            var target = Directory.CreateDirectory(Path.Combine(root.FullName, "target 日本語")).FullName;
            var other = Directory.CreateDirectory(Path.Combine(root.FullName, "other")).FullName;
            var link = Path.Combine(root.FullName, "link");
            _ = Directory.CreateSymbolicLink(link, target);
            var first = Get(target);
            var linked = Get(link);
            var distinct = Get(other);
            if (first.Status == UnsupportedStatus)
            {
                Skip.Test("The filesystem or runtime does not provide statx identity.");
                return;
            }

            await Assert.That(first.Status).IsEqualTo(AvailableStatus);
            await Assert.That(linked.Status).IsEqualTo(AvailableStatus);
            await Assert.That(distinct.Status).IsEqualTo(AvailableStatus);
            await Assert.That(linked.Identity).IsEqualTo(first.Identity);
            await Assert.That(distinct.Identity).IsNotEqualTo(first.Identity);

            Directory.Move(target, Path.Combine(root.FullName, "old-target"));
            _ = Directory.CreateDirectory(target);
            var replacement = Get(target);
            var linkedReplacement = Get(link);
            await Assert.That(replacement.Status).IsEqualTo(AvailableStatus);
            await Assert.That(replacement.Identity).IsNotEqualTo(first.Identity);
            await Assert.That(linkedReplacement.Identity).IsEqualTo(replacement.Identity);

            Directory.Delete(link);
            _ = Directory.CreateSymbolicLink(link, other);
            var redirected = Get(link);
            await Assert.That(redirected.Status).IsEqualTo(AvailableStatus);
            await Assert.That(redirected.Identity).IsEqualTo(distinct.Identity);
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>Missing paths, dangling links and files are unavailable, while other platforms are unsupported.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingAndNonDirectoryPathsAreNotIdentities()
    {
        var root = Directory.CreateTempSubdirectory("rpf-folder-identity-status-");
        try
        {
            var missing = Path.Combine(root.FullName, "missing");
            var file = Path.Combine(root.FullName, "file");
            await File.WriteAllTextAsync(file, string.Empty);
            await Assert.That(IsUnavailableOrUnsupported(Get(missing).Status)).IsTrue();
            await Assert.That(IsUnavailableOrUnsupported(Get(file).Status)).IsTrue();
            if (OperatingSystem.IsLinux())
            {
                var link = Path.Combine(root.FullName, "dangling");
                _ = Directory.CreateSymbolicLink(link, missing);
                await Assert.That(IsUnavailableOrUnsupported(Get(link).Status)).IsTrue();
            }
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>Confirms a deliberately blocked statx call activates the unsupported path.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BlockedStatxIsUnsupported()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_STATX_BLOCKED_TEST") != "1")
        {
            Skip.Test("Requires the isolated statx-denial test environment.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-blocked-statx-");
        try
        {
            await Assert.That(Get(root.FullName).Status).IsEqualTo(UnsupportedStatus);
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>Invalid managed paths cannot be silently converted to a different native path.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectsMalformedPaths()
    {
        var invalidUnicode = CatchInvocation("bad-\uD800");
        var embeddedNull = CatchInvocation("bad\0path");
        await Assert.That(invalidUnicode.InnerException is IOException).IsTrue();
        await Assert.That(embeddedNull.InnerException is ArgumentException).IsTrue();
    }

    /// <summary>Checks an unusable path without assuming statx is supported.</summary>
    /// <param name="status">The lookup status.</param>
    /// <returns>Whether the path was not reported as an available directory.</returns>
    private static bool IsUnavailableOrUnsupported(string status) => status == UnsupportedStatus || (OperatingSystem.IsLinux() && status == UnavailableStatus);

    /// <summary>Locates the internal identity helper.</summary>
    /// <returns>The helper type.</returns>
    private static Type IdentityType() => typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.GtkFolderIdentity", throwOnError: true)!;

    /// <summary>Gets the exception thrown by an invalid lookup through reflection.</summary>
    /// <param name="path">The malformed path.</param>
    /// <returns>The invocation exception.</returns>
    private static TargetInvocationException CatchInvocation(string path)
    {
        try
        {
            _ = Get(path);
        }
        catch (TargetInvocationException exception)
        {
            return exception;
        }

        throw new InvalidOperationException("The invalid path was accepted.");
    }

    /// <summary>Invokes the internal identity lookup.</summary>
    /// <param name="path">The folder path.</param>
    /// <returns>The status name and boxed identity.</returns>
    private static (string Status, object? Identity) Get(string path)
    {
        var method = IdentityType().GetMethod(nameof(Get), BindingFlags.NonPublic | BindingFlags.Static)!;
        object?[] arguments = [path, null];
        var status = method.Invoke(null, arguments)!;
        return (status.ToString()!, arguments[1]);
    }
}

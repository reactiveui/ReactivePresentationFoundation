// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.IO;
using Microsoft.Win32;

namespace RPF.Platform.Tests;

/// <summary>Checks filesystem changes during detached folder acceptance.</summary>
[NotInParallel]
public sealed class FolderDialogAcceptanceRaceTests
{
    /// <summary>A selected path used by injected resolver tests.</summary>
    private const string Selected = "selected";

    /// <summary>The cancellation sample immediately after link metadata is read.</summary>
    private const int BeforeRealPath = 2;

    /// <summary>Bounds completion of detached filesystem work.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>A directory made inaccessible during Unix link resolution invalidates the whole selection.</summary>
    /// <param name="errorCode">The native Unix resolution error.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(13)]
    [Arguments(20)]
    public async Task MissingDirectoryDuringLinkResolutionInvalidatesSelection(int errorCode)
    {
        using var probe = new FolderDialogAcceptanceProbe(
            static _ => (true, ["first", "second"]),
            true,
            (names, _, _) =>
            {
                names[0] = "resolved-first";
                throw new IOException("Directory changed during realpath.", new Win32Exception(errorCode));
            });
        var valid = true;
        string[] names = [];
        await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out valid, out names), Timeout)).IsTrue();
        await Assert.That(valid).IsFalse();
        await Assert.That(names.Length).IsEqualTo(0);
    }

    /// <summary>Native symbolic-link loop errors are interpreted using the host's errno values.</summary>
    /// <param name="error">The native error code.</param>
    /// <param name="macOS">Whether to use macOS errno values.</param>
    /// <param name="expected">Whether the error rejects a selection.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(40, false, true)]
    [Arguments(62, false, false)]
    [Arguments(40, true, false)]
    [Arguments(62, true, true)]
    [Arguments(36, false, true)]
    [Arguments(63, false, false)]
    [Arguments(36, true, false)]
    [Arguments(63, true, true)]
    [Arguments(5, true, false)]
    public async Task LinkLoopErrorMatchesPlatform(int error, bool macOS, bool expected)
        => await Assert.That(FolderDialogAcceptanceProbe.IsUnavailableLinkError(error, macOS)).IsEqualTo(expected);

    /// <summary>A direct permission error while resolving a selected link rejects the selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LinkAccessDeniedInvalidatesSelection()
    {
        using var probe = new FolderDialogAcceptanceProbe(
            static _ => (true, [Selected]),
            true,
            static (_, _, _) => throw new UnauthorizedAccessException());
        var valid = true;
        string[] names = [];
        await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out valid, out names), Timeout)).IsTrue();
        await Assert.That(valid).IsFalse();
        await Assert.That(names).IsEmpty();
    }

    /// <summary>An overlong resolved path invalidates the selected link.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LinkPathTooLongInvalidatesSelection()
    {
        using var probe = new FolderDialogAcceptanceProbe(static _ => (true, [Selected]), true, static (_, _, _) => throw new PathTooLongException());
        var valid = true;
        string[] names = [];
        await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out valid, out names), Timeout)).IsTrue();
        await Assert.That(valid).IsFalse();
        await Assert.That(names).IsEmpty();
    }

    /// <summary>A selected link whose replacement target is overlong invalidates the selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OverlongLinkTargetDuringResolutionInvalidatesSelection()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("This scenario requires Linux filename limits.");
            return;
        }

        const int OverlongComponentLength = 256;
        var root = Directory.CreateTempSubdirectory("rpf-cocoa-link-long-");
        try
        {
            var target = Directory.CreateDirectory(Path.Combine(root.FullName, "valid-target")).FullName;
            var link = Path.Combine(root.FullName, "link");
            var overlong = Path.Combine(root.FullName, new('x', OverlongComponentLength));
            _ = Directory.CreateSymbolicLink(link, target);
            using var probe = new FolderDialogAcceptanceProbe(
                _ => (true, [link]),
                true,
                (names, _, _) =>
                {
                    File.Delete(link);
                    _ = Directory.CreateSymbolicLink(link, overlong);
                    names[0] = UnixFileSystemPath.ResolveDirectoryLink(link);
                });
            var valid = true;
            string[] names = [];
            await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out valid, out names), Timeout)).IsTrue();
            await Assert.That(valid).IsFalse();
            await Assert.That(names).IsEmpty();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A permission error outside link dereferencing remains visible to the caller.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AccessDeniedWithoutDereferencePropagates()
    {
        var expected = new UnauthorizedAccessException();
        using var probe = new FolderDialogAcceptanceProbe(
            static _ => (true, [Selected]),
            false,
            (_, _, _) => throw expected);
        Exception? observed = null;
        var completed = SpinWait.SpinUntil(
            () =>
            {
                try
                {
                    return probe.TryTake(out _, out _);
                }
                catch (UnauthorizedAccessException exception)
                {
                    observed = exception;
                    return true;
                }
            },
            Timeout);
        await Assert.That(completed).IsTrue();
        await Assert.That(observed).IsSameReferenceAs(expected);
    }

    /// <summary>A real link target that becomes cyclic during resolution rejects the selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CyclicLinkTargetDuringResolutionInvalidatesSelection()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Exercises Unix symbolic-link resolution.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-cocoa-link-cycle-");
        try
        {
            var target = Directory.CreateDirectory(Path.Combine(root.FullName, "cycle-target")).FullName;
            var link = Path.Combine(root.FullName, "link");
            _ = Directory.CreateSymbolicLink(link, target);
            using var probe = new FolderDialogAcceptanceProbe(
                _ => (true, [link]),
                true,
                (names, _, _) =>
                {
                    Directory.Delete(target);
                    _ = Directory.CreateSymbolicLink(target, target);
                    names[0] = UnixFileSystemPath.ResolveDirectoryLink(link);
                });
            var valid = true;
            string[] names = [];
            await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out valid, out names), Timeout)).IsTrue();
            await Assert.That(valid).IsFalse();
            await Assert.That(names).IsEmpty();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Real Unix link resolution rejects a target removed after link metadata was read.</summary>
    /// <param name="replaceParent">Whether a directory parent becomes a regular file.</param>
    /// <param name="expectedError">The expected native realpath error code.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 2)]
    [Arguments(true, 20)]
    public async Task NativeLinkTargetChangeInvalidatesSelection(bool replaceParent, int expectedError)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Exercises Unix realpath error codes.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-acceptance-link-race-");
        try
        {
            var parent = Directory.CreateDirectory(Path.Combine(root.FullName, "parent"));
            var target = Directory.CreateDirectory(Path.Combine(parent.FullName, "target"));
            var link = Path.Combine(root.FullName, "link");
            _ = Directory.CreateSymbolicLink(link, target.FullName);
            var checks = 0;
            int? observedError = null;
            using var probe = new FolderDialogAcceptanceProbe(
                _ => (true, [link]),
                true,
                (names, _, _) =>
                {
                    try
                    {
                        names[0] = UnixFileSystemPath.ResolveDirectoryLinkCancellable(link, () => InvalidateBeforeRealpath(parent, replaceParent, ref checks));
                    }
                    catch (IOException exception) when (exception.InnerException is Win32Exception native)
                    {
                        observedError = native.NativeErrorCode;
                        throw;
                    }
                });
            var valid = true;
            string[] names = [];
            await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out valid, out names), Timeout)).IsTrue();
            await Assert.That(checks).IsEqualTo(BeforeRealPath + 1);
            await Assert.That(observedError).IsEqualTo(expectedError);
            await Assert.That(valid).IsFalse();
            await Assert.That(names.Length).IsEqualTo(0);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A resolved directory that disappears before publication cannot be accepted.</summary>
    /// <param name="multiple">Whether another existing folder precedes the disappearing target.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DisappearingResolvedDirectoryInvalidatesSelection(bool multiple)
    {
        var root = Directory.CreateTempSubdirectory("rpf-acceptance-race-");
        try
        {
            var target = Directory.CreateDirectory(Path.Combine(root.FullName, "target"));
            using var probe = new FolderDialogAcceptanceProbe(
                _ => (true, multiple ? [root.FullName, target.FullName] : [target.FullName]),
                true,
                (_, _, _) => target.Delete());
            var valid = true;
            string[] names = [];
            await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out valid, out names), Timeout)).IsTrue();
            await Assert.That(valid).IsFalse();
            await Assert.That(names.Length).IsEqualTo(0);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>An existing resolved target is published with its complete selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExistingResolvedDirectoryRemainsValid()
    {
        var root = Directory.CreateTempSubdirectory("rpf-acceptance-existing-");
        try
        {
            using var probe = new FolderDialogAcceptanceProbe(_ => (true, [root.FullName]), true);
            var valid = false;
            string[] names = [];
            await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out valid, out names), Timeout)).IsTrue();
            await Assert.That(valid).IsTrue();
            await Assert.That(names.Length).IsEqualTo(1);
            await Assert.That(names[0]).IsEqualTo(root.FullName);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>An unrelated link-resolution failure retains its original exception.</summary>
    /// <param name="errorCode">The optional inner native error code.</param>
    /// <param name="dereference">Whether link dereferencing was requested.</param>
    /// <param name="captureFailure">Whether the failure occurs before link resolution.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, true, false)]
    [Arguments(5, true, false)]
    [Arguments(2, false, false)]
    [Arguments(20, false, false)]
    [Arguments(2, true, true)]
    [Arguments(20, true, true)]
    public async Task LinkResolutionFailurePropagates(int errorCode, bool dereference, bool captureFailure)
    {
        var expected = new IOException("link metadata failed", errorCode == 0 ? null : new Win32Exception(errorCode));
        using var probe = new FolderDialogAcceptanceProbe(
            _ => captureFailure ? throw expected : (true, [Selected]),
            dereference,
            (_, _, _) => throw expected);
        Exception? observed = null;
        var completed = SpinWait.SpinUntil(
            () =>
            {
                try
                {
                    return probe.TryTake(out _, out _);
                }
                catch (IOException exception)
                {
                    observed = exception;
                    return true;
                }
            },
            Timeout);
        await Assert.That(completed).IsTrue();
        await Assert.That(observed).IsSameReferenceAs(expected);
    }

    /// <summary>Changes the selected link target between production metadata lookup and realpath.</summary>
    /// <param name="parent">The target's parent directory.</param>
    /// <param name="replaceParent">Whether to replace the removed parent with a regular file.</param>
    /// <param name="checks">The number of cancellation samples.</param>
    /// <returns>False so production resolution continues into the changed filesystem.</returns>
    private static bool InvalidateBeforeRealpath(DirectoryInfo parent, bool replaceParent, ref int checks)
    {
        checks++;
        if (checks != BeforeRealPath)
        {
            return false;
        }

        parent.Delete(recursive: true);
        if (!replaceParent)
        {
            return false;
        }

        File.WriteAllText(parent.FullName, "replacement");
        return false;
    }
}

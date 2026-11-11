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
    /// <summary>The cancellation sample immediately after link metadata is read.</summary>
    private const int BeforeRealPath = 2;

    /// <summary>Bounds completion of detached filesystem work.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>A directory removed or replaced during Unix link resolution invalidates the whole selection.</summary>
    /// <param name="errorCode">The native Unix resolution error.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(2)]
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
            await Assert.That(checks).IsEqualTo(BeforeRealPath);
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
    [Arguments(13, true, false)]
    [Arguments(2, false, false)]
    [Arguments(20, false, false)]
    [Arguments(2, true, true)]
    [Arguments(20, true, true)]
    public async Task LinkResolutionFailurePropagates(int errorCode, bool dereference, bool captureFailure)
    {
        var expected = new IOException("link metadata failed", errorCode == 0 ? null : new Win32Exception(errorCode));
        using var probe = new FolderDialogAcceptanceProbe(
            _ => captureFailure ? throw expected : (true, ["selected"]),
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

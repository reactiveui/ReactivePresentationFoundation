// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks explicit file-dialog shortcut semantics without GTK state.</summary>
public sealed class GtkFileCustomPlacesProbeTests
{
    /// <summary>The relative child-directory fixture name.</summary>
    private const string ChildName = "child";

    /// <summary>The bounded worker wait.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>File mode retains complete literal and known-folder paths; folder mode keeps its prefix behavior.</summary>
    /// <param name="fileDialog">Whether to select file-dialog semantics.</param>
    /// <param name="knownFolder">Whether the resolver supplies the path.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ModeControlsEmbeddedNullPrefix(bool fileDialog, bool knownFolder)
    {
        const string PathText = "place\0suffix";
        string? observed = null;
        using var probe = new GtkFolderCustomPlacesProbe(
            [knownFolder ? FileDialogCustomPlaces.Documents : new FileDialogCustomPlace(PathText)],
            knownFolder ? static (_, _) => PathText : null,
            candidate =>
            {
                observed = candidate;
                return true;
            },
            fileDialog: fileDialog ? new() : null);
        var expected = fileDialog ? PathText : "place";
        await Assert.That((await TakeAsync(probe)).SequenceEqual([expected])).IsTrue();
        await Assert.That(observed).IsEqualTo(expected);
    }

    /// <summary>A file shortcut containing NUL cannot silently become an existing prefix directory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FileModeRejectsNullTerminatedExistingDirectory()
    {
        var root = Directory.CreateTempSubdirectory("rpf-file-places-nul-");
        try
        {
            using var probe = new GtkFolderCustomPlacesProbe(
                [new FileDialogCustomPlace($"{root.FullName}\0suffix"), new FileDialogCustomPlace(root.FullName)],
                fileDialog: new());
            await Assert.That((await TakeAsync(probe)).SequenceEqual([root.FullName])).IsTrue();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>File mode validates malformed text after NUL before consulting the filesystem.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FileModeValidatesCompletePath()
    {
        var reads = 0;
        using var probe = new GtkFolderCustomPlacesProbe(
            [new FileDialogCustomPlace("place\0\ud800")],
            directoryExists: candidate =>
            {
                _ = Interlocked.Increment(ref reads);
                return true;
            },
            fileDialog: new());
        await Assert.That(await TakeFailureAsync(probe)).IsTypeOf<IOException>();
        await Assert.That(reads).IsEqualTo(0);
        await Assert.That(probe.TryTake(out _)).IsFalse();
    }

    /// <summary>File-mode relative paths use the earlier supplied directory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FileModeUsesCapturedDirectory()
    {
        var root = Directory.CreateTempSubdirectory("rpf-file-places-cwd-");
        try
        {
            var child = Directory.CreateDirectory(Path.Combine(root.FullName, ChildName)).FullName;
            using var probe = new GtkFolderCustomPlacesProbe(
                [new FileDialogCustomPlace(ChildName), new FileDialogCustomPlace("missing"), new FileDialogCustomPlace(ChildName)],
                useCapturedDirectory: true,
                capturedDirectory: root.FullName,
                fileDialog: new());
            await Assert.That((await TakeAsync(probe)).SequenceEqual([child, child])).IsTrue();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A startup directory failure affects only a visited nonempty relative file shortcut.</summary>
    /// <param name="relative">Whether a relative path needs the failed capture.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FileModeDefersCapturedDirectoryFailure(bool relative)
    {
        var root = Directory.CreateTempSubdirectory("rpf-file-places-error-");
        var expected = new IOException("The process directory is unavailable.");
        try
        {
            using var probe = new GtkFolderCustomPlacesProbe(
                [new FileDialogCustomPlace(string.Empty), new FileDialogCustomPlace(relative ? ChildName : root.FullName)],
                useCapturedDirectory: true,
                fileDialog: new(ExceptionDispatchInfo.Capture(expected)));
            if (relative)
            {
                await Assert.That(await TakeFailureAsync(probe)).IsSameReferenceAs(expected);
                await Assert.That(probe.TryTake(out _)).IsFalse();
            }
            else
            {
                await Assert.That((await TakeAsync(probe)).SequenceEqual([root.FullName])).IsTrue();
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Closing during file-path resolution abandons later filesystem and descriptor work.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FileModeDisposalStopsBlockedResolution()
    {
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var finished = new ManualResetEventSlim();
        var resolutions = 0;
        var reads = 0;
        using var probe = new GtkFolderCustomPlacesProbe(
            [new FileDialogCustomPlace("first"), new FileDialogCustomPlace("later")],
            (knownFolder, path) =>
            {
                _ = Interlocked.Increment(ref resolutions);
                started.Set();
                try
                {
                    _ = release.Wait(Timeout);
                    return path;
                }
                finally
                {
                    finished.Set();
                }
            },
            candidate =>
            {
                _ = Interlocked.Increment(ref reads);
                return true;
            },
            fileDialog: new());
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            await Task.Run(probe.Dispose).WaitAsync(Timeout);
            release.Set();
            await Assert.That(finished.Wait(Timeout)).IsTrue();
            await Assert.That(probe.TryTake(out _)).IsFalse();
            await Assert.That(resolutions).IsEqualTo(1);
            await Assert.That(reads).IsEqualTo(0);
        }
        finally
        {
            release.Set();
            _ = finished.Wait(Timeout);
        }
    }

    /// <summary>Consumes a completed worker result.</summary>
    /// <param name="probe">The pending probe.</param>
    /// <returns>The resolved paths.</returns>
    private static async Task<string[]> TakeAsync(GtkFolderCustomPlacesProbe probe)
    {
        string[] result = [];
        await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out result), Timeout)).IsTrue();
        return result;
    }

    /// <summary>Consumes a deferred worker failure.</summary>
    /// <param name="probe">The pending probe.</param>
    /// <returns>The original failure.</returns>
    private static async Task<Exception?> TakeFailureAsync(GtkFolderCustomPlacesProbe probe)
    {
        Exception? failure = null;
        await Assert.That(SpinWait.SpinUntil(
            () =>
            {
                try
                {
                    return probe.TryTake(out _);
                }
                catch (Exception exception)
                {
                    failure = exception;
                    return true;
                }
            },
            Timeout)).IsTrue();
        return failure;
    }
}

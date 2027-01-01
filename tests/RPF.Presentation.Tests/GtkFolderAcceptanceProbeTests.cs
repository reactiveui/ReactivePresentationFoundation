// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks asynchronous GTK folder selection validation without native objects.</summary>
[NotInParallel]
public sealed class GtkFolderAcceptanceProbeTests
{
    /// <summary>The first selected path.</summary>
    private const string FirstPath = "first";

    /// <summary>A path that does not exist.</summary>
    private const string MissingPath = "missing";

    /// <summary>The maximum time to wait for background work.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Default folder selection removes trailing separators and keeps the filesystem root intact.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AcceptedDirectoryOmitsTrailingSeparatorsExceptAtRoot()
    {
        var directory = Directory.CreateTempSubdirectory("rpf-accept-separators-");
        try
        {
            var root = Path.GetPathRoot(directory.FullName)!;
            var entered = directory.FullName + Path.DirectorySeparatorChar + Path.DirectorySeparatorChar;
            using var probe = new GtkFolderAcceptanceProbe([entered, root], dereferenceLinks: true);
            var selected = await TakeAsync(probe);
            await Assert.That(selected.SequenceEqual([directory.FullName, root], StringComparer.Ordinal)).IsTrue();
        }
        finally
        {
            directory.Delete();
        }
    }

    /// <summary>Cancellation during any lookup discards both found and missing results.</summary>
    /// <param name="text">The entered name or names.</param>
    /// <param name="cancelAt">The lookup that observes cancellation.</param>
    /// <param name="found">Whether that lookup finds a path.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("first", 1, true)]
    [Arguments("first", 1, false)]
    [Arguments("\"first\" \"second\"", 1, true)]
    [Arguments("\"first\" \"second\"", 1, false)]
    [Arguments("\"first\" \"second\"", 2, true)]
    [Arguments("\"first\" \"second\"", 2, false)]
    public async Task TypedPathLookupDiscardsResultAfterCancellation(string text, int cancelAt, bool found)
    {
        var cancelled = false;
        var calls = 0;
        string? Resolve(string name, string? folder, Func<bool> check)
        {
            _ = folder;
            _ = check;
            calls++;
            if (calls == cancelAt)
            {
                cancelled = true;
                return found ? name : null;
            }

            return name;
        }

        await Assert.That(() => GtkFolderEntryResolver.ResolveCore(text, Path.GetTempPath(), true, () => cancelled, Resolve))
            .Throws<OperationCanceledException>();
        await Assert.That(calls).IsEqualTo(cancelAt);
    }

    /// <summary>Disposal during a typed-name lookup prevents later names from starting filesystem work.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposalDuringTypedPathLookupSkipsRemainingNames()
    {
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var observedCancellation = new ManualResetEventSlim();
        var calls = 0;
        string? ResolvePath(string name, string? folder, Func<bool> cancelled)
        {
            _ = folder;
            _ = cancelled;
            _ = Interlocked.Increment(ref calls);
            started.Set();
            _ = release.Wait(Timeout);
            return name;
        }

        List<string> Capture(Func<bool> cancelled)
        {
            bool IsCancelled()
            {
                var closed = cancelled();
                if (closed)
                {
                    observedCancellation.Set();
                }

                return closed;
            }

            return GtkFolderEntryResolver.ResolveCore("\"first\" \"second\"", Path.GetTempPath(), true, IsCancelled, ResolvePath);
        }

        using var probe = new GtkFolderAcceptanceProbe(Capture, false);
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            probe.Dispose();
            release.Set();
            await Assert.That(observedCancellation.Wait(Timeout)).IsTrue();
            await Assert.That(Volatile.Read(ref calls)).IsEqualTo(1);
            await Assert.That(probe.TryTake(out _)).IsFalse();
        }
        finally
        {
            release.Set();
        }
    }

    /// <summary>Cancellation between Unix parent lookups prevents the second native resolution.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParentTraversalChecksCancellationBetweenNativeLookups()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Unix parent traversal requires a Unix filesystem.");
            return;
        }

        const int secondCheck = 2;
        var checks = 0;
        bool IsCancelled()
        {
            checks++;
            return checks == secondCheck;
        }

        await Assert.That(() => UnixFileSystemPath.ResolveEntryCancellable("../child", Path.GetTempPath(), IsCancelled))
            .Throws<OperationCanceledException>();
        await Assert.That(checks).IsEqualTo(secondCheck);
    }

    /// <summary>Abandonment during either native parent lookup discards both found and missing results.</summary>
    /// <param name="cancelLookup">The native lookup that observes cancellation.</param>
    /// <param name="found">Whether that lookup reports a path.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(1, false)]
    [Arguments(1, true)]
    [Arguments(2, false)]
    [Arguments(2, true)]
    public async Task ParentTraversalDiscardsResultsAfterCancellation(int cancelLookup, bool found)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Unix parent traversal requires a Unix filesystem.");
            return;
        }

        var cancelled = false;
        var lookups = 0;
        string? Resolve(string path)
        {
            lookups++;
            if (lookups == cancelLookup)
            {
                cancelled = true;
                return found ? path : null;
            }

            return path;
        }

        await Assert.That(() => UnixFileSystemPath.ResolveEntryCore("../child", Path.GetTempPath(), () => cancelled, Resolve))
            .Throws<OperationCanceledException>();
        await Assert.That(lookups).IsEqualTo(cancelLookup);
    }

    /// <summary>Cancellation between link-resolution stages prevents further filesystem work.</summary>
    /// <param name="cancelAt">The stage at which the operation is abandoned.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    public async Task LinkResolutionChecksCancellationBetweenNativeLookups(int cancelAt)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("The test creates a Unix directory symbolic link.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-accept-link-");
        try
        {
            var target = Directory.CreateDirectory(Path.Combine(root.FullName, "target")).FullName;
            var link = Path.Combine(root.FullName, "link");
            _ = Directory.CreateSymbolicLink(link, target);
            var checks = 0;
            bool IsCancelled()
            {
                checks++;
                return checks == cancelAt;
            }

            await Assert.That(() => UnixFileSystemPath.ResolveDirectoryLinkCancellable(link, IsCancelled)).Throws<OperationCanceledException>();
            await Assert.That(checks).IsEqualTo(cancelAt);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Cancellation during a final link lookup discards both results and errors.</summary>
    /// <param name="scenario">The kind of lookup being cancelled.</param>
    /// <param name="cancelAt">The cancellation sample immediately after the lookup.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("directory", 2)]
    [Arguments("missing-target", 3)]
    [Arguments("resolved-target", 6)]
    public async Task LinkResolutionChecksCancellationAfterFinalLookup(string scenario, int cancelAt)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("The test uses Unix symbolic-link resolution.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-accept-final-link-");
        try
        {
            var target = Path.Combine(root.FullName, "folder-target");
            if (scenario != "missing-target")
            {
                _ = Directory.CreateDirectory(target);
            }

            var path = target;
            if (scenario != "directory")
            {
                path = Path.Combine(root.FullName, "link");
                _ = Directory.CreateSymbolicLink(path, target);
            }

            var checks = 0;
            bool IsCancelled()
            {
                checks++;
                return checks == cancelAt;
            }

            await Assert.That(() => UnixFileSystemPath.ResolveDirectoryLinkCancellable(path, IsCancelled)).Throws<OperationCanceledException>();
            await Assert.That(checks).IsEqualTo(cancelAt);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Paths are checked in order and links are resolved only when requested.</summary>
    /// <param name="dereference">Whether the resolver is enabled.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ValidSelectionPreservesOrderAndOptionallyResolvesLinks(bool dereference)
    {
        var calls = new List<string>();
        using var probe = new GtkFolderAcceptanceProbe(
            [FirstPath, "second"],
            dereference,
            path =>
            {
                calls.Add($"exists:{path}");
                return true;
            },
            path =>
            {
                calls.Add($"resolve:{path}");
                return $"{path}-target";
            });

        var result = await TakeAsync(probe);
        await Assert.That(result.SequenceEqual(dereference ? new[] { "first-target", "second-target" } : ["first", "second"])).IsTrue();
        await Assert.That(calls.SequenceEqual(
            dereference ? new[] { "exists:first", "exists:second", "resolve:first", "resolve:second", "exists:first-target", "exists:second-target" } : ["exists:first", "exists:second"])).IsTrue();
        await Assert.That(probe.TryTake(out _)).IsFalse();
    }

    /// <summary>A missing directory rejects the entire selection without processing later paths.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingDirectoryRejectsWholeSelection()
    {
        var checkedPaths = new List<string>();
        var resolvedPaths = new List<string>();
        using var probe = new GtkFolderAcceptanceProbe(
            [FirstPath, MissingPath, "later"],
            true,
            path =>
            {
                checkedPaths.Add(path);
                return path != MissingPath;
            },
            path =>
            {
                resolvedPaths.Add(path);
                return path;
            });

        await Assert.That(await TakeAsync(probe)).IsEmpty();
        await Assert.That(checkedPaths.SequenceEqual([FirstPath, MissingPath])).IsTrue();
        await Assert.That(resolvedPaths).IsEmpty();
    }

    /// <summary>An existing folder can be selected even when its contents cannot be opened.</summary>
    /// <param name="dereference">Whether link resolution is enabled.</param>
    /// <param name="symbolicLink">Whether the inaccessible directory is selected through a link.</param>
    /// <param name="multiple">Whether an accessible folder precedes the inaccessible one.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(false, false, true)]
    [Arguments(false, true, false)]
    [Arguments(false, true, true)]
    [Arguments(true, false, false)]
    [Arguments(true, false, true)]
    [Arguments(true, true, false)]
    [Arguments(true, true, true)]
    public async Task UnreadableDirectoryIsAccepted(bool dereference, bool symbolicLink, bool multiple)
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("The test uses Unix directory permissions.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-folder-unreadable-");
        var folder = Directory.CreateDirectory(Path.Combine(root.FullName, "locked"));
        var readable = Directory.CreateDirectory(Path.Combine(root.FullName, "readable"));
        var selected = folder.FullName;
        try
        {
            if (symbolicLink)
            {
                selected = Path.Combine(root.FullName, "link");
                _ = Directory.CreateSymbolicLink(selected, folder.FullName);
            }

            File.SetUnixFileMode(folder.FullName, UnixFileMode.None);
            try
            {
                using var entries = Directory.EnumerateFileSystemEntries(folder.FullName).GetEnumerator();
                Skip.Test("The current user can bypass directory permissions.");
                return;
            }
            catch (UnauthorizedAccessException)
            {
                // The fixture is inaccessible to this user while its metadata remains visible.
            }

            await Assert.That(Directory.Exists(folder.FullName)).IsTrue();
            using var probe = new GtkFolderAcceptanceProbe(multiple ? [readable.FullName, selected] : [selected], dereference);
            var expectedName = dereference && symbolicLink ? folder.FullName : selected;
            var expected = multiple ? new[] { readable.FullName, expectedName } : [expectedName];
            await Assert.That((await TakeAsync(probe)).SequenceEqual(expected, StringComparer.Ordinal)).IsTrue();
        }
        finally
        {
            File.SetUnixFileMode(folder.FullName, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            root.Delete(recursive: true);
        }
    }

    /// <summary>Cancellation discards a directory-existence result after a blocked lookup.</summary>
    /// <param name="found">Whether the blocked lookup found the directory.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CancellationDiscardsDirectoryExistenceResult(bool found)
    {
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var cancelled = 0;
        bool Exists(string path)
        {
            _ = path;
            started.Set();
            _ = release.Wait(Timeout);
            return found;
        }

        var operation = Task.Run(() => UnixFileSystemPath.DirectoryExists(FirstPath, () => Volatile.Read(ref cancelled) != 0, Exists));
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            Volatile.Write(ref cancelled, 1);
            release.Set();
            await Assert.That(await operation).IsFalse();
        }
        finally
        {
            release.Set();
        }
    }

    /// <summary>A link that becomes inaccessible or unresolvable rejects the whole selection.</summary>
    /// <param name="error">The native filesystem error.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(13)]
    [Arguments(20)]
    [Arguments(36)]
    [Arguments(40)]
    public async Task MissingLinkDuringResolutionRejectsSelection(int error)
    {
        using var probe = new GtkFolderAcceptanceProbe(
            [FirstPath, "other"],
            true,
            static _ => true,
            _ => throw new IOException("link disappeared", new Win32Exception(error)));

        await Assert.That(await TakeAsync(probe)).IsEmpty();
    }

    /// <summary>A permission failure raised directly during link resolution rejects the selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AccessDeniedDuringLinkResolutionRejectsSelection()
    {
        using var probe = new GtkFolderAcceptanceProbe(
            [FirstPath],
            true,
            static _ => true,
            static _ => throw new UnauthorizedAccessException());

        await Assert.That(await TakeAsync(probe)).IsEmpty();
    }

    /// <summary>An overlong resolved path rejects the selected link.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PathTooLongDuringLinkResolutionRejectsSelection()
    {
        using var probe = new GtkFolderAcceptanceProbe([FirstPath], true, static _ => true, static _ => throw new PathTooLongException());
        await Assert.That(await TakeAsync(probe)).IsEmpty();
    }

    /// <summary>A selected link whose replacement target has an overlong component is rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LinkTargetBecomingOverlongRejectsSelection()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("This scenario requires Linux symbolic-link error codes.");
            return;
        }

        const int OverlongComponentLength = 256;
        var root = Directory.CreateTempSubdirectory("rpf-accept-link-long-");
        try
        {
            var target = Directory.CreateDirectory(Path.Combine(root.FullName, "valid-target")).FullName;
            var link = Path.Combine(root.FullName, "link");
            var overlong = Path.Combine(root.FullName, new('x', OverlongComponentLength));
            _ = Directory.CreateSymbolicLink(link, target);
            using var probe = new GtkFolderAcceptanceProbe([link], true, Directory.Exists, path =>
            {
                File.Delete(link);
                _ = Directory.CreateSymbolicLink(link, overlong);
                return UnixFileSystemPath.ResolveDirectoryLink(path);
            });

            await Assert.That(await TakeAsync(probe)).IsEmpty();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A selected directory link that becomes cyclic during validation is rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LinkBecomingCyclicDuringResolutionRejectsSelection()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("This scenario requires Linux symbolic-link error codes.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-accept-link-loop-");
        try
        {
            var target = Directory.CreateDirectory(Path.Combine(root.FullName, "cyclic-target")).FullName;
            var link = Path.Combine(root.FullName, "link");
            _ = Directory.CreateSymbolicLink(link, target);
            using var probe = new GtkFolderAcceptanceProbe([link], true, Directory.Exists, path =>
            {
                File.Delete(link);
                _ = Directory.CreateSymbolicLink(link, link);
                return UnixFileSystemPath.ResolveDirectoryLink(path);
            });

            await Assert.That(await TakeAsync(probe)).IsEmpty();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A real link whose target disappears during acceptance is rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RemovedLinkTargetDuringResolutionRejectsSelection()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("The test creates a Unix directory symbolic link.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-accept-race-");
        try
        {
            var target = Directory.CreateDirectory(Path.Combine(root.FullName, "target")).FullName;
            var link = Path.Combine(root.FullName, "link");
            _ = Directory.CreateSymbolicLink(link, target);
            using var probe = new GtkFolderAcceptanceProbe([link], true, Directory.Exists, path =>
            {
                Directory.Delete(target);
                return UnixFileSystemPath.ResolveDirectoryLink(path);
            });

            await Assert.That(await TakeAsync(probe)).IsEmpty();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A selected link removed after the existence check is not accepted.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RemovedLinkBeforeResolutionRejectsSelection()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("This scenario requires Unix symbolic links.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-accept-link-gone-");
        try
        {
            var target = Directory.CreateDirectory(Path.Combine(root.FullName, "destination")).FullName;
            var link = Path.Combine(root.FullName, "link");
            _ = Directory.CreateSymbolicLink(link, target);
            using var probe = new GtkFolderAcceptanceProbe(
                [link],
                true,
                path =>
                {
                    var exists = Directory.Exists(path);
                    File.Delete(link);
                    return exists;
                },
                UnixFileSystemPath.ResolveDirectoryLink);

            await Assert.That(await TakeAsync(probe)).IsEmpty();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A different link-resolution I/O failure remains visible to the caller.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OtherLinkResolutionIoFailureIsDelivered()
    {
        const int InputOutputError = 5;
        var expected = new IOException("link resolution failed", new Win32Exception(InputOutputError));
        using var probe = new GtkFolderAcceptanceProbe([FirstPath], true, static _ => true, _ => throw expected);

        await Assert.That(await TakeFailureAsync(probe)).IsSameReferenceAs(expected);
    }

    /// <summary>Unexpected filesystem failures are delivered once with their original identity.</summary>
    /// <param name="resolverFails">Whether the link resolver, rather than the existence check, throws.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnexpectedFailureIsDeliveredOnce(bool resolverFails)
    {
        Exception expected = resolverFails ? new ArgumentException("link resolution failure") : new IOException("filesystem failure");
        using var probe = new GtkFolderAcceptanceProbe(
            [FirstPath],
            true,
            _ => resolverFails ? true : throw expected,
            path => resolverFails ? throw expected : path);

        await Assert.That(await TakeFailureAsync(probe)).IsSameReferenceAs(expected);
        await Assert.That(probe.TryTake(out _)).IsFalse();
    }

    /// <summary>Invalid path exceptions produce an empty selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidPathExceptionRejectsSelection()
    {
        using var probe = new GtkFolderAcceptanceProbe([FirstPath], true, static _ => throw new ArgumentException("invalid"));
        await Assert.That(await TakeAsync(probe)).IsEmpty();
    }

    /// <summary>The constructor snapshots caller-owned paths even while workers are occupied.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task QueuedProbeSnapshotsSelectionAndCanBeCancelled()
    {
        const int workerCount = 2;
        using var started = new CountdownEvent(workerCount);
        using var finished = new CountdownEvent(workerCount);
        using var release = new ManualResetEventSlim();
        Action block = () =>
        {
            _ = started.Signal();
            try
            {
                _ = release.Wait(Timeout);
            }
            finally
            {
                _ = finished.Signal();
            }
        };
        var first = GtkFolderAcceptanceExecutor.Enqueue(block);
        var second = GtkFolderAcceptanceExecutor.Enqueue(block);
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            var paths = new[] { "original" };
            using var probe = new GtkFolderAcceptanceProbe(paths, false, static _ => true);
            var called = 0;
            using var cancelled = new GtkFolderAcceptanceProbe(["cancelled"], false, path =>
            {
                _ = Interlocked.Increment(ref called);
                return true;
            });
            cancelled.Dispose();
            paths[0] = "changed";
            release.Set();
            await Assert.That((await TakeAsync(probe)).SequenceEqual(["original"])).IsTrue();
            await Assert.That(cancelled.TryTake(out _)).IsFalse();
            await Assert.That(called).IsEqualTo(0);
        }
        finally
        {
            release.Set();
            _ = first.Cancel();
            _ = second.Cancel();
            _ = finished.Wait(Timeout);
        }
    }

    /// <summary>Disposal prevents capture when a worker has dequeued but not started the read.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposalBeforeDequeuedReadSkipsCapture()
    {
        GtkFolderAcceptanceExecutor.Ticket? dequeued = null;
        var captureCalls = 0;
        using var probe = new GtkFolderAcceptanceProbe(
            () =>
            {
                _ = Interlocked.Increment(ref captureCalls);
                return [FirstPath];
            },
            false,
            action => dequeued = new(action));

        probe.Dispose();
        dequeued!.Run();

        await Assert.That(captureCalls).IsEqualTo(0);
        await Assert.That(probe.TryTake(out _)).IsFalse();
    }

    /// <summary>Disposal during a blocked check prevents link resolution and result delivery.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposalWhileExistenceCheckBlocksStopsFurtherWork()
    {
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var finished = new ManualResetEventSlim();
        using var otherStarted = new ManualResetEventSlim();
        using var otherRelease = new ManualResetEventSlim();
        using var otherFinished = new ManualResetEventSlim();
        using var completed = new ManualResetEventSlim();
        var resolved = 0;
        using var probe = new GtkFolderAcceptanceProbe(
            [FirstPath],
            true,
            path => WaitForRelease(started, release, finished),
            path =>
            {
                _ = Interlocked.Increment(ref resolved);
                return path;
            });
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            _ = GtkFolderAcceptanceExecutor.Enqueue(() =>
            {
                otherStarted.Set();
                try
                {
                    _ = otherRelease.Wait(Timeout);
                }
                finally
                {
                    otherFinished.Set();
                }
            });
            await Assert.That(otherStarted.Wait(Timeout)).IsTrue();
            probe.Dispose();
            _ = GtkFolderAcceptanceExecutor.Enqueue(completed.Set);
            release.Set();
            await Assert.That(completed.Wait(Timeout)).IsTrue();
            await Assert.That(resolved).IsEqualTo(0);
            await Assert.That(probe.TryTake(out _)).IsFalse();
        }
        finally
        {
            release.Set();
            otherRelease.Set();
            _ = finished.Wait(Timeout);
            _ = otherFinished.Wait(Timeout);
        }
    }

    /// <summary>Signals that work has started and waits until it may complete.</summary>
    /// <param name="started">The signal set on entry.</param>
    /// <param name="release">The signal that releases the wait.</param>
    /// <param name="finished">The signal set on exit.</param>
    /// <returns>True, representing an existing directory.</returns>
    private static bool WaitForRelease(ManualResetEventSlim started, ManualResetEventSlim release, ManualResetEventSlim finished)
    {
        started.Set();
        try
        {
            _ = release.Wait(Timeout);
            return true;
        }
        finally
        {
            finished.Set();
        }
    }

    /// <summary>Waits for the selection from a probe.</summary>
    /// <param name="probe">The selection probe.</param>
    /// <returns>The selected paths.</returns>
    private static async Task<string[]> TakeAsync(GtkFolderAcceptanceProbe probe)
    {
        string[] result = [];
        await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out result), Timeout)).IsTrue();
        return result;
    }

    /// <summary>Waits for a failure from a probe.</summary>
    /// <param name="probe">The selection probe.</param>
    /// <returns>The original failure.</returns>
    private static async Task<Exception?> TakeFailureAsync(GtkFolderAcceptanceProbe probe)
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

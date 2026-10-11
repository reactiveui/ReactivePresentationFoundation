// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Delay before the controlled foreground retry.</summary>
    private const int RetryRaceDelayMilliseconds = 500;

    /// <summary>Delay longer than the test's observation interval.</summary>
    private const int RetryRaceSweepDelayMilliseconds = 10_000;

    /// <summary>Maximum observation time after the simulated bracket.</summary>
    private const int RetryRaceObservationSeconds = 3;

    /// <summary>The number of reads proving that a retry occurred.</summary>
    private const int RetryRaceExpectedReads = 2;

    /// <summary>Tests that an unrelated successful watch bracket cannot cancel a failed foreground read.</summary>
    /// <param name="parent">The owned temporary parent folder.</param>
    /// <returns>The native observations.</returns>
    private static (bool? Result, bool Pending, bool Bracketed, int Reads, bool ChildVisible) ExerciseRootTreeRetryRace(string parent)
    {
        var root = Directory.CreateDirectory(Path.Combine(parent, "retry-race-root")).FullName;
        var child = Directory.CreateDirectory(Path.Combine(root, "child")).FullName;
        var reader = new RetryRaceSnapshot(root, child);
        var dialog = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false };
        IDisposable? tree = null;
        nint view = 0;
        MethodInfo? pump = null;
        var pending = false;
        var bracketed = false;
        var visible = false;
        var elapsed = new Stopwatch();
        try
        {
            var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
            {
                if (message || tick < SelectionTick || CurrentFolder(window) != root)
                {
                    return;
                }

                if (tree is null)
                {
                    (tree, view, pump) = CreateRetryRaceTree(window, root, reader);
                }

                _ = pump!.Invoke(tree, null);
                var type = tree.GetType();

                // The fallback makes this regression exercise the former shared retry dictionary too.
                var retryField = type.GetField("_foregroundSnapshotRetryAt", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?? type.GetField("_retryAt", BindingFlags.Instance | BindingFlags.NonPublic)!;
                var retries = (Dictionary<string, long>)retryField.GetValue(tree)!;
                if (!bracketed && reader.Reads == 1 && retries.ContainsKey(root))
                {
                    pending = true;
                    retries[root] = Environment.TickCount64 + RetryRaceDelayMilliseconds;
                    type.GetField("_folderRescanAt", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(tree, Environment.TickCount64 + RetryRaceSweepDelayMilliseconds);
                    CompleteRetryRaceWatch(tree, root);
                    bracketed = true;
                    elapsed.Start();
                }
                else if (bracketed && TreeRowFolder(view, "0:0") == child)
                {
                    visible = true;
                    tree.Dispose();
                    tree = null;
                    NativeMethods.Respond(window, Cancel);
                }
                else if (bracketed && elapsed.Elapsed >= TimeSpan.FromSeconds(RetryRaceObservationSeconds))
                {
                    tree.Dispose();
                    tree = null;
                    NativeMethods.Respond(window, Cancel);
                }
            });
            return (result, pending, bracketed, reader.Reads, visible);
        }
        finally
        {
            tree?.Dispose();
        }
    }

    /// <summary>Completes an unrelated successful watch bracket on the GTK thread.</summary>
    /// <param name="tree">The injected tree.</param>
    /// <param name="root">The watched folder.</param>
    private static void CompleteRetryRaceWatch(IDisposable tree, string root)
    {
        var type = tree.GetType();
        var update = type.GetMethod("UpdateWatchRetry", BindingFlags.Instance | BindingFlags.NonPublic);
        if (update is not null)
        {
            _ = update.Invoke(tree, [root, true]);
            return;
        }

        // Earlier versions performed this update inline in ApplyWatchResult.
        var assembly = type.Assembly;
        var resultType = assembly.GetType("Microsoft.Win32.GtkFolderWatchScheduler+Result", throwOnError: true)!;
        var identityType = assembly.GetType("Microsoft.Win32.GtkFolderIdentity", throwOnError: true)!;
        var statusType = assembly.GetType("Microsoft.Win32.GtkFolderIdentity+Status", throwOnError: true)!;
        var identities = (IDictionary)type.GetField("_identities", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(tree)!;
        var identity = identities[root] ?? Activator.CreateInstance(identityType)!;
        var status = Enum.Parse(statusType, identities.Contains(root) ? "Available" : "Unsupported");
        var result = Activator.CreateInstance(resultType, [root, true, status, identity, status, identity, null]);
        _ = type.GetMethod("ApplyWatchResult", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(tree, [result]);
    }

    /// <summary>Creates a GTK tree with a snapshot reader that fails its first root read.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <param name="root">The tree root.</param>
    /// <param name="snapshot">The controlled snapshot reader.</param>
    /// <returns>The tree, view and owner-thread pump.</returns>
    private static (IDisposable Tree, nint View, MethodInfo Pump) CreateRetryRaceTree(nint window, string root, RetryRaceSnapshot snapshot)
    {
        var framework = typeof(FileDialog).Assembly;
        var treeType = framework.GetType("Microsoft.Win32.GtkFolderRootTree", throwOnError: true)!;
        var readerType = framework.GetType("Microsoft.Win32.GtkFolderSnapshotReader", throwOnError: true)!;
        var read = typeof(RetryRaceSnapshot).GetMethod(nameof(RetryRaceSnapshot.Read), BindingFlags.Instance | BindingFlags.Public)!;
        var reader = Delegate.CreateDelegate(readerType, snapshot, read);
        Func<string, FileSystemWatcher> factory = static path => new(path);
        var tree = (IDisposable)Activator.CreateInstance(treeType, BindingFlags.Instance | BindingFlags.NonPublic, null, [FileChooser(window), root, false, reader, null, factory], null)!;
        try
        {
            var widget = (nint)treeType.GetProperty("Widget", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(tree)!;
            var view = FindRootTree(widget);
            if (view == 0)
            {
                throw new InvalidOperationException("The injected GTK folder tree was not created.");
            }

            treeType.GetField("_folderRescanAt", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(tree, Environment.TickCount64 + RetryRaceSweepDelayMilliseconds);
            ExpandPriorityRow(view, "0");
            return (tree, view, treeType.GetMethod("ThrowIfFailed", BindingFlags.Instance | BindingFlags.NonPublic)!);
        }
        catch
        {
            tree.Dispose();
            throw;
        }
    }

    /// <summary>Checks that the failed foreground read is retried after the successful bracket.</summary>
    /// <param name="observed">The native observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyRootTreeRetryRace((bool? Result, bool Pending, bool Bracketed, int Reads, bool ChildVisible) observed)
    {
        await Assert.That(observed.Pending).IsTrue();
        await Assert.That(observed.Bracketed).IsTrue();
        await Assert.That(observed.Reads >= RetryRaceExpectedReads).IsTrue();
        await Assert.That(observed.ChildVisible).IsTrue();
        await Assert.That(observed.Result).IsFalse();
    }

    /// <summary>Fails the first root read and returns the child on subsequent reads.</summary>
    /// <param name="root">The root folder.</param>
    /// <param name="child">The expected child.</param>
    private sealed class RetryRaceSnapshot(string root, string child)
    {
        /// <summary>The number of root reads.</summary>
        private int _reads;

        /// <summary>Gets the number of root reads.</summary>
        internal int Reads => Volatile.Read(ref _reads);

        /// <summary>Reads the controlled snapshot.</summary>
        /// <param name="folder">The requested folder.</param>
        /// <param name="showHidden">Whether hidden entries are requested.</param>
        /// <param name="paths">The returned paths.</param>
        /// <param name="hasLinks">Whether the snapshot has links.</param>
        /// <returns>Whether the snapshot succeeded.</returns>
        public bool Read(string folder, bool showHidden, out string[] paths, out bool hasLinks)
        {
            _ = showHidden;
            var count = string.Equals(folder, root, StringComparison.Ordinal) ? Interlocked.Increment(ref _reads) : 0;
            paths = count > 1 ? [child] : [];
            hasLinks = false;
            return count != 1;
        }
    }
}

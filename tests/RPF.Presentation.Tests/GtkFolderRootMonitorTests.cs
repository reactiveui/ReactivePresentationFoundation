// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks filesystem monitoring for the GTK folder tree.</summary>
public sealed class GtkFolderRootMonitorTests
{
    /// <summary>Prefix for isolated temporary directories.</summary>
    private const string TempPrefix = "rpf-root-monitor-";

    /// <summary>Time allowed for unwanted notifications to arrive.</summary>
    private const int QuietMilliseconds = 300;

    /// <summary>Time allowed for expected notifications to arrive.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Polling interval for expected notifications.</summary>
    private const int PollMilliseconds = 25;

    /// <summary>File-name notifications cover symbolic-link entry changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WatchesFileNameChanges()
    {
        var root = Directory.CreateTempSubdirectory(TempPrefix);
        var changes = new ConcurrentQueue<string?>();
        using var monitor = new Monitor(changes.Enqueue);
        try
        {
            await Assert.That(monitor.Watch(root.FullName)).IsTrue();
            await File.WriteAllTextAsync(Path.Combine(root.FullName, "entry"), string.Empty);
            await Assert.That(await WaitForAsync(changes, root.FullName)).IsTrue();
        }
        finally
        {
            monitor.Dispose();
            root.Delete(true);
        }
    }

    /// <summary>Changes identify the watched parent and removed subtrees can be watched again.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WatchesParentsAndCanForgetAndRewatchSubtrees()
    {
        var root = Directory.CreateTempSubdirectory(TempPrefix);
        var child = Directory.CreateDirectory(Path.Combine(root.FullName, "child"));
        var changes = new ConcurrentQueue<string?>();
        using var monitor = new Monitor(changes.Enqueue);
        try
        {
            await Assert.That(monitor.Watch(root.FullName)).IsTrue();
            await Assert.That(monitor.Watch(child.FullName)).IsTrue();
            _ = Directory.CreateDirectory(Path.Combine(child.FullName, "first"));
            await Assert.That(await WaitForAsync(changes, child.FullName)).IsTrue();

            monitor.ForgetTree(child.FullName);
            changes.Clear();

            await Assert.That(monitor.Watch(child.FullName)).IsTrue();
            _ = Directory.CreateDirectory(Path.Combine(child.FullName, "second"));
            await Assert.That(await WaitForAsync(changes, child.FullName)).IsTrue();

            _ = Directory.CreateDirectory(Path.Combine(root.FullName, "sibling"));
            await Assert.That(await WaitForAsync(changes, root.FullName)).IsTrue();
        }
        finally
        {
            monitor.Dispose();
            root.Delete(true);
        }
    }

    /// <summary>Watchers do not recurse and forgetting a subtree stops its notifications.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WatchesOnlyRegisteredDirectories()
    {
        var root = Directory.CreateTempSubdirectory(TempPrefix);
        var child = Directory.CreateDirectory(Path.Combine(root.FullName, "child"));
        var changes = new ConcurrentQueue<string?>();
        using var monitor = new Monitor(changes.Enqueue);
        try
        {
            await Assert.That(monitor.Watch(root.FullName)).IsTrue();
            _ = Directory.CreateDirectory(Path.Combine(child.FullName, "nested"));
            await Task.Delay(QuietMilliseconds);
            await Assert.That(changes.IsEmpty).IsTrue();

            await Assert.That(monitor.Watch(child.FullName)).IsTrue();
            monitor.ForgetTree(child.FullName);
            _ = Directory.CreateDirectory(Path.Combine(child.FullName, "after-forget"));
            await Task.Delay(QuietMilliseconds);
            await Assert.That(changes.IsEmpty).IsTrue();
        }
        finally
        {
            monitor.Dispose();
            root.Delete(true);
        }
    }

    /// <summary>Unavailable directories may be retried and disposal is safe with pending events.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingDirectoryCanBeRetriedAndDisposeIsIdempotent()
    {
        var root = Directory.CreateTempSubdirectory(TempPrefix);
        var missing = Path.Combine(root.FullName, "later");
        var changes = new ConcurrentQueue<string?>();
        var monitor = new Monitor(changes.Enqueue);
        try
        {
            await Assert.That(monitor.Watch(missing)).IsFalse();
            _ = Directory.CreateDirectory(missing);
            await Assert.That(monitor.Watch(missing)).IsTrue();
            _ = Directory.CreateDirectory(Path.Combine(missing, "first"));
            await Assert.That(await WaitForAsync(changes, missing)).IsTrue();
            monitor.Dispose();
            monitor.Dispose();
            changes.Clear();

            _ = Directory.CreateDirectory(Path.Combine(missing, "after-dispose"));
            await Task.Delay(QuietMilliseconds);
            await Assert.That(changes.IsEmpty).IsTrue();
        }
        finally
        {
            monitor.Dispose();
            root.Delete(true);
        }
    }

    /// <summary>A watcher error requests a broad refresh and permits the directory to be watched again.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WatcherErrorInvalidatesAllAndAllowsRewatch()
    {
        var root = Directory.CreateTempSubdirectory(TempPrefix);
        var changes = new ConcurrentQueue<string?>();
        using var monitor = new Monitor(changes.Enqueue);
        try
        {
            await Assert.That(monitor.Watch(root.FullName)).IsTrue();
            monitor.RaiseError(root.FullName);
            await Assert.That(await WaitForAsync(changes, null)).IsTrue();

            await Assert.That(monitor.Watch(root.FullName)).IsTrue();
            _ = Directory.CreateDirectory(Path.Combine(root.FullName, "after-error"));
            await Assert.That(await WaitForAsync(changes, root.FullName)).IsTrue();
        }
        finally
        {
            monitor.Dispose();
            root.Delete(true);
        }
    }

    /// <summary>Waits for the expected notification, discarding unrelated notifications.</summary>
    /// <param name="changes">Pending notifications.</param>
    /// <param name="expected">The expected path, or null for a broad refresh.</param>
    /// <returns>Whether the notification arrived before the timeout.</returns>
    private static async Task<bool> WaitForAsync(ConcurrentQueue<string?> changes, string? expected)
    {
        var started = Stopwatch.GetTimestamp();
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(PollMilliseconds));
        while (Stopwatch.GetElapsedTime(started) < TimeSpan.FromSeconds(TimeoutSeconds))
        {
            while (changes.TryDequeue(out var path))
            {
                if (path == expected)
                {
                    return true;
                }
            }

            _ = await timer.WaitForNextTickAsync();
        }

        return false;
    }

    /// <summary>Provides access to the internal monitor for these tests.</summary>
    private sealed class Monitor : IDisposable
    {
        /// <summary>The underlying monitor.</summary>
        private readonly object _instance;

        /// <summary>Starts watching a directory.</summary>
        private readonly Func<string, bool> _watch;

        /// <summary>Stops watching a subtree.</summary>
        private readonly Action<string> _forgetTree;

        /// <summary>Initializes a new instance of the <see cref="Monitor"/> class.</summary>
        /// <param name="invalidate">Receives notifications.</param>
        internal Monitor(Action<string?> invalidate)
        {
            var type = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.GtkFolderRootMonitor", throwOnError: true)!;
            _instance = Activator.CreateInstance(type, BindingFlags.Instance | BindingFlags.NonPublic, binder: null, args: [invalidate], culture: null)!;
            _watch = type.GetMethod(nameof(Watch), BindingFlags.Instance | BindingFlags.NonPublic)!.CreateDelegate<Func<string, bool>>(_instance);
            _forgetTree = type.GetMethod(nameof(ForgetTree), BindingFlags.Instance | BindingFlags.NonPublic)!.CreateDelegate<Action<string>>(_instance);
        }

        /// <inheritdoc/>
        public void Dispose() => ((IDisposable)_instance).Dispose();

        /// <summary>Watches a directory.</summary>
        /// <param name="path">Directory to watch.</param>
        /// <returns>Whether the directory is watched.</returns>
        internal bool Watch(string path) => _watch(path);

        /// <summary>Stops watching a subtree.</summary>
        /// <param name="path">Subtree root.</param>
        internal void ForgetTree(string path) => _forgetTree(path);

        /// <summary>Invokes the error handler for the current watcher.</summary>
        /// <param name="path">Watched directory.</param>
        internal void RaiseError(string path)
        {
            var type = _instance.GetType();
            var watchers = (IDictionary)type.GetField("_watchers", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_instance)!;
            var watch = watchers[path]!;
            _ = type.GetMethod("OnError", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(_instance, [path, watch]);
        }
    }
}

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

    /// <summary>A blocked watcher factory cannot prevent forgetting and replacing the same path.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BlockedSetupCanBeForgottenAndReplaced()
    {
        var root = Directory.CreateTempSubdirectory(TempPrefix);
        using var release = new ManualResetEventSlim();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        TrackedWatcher? retired = null;
        var changes = new ConcurrentQueue<string?>();
        using var monitor = new Monitor(changes.Enqueue, path =>
        {
            var call = Interlocked.Increment(ref calls);
            if (call == 1)
            {
                started.SetResult();
                _ = release.Wait(TimeSpan.FromSeconds(TimeoutSeconds));
            }

            var watcher = new TrackedWatcher(path);
            if (call == 1)
            {
                retired = watcher;
            }

            return watcher;
        });

        var first = Task.Run(() => monitor.Watch(root.FullName));
        try
        {
            await started.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
            var duplicate = Task.Run(() => monitor.Watch(root.FullName));
            var duplicatePrompt = await CompletesPromptlyAsync(duplicate);
            var duplicateInstalled = duplicatePrompt && await duplicate;
            var forget = Task.Run(() => monitor.ForgetTree(root.FullName));
            var prompt = await CompletesPromptlyAsync(forget);
            var replacement = prompt && await Task.Run(() => monitor.Watch(root.FullName));
            release.Set();
            _ = await duplicate;
            await forget;
            var original = await first;

            await Assert.That(duplicatePrompt).IsTrue();
            await Assert.That(duplicateInstalled).IsFalse();
            await Assert.That(prompt).IsTrue();
            await Assert.That(replacement).IsTrue();
            await Assert.That(original).IsFalse();
            await Assert.That(retired!.Disposals).IsEqualTo(1);
            _ = Directory.CreateDirectory(Path.Combine(root.FullName, "after-replacement"));
            await Assert.That(await WaitForAsync(changes, root.FullName)).IsTrue();
        }
        finally
        {
            release.Set();
            _ = await first;
            monitor.Dispose();
            root.Delete(recursive: true);
        }
    }

    /// <summary>A blocked setup cannot prevent disposal or install a watcher after disposal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BlockedSetupDoesNotHoldDisposal()
    {
        var root = Directory.CreateTempSubdirectory(TempPrefix);
        using var release = new ManualResetEventSlim();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var changes = new ConcurrentQueue<string?>();
        var monitor = new Monitor(changes.Enqueue, path =>
        {
            started.SetResult();
            _ = release.Wait(TimeSpan.FromSeconds(TimeoutSeconds));
            return new FileSystemWatcher(path);
        });
        var first = Task.Run(() => monitor.Watch(root.FullName));
        try
        {
            await started.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
            var dispose = Task.Run(monitor.Dispose);
            var prompt = await CompletesPromptlyAsync(dispose);
            release.Set();
            await dispose;
            var installed = await first;
            await Assert.That(prompt).IsTrue();
            await Assert.That(installed).IsFalse();
            _ = Directory.CreateDirectory(Path.Combine(root.FullName, "after-dispose"));
            await Task.Delay(QuietMilliseconds);
            await Assert.That(changes.IsEmpty).IsTrue();
        }
        finally
        {
            release.Set();
            _ = await first;
            monitor.Dispose();
            root.Delete(recursive: true);
        }
    }

    /// <summary>A failed obsolete setup cannot remove a newer watcher for the same path.</summary>
    /// <param name="unexpected">Whether the factory failure must propagate.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ObsoleteSetupFailureLeavesReplacement(bool unexpected)
    {
        var root = Directory.CreateTempSubdirectory(TempPrefix);
        using var release = new ManualResetEventSlim();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var changes = new ConcurrentQueue<string?>();
        using var monitor = new Monitor(changes.Enqueue, path =>
        {
            if (Interlocked.Increment(ref calls) == 1)
            {
                started.SetResult();
                _ = release.Wait(TimeSpan.FromSeconds(TimeoutSeconds));
                throw unexpected ? new InvalidOperationException("setup failed") : new IOException("setup failed");
            }

            return new FileSystemWatcher(path);
        });
        var first = Task.Run(() => monitor.Watch(root.FullName));
        try
        {
            await started.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
            var obsolete = monitor.GetState(root.FullName);
            await Task.Run(() => monitor.ForgetTree(root.FullName)).WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
            await Assert.That(await Task.Run(() => monitor.Watch(root.FullName))).IsTrue();
            monitor.RaiseError(root.FullName, obsolete);
            await Assert.That(changes.IsEmpty).IsTrue();
            release.Set();
            var result = false;
            Exception? failure = null;
            try
            {
                result = await first;
            }
            catch (InvalidOperationException exception)
            {
                failure = exception;
            }

            await Assert.That(result).IsFalse();
            await Assert.That(failure is InvalidOperationException).IsEqualTo(unexpected);
            _ = Directory.CreateDirectory(Path.Combine(root.FullName, "after-failure"));
            await Assert.That(await WaitForAsync(changes, root.FullName)).IsTrue();
        }
        finally
        {
            release.Set();
            try
            {
                _ = await first;
            }
            catch (InvalidOperationException)
            {
                // The unexpected failure is observed above or while unwinding the test.
            }

            monitor.Dispose();
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks whether an operation finishes while the watcher factory remains blocked.</summary>
    /// <param name="operation">The concurrent operation.</param>
    /// <returns>Whether it finished before the bounded wait expired.</returns>
    private static async Task<bool> CompletesPromptlyAsync(Task operation)
    {
        try
        {
            await operation.WaitAsync(TimeSpan.FromSeconds(1));
            return true;
        }
        catch (TimeoutException)
        {
            return false;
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

    /// <summary>Counts cleanup of a provisional watcher.</summary>
    /// <param name="path">The watched directory.</param>
    private sealed class TrackedWatcher(string path) : FileSystemWatcher(path)
    {
        /// <summary>The number of deterministic disposal calls.</summary>
        private int _disposals;

        /// <summary>Gets the disposal count.</summary>
        internal int Disposals => Volatile.Read(ref _disposals);

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _ = Interlocked.Increment(ref _disposals);
            }

            base.Dispose(disposing);
        }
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

        /// <summary>Initializes a new instance of the <see cref="Monitor"/> class with an injected watcher factory.</summary>
        /// <param name="invalidate">Receives notifications.</param>
        /// <param name="factory">Creates a watcher.</param>
        internal Monitor(Action<string?> invalidate, Func<string, FileSystemWatcher> factory)
        {
            var type = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.GtkFolderRootMonitor", throwOnError: true)!;
            _instance = Activator.CreateInstance(type, BindingFlags.Instance | BindingFlags.NonPublic, binder: null, args: [invalidate, factory], culture: null)!;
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
            RaiseError(path, GetState(path));
        }

        /// <summary>Invokes a watcher error with a specified identity token.</summary>
        /// <param name="path">The watched directory.</param>
        /// <param name="watch">The watcher identity.</param>
        internal void RaiseError(string path, object watch) =>
            _ = _instance.GetType().GetMethod("OnError", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(_instance, [path, watch]);

        /// <summary>Gets a watch's identity token for stale-callback tests.</summary>
        /// <param name="path">The watched directory.</param>
        /// <returns>The current watch state.</returns>
        internal object GetState(string path)
        {
            var watchers = (IDictionary)_instance.GetType().GetField("_watchers", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_instance)!;
            return watchers[path]!;
        }
    }
}

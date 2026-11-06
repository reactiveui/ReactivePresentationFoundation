// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks scheduler cancellation during real Linux hidden-policy reads.</summary>
[NotInParallel]
public sealed class GtkFolderSnapshotHiddenPolicyCancellationTests
{
    /// <summary>The number of abandoned requests occupying the shared workers.</summary>
    private const int AbandonedRequestCount = 2;

    /// <summary>The length of the policy prefix that forces a second chunk.</summary>
    private const int PolicyPrefixLength = 4096;

    /// <summary>The maximum wait for a scheduling transition in seconds.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Maximum wait for a scheduling transition.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(TimeoutSeconds);

    /// <summary>Reads a snapshot while invoking a policy-read hook.</summary>
    /// <param name="folder">The directory to enumerate.</param>
    /// <param name="showHidden">Whether hidden entries are included.</param>
    /// <param name="isCancelled">Reports whether the request was cancelled.</param>
    /// <param name="afterPolicyRead">Runs after a policy chunk is read.</param>
    /// <param name="children">The child directories.</param>
    /// <param name="hasLinks">Whether visible links were found.</param>
    /// <returns>Whether enumeration succeeded.</returns>
    private delegate bool PolicyReadDelegate(string folder, bool showHidden, Func<bool> isCancelled, Action afterPolicyRead, out string[] children, out bool hasLinks);

    /// <summary>Disposal and retirement cancel policy reads and release the shared workers.</summary>
    /// <param name="retireTree">Whether to retire the subtree rather than dispose the scheduler.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CancelledPolicyReadsReleaseWorkersForLiveSnapshot(bool retireTree)
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Requires Linux .hidden policy reads.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-hidden-scheduler-");
        using var reader = new PolicyReader();
        using var abandoned = new GtkFolderSnapshotScheduler(reader.Read, false);
        using var live = new GtkFolderSnapshotScheduler(reader.Read, false);
        try
        {
            var abandonedRoot = Directory.CreateDirectory(Path.Combine(root.FullName, "abandoned")).FullName;
            var first = CreateFixture(abandonedRoot, "first");
            var second = CreateFixture(abandonedRoot, "second");
            var liveFolder = CreateFixture(root.FullName, "remaining");
            abandoned.Request(first);
            abandoned.Request(second);
            await Assert.That(SpinWait.SpinUntil(() => reader.Blocked == AbandonedRequestCount, Timeout)).IsTrue();

            live.Request(liveFolder);
            await Assert.That(reader.Count(liveFolder)).IsEqualTo(0);
            if (retireTree)
            {
                abandoned.ForgetTree(abandonedRoot);
            }
            else
            {
                abandoned.Dispose();
            }

            reader.Release();
            await Assert.That(SpinWait.SpinUntil(() => reader.Cancelled == AbandonedRequestCount && reader.Count(liveFolder) == 1, Timeout)).IsTrue();
            if (retireTree)
            {
                await AssertRetiredResults(abandoned, first, second);
            }
            else
            {
                await Assert.That(abandoned.TryDeliver(static (_, _) => { })).IsFalse();
            }

            await AssertLiveResult(live, liveFolder);
            await Assert.That(reader.Count(first)).IsEqualTo(1);
            await Assert.That(reader.Count(second)).IsEqualTo(1);
            await Assert.That(reader.Count(liveFolder)).IsEqualTo(1);
            await Assert.That(reader.PolicyReads(first)).IsEqualTo(1);
            await Assert.That(reader.PolicyReads(second)).IsEqualTo(1);
            await Assert.That(reader.PolicyReads(liveFolder) > 1).IsTrue();
        }
        finally
        {
            abandoned.Dispose();
            live.Dispose();
            reader.ReleaseAndWait();
            root.Delete(true);
        }
    }

    /// <summary>Checks that both retired requests produce cancelled results.</summary>
    /// <param name="scheduler">The retired scheduler.</param>
    /// <param name="first">The first folder.</param>
    /// <param name="second">The second folder.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertRetiredResults(GtkFolderSnapshotScheduler scheduler, string first, string second)
    {
        var results = new List<(GtkFolderSnapshotScheduler.Result Result, bool Current)>();
        await Assert.That(SpinWait.SpinUntil(
            () => CollectRetiredResults(scheduler, results),
            Timeout)).IsTrue();
        var foundFirst = false;
        var foundSecond = false;
        foreach (var (result, current) in results)
        {
            foundFirst |= result.Folder == first;
            foundSecond |= result.Folder == second;
            await Assert.That(result.Folder == first || result.Folder == second).IsTrue();
            await Assert.That(result.Success).IsFalse();
            await Assert.That(result.Paths.Length).IsEqualTo(0);
            await Assert.That(result.HasLinks).IsFalse();
            await Assert.That(result.Error is null).IsTrue();
            await Assert.That(result.Retired).IsTrue();
            await Assert.That(current).IsFalse();
        }

        await Assert.That(foundFirst).IsTrue();
        await Assert.That(foundSecond).IsTrue();
    }

    /// <summary>Drains available results until both retired requests have been delivered.</summary>
    /// <param name="scheduler">The retired scheduler.</param>
    /// <param name="results">The results collected so far.</param>
    /// <returns>Whether both results were collected.</returns>
    private static bool CollectRetiredResults(GtkFolderSnapshotScheduler scheduler, List<(GtkFolderSnapshotScheduler.Result Result, bool Current)> results)
    {
        _ = scheduler.TryDeliver((result, current) => results.Add((result, current)));

        return results.Count == AbandonedRequestCount;
    }

    /// <summary>Checks the live request completes with a current snapshot.</summary>
    /// <param name="scheduler">The live scheduler.</param>
    /// <param name="folder">The requested folder.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertLiveResult(GtkFolderSnapshotScheduler scheduler, string folder)
    {
        GtkFolderSnapshotScheduler.Result? liveResult = null;
        var liveCurrent = false;
        await Assert.That(SpinWait.SpinUntil(
            () => scheduler.TryDeliver((result, current) =>
            {
                liveResult = result;
                liveCurrent = current;
            }),
            Timeout)).IsTrue();
        await Assert.That(liveResult!.Folder).IsEqualTo(folder);
        await Assert.That(liveResult.Success).IsTrue();
        await Assert.That(liveResult.Paths).IsEquivalentTo(new[] { Path.Combine(folder, "visible") });
        await Assert.That(liveResult.HasLinks).IsTrue();
        await Assert.That(liveResult.Error is null).IsTrue();
        await Assert.That(liveResult.Retired).IsFalse();
        await Assert.That(liveCurrent).IsTrue();
    }

    /// <summary>Creates a policy whose final name requires a second chunk to read.</summary>
    /// <param name="parent">The parent directory.</param>
    /// <param name="name">The fixture directory name.</param>
    /// <returns>The fixture directory path.</returns>
    private static string CreateFixture(string parent, string name)
    {
        var folder = Directory.CreateDirectory(Path.Combine(parent, name)).FullName;
        _ = Directory.CreateDirectory(Path.Combine(folder, "visible"));
        _ = Directory.CreateDirectory(Path.Combine(folder, "hidden"));
        File.WriteAllText(Path.Combine(folder, ".hidden"), $"{new string('x', PolicyPrefixLength)}\nhidden\n");
        return folder;
    }

    /// <summary>Invokes the production policy reader with an isolated per-call gate.</summary>
    private sealed class PolicyReader : IDisposable
    {
        /// <summary>Releases blocked policy reads.</summary>
        private readonly ManualResetEventSlim _release = new();

        /// <summary>Counts calls for each folder.</summary>
        private readonly ConcurrentDictionary<string, int> _counts = new(StringComparer.Ordinal);

        /// <summary>Counts policy chunks for each folder.</summary>
        private readonly ConcurrentDictionary<string, int> _policyReads = new(StringComparer.Ordinal);

        /// <summary>The production reader with a test hook.</summary>
        private readonly PolicyReadDelegate _read = typeof(OpenFolderDialog).Assembly
            .GetType("Microsoft.Win32.GtkFolderRootEntries", throwOnError: true)!
            .GetMethod("TryGetChildrenWithPolicyHookForTesting", BindingFlags.NonPublic | BindingFlags.Static)!
            .CreateDelegate<PolicyReadDelegate>();

        /// <summary>The number of blocked calls.</summary>
        private int _blocked;

        /// <summary>The number of cancelled calls.</summary>
        private int _cancelled;

        /// <summary>The number of completed calls.</summary>
        private int _finished;

        /// <summary>Gets the number of calls that reached the gate.</summary>
        internal int Blocked => Volatile.Read(ref _blocked);

        /// <summary>Gets the number of cancelled calls.</summary>
        internal int Cancelled => Volatile.Read(ref _cancelled);

        /// <inheritdoc />
        public void Dispose() => _release.Dispose();

        /// <summary>Gets the call count for a folder.</summary>
        /// <param name="folder">The folder to check.</param>
        /// <returns>The call count.</returns>
        internal int Count(string folder) => _counts.TryGetValue(folder, out var count) ? count : 0;

        /// <summary>Gets the policy chunk count for a folder.</summary>
        /// <param name="folder">The folder to check.</param>
        /// <returns>The chunk count.</returns>
        internal int PolicyReads(string folder) => _policyReads.TryGetValue(folder, out var count) ? count : 0;

        /// <summary>Releases blocked calls.</summary>
        internal void Release() => _release.Set();

        /// <summary>Releases blocked calls and waits for started calls to finish.</summary>
        internal void ReleaseAndWait()
        {
            Release();
            _ = SpinWait.SpinUntil(AllCallsFinished, Timeout);
        }

        /// <summary>Reads a folder using the production policy reader.</summary>
        /// <param name="folder">The folder to read.</param>
        /// <param name="showHidden">Whether to include hidden entries.</param>
        /// <param name="isCancelled">Reports whether the request was cancelled.</param>
        /// <param name="paths">The child directories.</param>
        /// <param name="hasLinks">Whether visible links were found.</param>
        /// <returns>Whether enumeration succeeded.</returns>
        internal bool Read(string folder, bool showHidden, Func<bool> isCancelled, out string[] paths, out bool hasLinks)
        {
            _ = _counts.AddOrUpdate(folder, 1, static (_, count) => count + 1);
            try
            {
                return _read(folder, showHidden, isCancelled, () => AfterPolicyRead(folder), out paths, out hasLinks);
            }
            catch (OperationCanceledException) when (isCancelled())
            {
                _ = Interlocked.Increment(ref _cancelled);
                throw;
            }
            finally
            {
                _ = Interlocked.Increment(ref _finished);
            }
        }

        /// <summary>Checks whether every started call has finished.</summary>
        /// <returns>Whether all calls have finished.</returns>
        private bool AllCallsFinished()
        {
            var total = 0;
            foreach (var (_, count) in _counts)
            {
                total += count;
            }

            return Volatile.Read(ref _finished) == total;
        }

        /// <summary>Blocks the first policy read for abandoned folders.</summary>
        /// <param name="folder">The folder being read.</param>
        private void AfterPolicyRead(string folder)
        {
            var reads = _policyReads.AddOrUpdate(folder, 1, static (_, count) => count + 1);
            if (Path.GetFileName(folder) == "remaining" || reads != 1)
            {
                return;
            }

            _ = Interlocked.Increment(ref _blocked);
            _release.Wait();
        }
    }
}

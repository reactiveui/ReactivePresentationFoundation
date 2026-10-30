// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json.Nodes;

namespace RPF.Sdk.Tests;

/// <summary>Checks incomplete history and raw merge parent provenance.</summary>
public sealed partial class AgentWorkTests
{
    /// <summary>A receipt carried from a merge's second parent cannot acquire later implementation ancestry.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task LegacyCheckpointRequiresIntroductionAcrossEveryRawMergeParent()
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var root = fixture.First;
            var queuePath = Path.Combine(root, QueueDirectory, QueueFile);
            var baseline = Git(root, RemoteRevision, RemoteHead);
            var implementation = Git(root, "commit-tree", Git(root, RemoteRevision, "HEAD^{tree}"), "-p", baseline, "-m", "test: later implementation");
            _ = Git(root, "switch", "-c", "receipt-side");
            var receipt = MigrationReceipt(implementation);
            var queue = JsonNode.Parse(await File.ReadAllTextAsync(queuePath))!.AsObject();
            queue[ItemsKey]![0]![HistoricalCheckpointKey] = receipt.DeepClone();
            await File.WriteAllTextAsync(queuePath, queue.ToJsonString());
            CommitRemoteFixture(root);
            var side = Git(root, RemoteRevision, RemoteHead);
            _ = Git(root, "switch", RemoteBranch);
            _ = Git(root, "merge", "--no-ff", implementation, "-m", "test: merge implementation");
            var first = Git(root, RemoteRevision, RemoteHead);
            var merge = Git(root, "commit-tree", Git(root, RemoteRevision, $"{side}^{{tree}}"), "-p", first, "-p", side, "-m", "test: carry side receipt");
            _ = Git(root, "reset", "--hard", merge);
            var firstQueue = JsonNode.Parse(Git(root, "show", $"{merge}^1:{PublishedQueuePath}"))!;
            var secondQueue = JsonNode.Parse(Git(root, "show", $"{merge}^2:{PublishedQueuePath}"))!;
            await Assert.That(firstQueue[ItemsKey]![0]![HistoricalCheckpointKey]).IsNull();
            await Assert.That(JsonNode.DeepEquals(secondQueue[ItemsKey]![0]![HistoricalCheckpointKey], receipt)).IsTrue();
            queue[ItemsKey]![0]![HistoricalCheckpointKey] = null;
            await File.WriteAllTextAsync(queuePath, queue.ToJsonString());
            CommitRemoteFixture(root);
            _ = Git(root, RemotePush, RemoteName, RemotePushTarget);
            await VerifyUnprovenHistoryFailsClosed(root, fixture.Root, receipt);

            // A later explicit reintroduction after absence is a distinct publication.
            queue[ItemsKey]![0]![HistoricalCheckpointKey] = receipt.DeepClone();
            await File.WriteAllTextAsync(queuePath, queue.ToJsonString());
            CommitRemoteFixture(root);
            queue[ItemsKey]![0]![HistoricalCheckpointKey] = null;
            await File.WriteAllTextAsync(queuePath, queue.ToJsonString());
            CommitRemoteFixture(root);
            _ = Git(root, RemotePush, RemoteName, RemotePushTarget);
            var (work, statePath, original) = WriteMigrationState(root, fixture.Root, receipt, MigrationCheckpointsKey);
            await Assert.That(work.Execute(RemoteListCommand)[MigrationReconciliationKey]).IsNull();
            await Assert.That(await File.ReadAllTextAsync(statePath)).IsEqualTo(original);
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>A later log failure cannot turn an early exact witness into successful reconciliation.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task LegacyCheckpointRejectsHistoryThatFailsAfterWitness()
    {
        const int objectPrefixLength = 2;
        var fixture = CreateRemoteFixture();
        try
        {
            var root = fixture.First;
            var queuePath = Path.Combine(root, QueueDirectory, QueueFile);
            var implementation = Git(root, RemoteRevision, RemoteHead);
            var oldest = Git(root, "rev-list", "--max-parents=0", RemoteHead);
            var receipt = MigrationReceipt(implementation);
            var queue = JsonNode.Parse(await File.ReadAllTextAsync(queuePath))!.AsObject();
            queue[ItemsKey]![0]![HistoricalCheckpointKey] = receipt.DeepClone();
            await File.WriteAllTextAsync(queuePath, queue.ToJsonString());
            CommitRemoteFixture(root);
            queue[ItemsKey]![0]![HistoricalCheckpointKey] = null;
            await File.WriteAllTextAsync(queuePath, queue.ToJsonString());
            CommitRemoteFixture(root);
            _ = Git(root, RemotePush, RemoteName, RemotePushTarget);
            var (work, statePath, original) = WriteMigrationState(root, fixture.Root, receipt, MigrationCheckpointsKey);
            await Assert.That(work.Execute(RemoteListCommand)[MigrationReconciliationKey]).IsNull();

            var objectPath = Path.Combine(root, ".git", "objects", oldest[..objectPrefixLength], oldest[objectPrefixLength..]);
            await Assert.That(File.Exists(objectPath)).IsTrue();
            File.SetAttributes(objectPath, FileAttributes.Normal);
            File.Delete(objectPath);
            await Assert.That(Rejected(() => Git(root, "cat-file", "-e", oldest))).IsTrue();
            await Assert.That(work.Execute(RemoteListCommand)[MigrationReconciliationKey]).IsNotNull();
            await Assert.That(Rejected(() => work.Execute(PrepareCommand, ClaimCommand, SecondOwner, RemoteDisjointId))).IsTrue();
            await Assert.That(await File.ReadAllTextAsync(statePath)).IsEqualTo(original);
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }
}

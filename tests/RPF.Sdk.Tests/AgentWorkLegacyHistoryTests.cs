// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json.Nodes;
using RPF.BuildTools;

namespace RPF.Sdk.Tests;

/// <summary>Checks exact historical witnesses for superseded private legacy receipts.</summary>
public sealed partial class AgentWorkTests
{
    /// <summary>Historical checkpoint field.</summary>
    private const string HistoricalCheckpointKey = "lastCheckpoint";

    /// <summary>A superseded receipt is reconciled only when its complete value was actually published.</summary>
    /// <param name="publishedExactly">Whether the private receipt exactly matches a historical publication.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task LegacyCheckpointRequiresExactAuthorityHistoryWitness(bool publishedExactly)
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var implementation = Git(fixture.First, RemoteRevision, RemoteHead);
            var authority = RemoteWork(fixture.First);
            var (historical, current) = PublishSupersededCheckpoints(authority, implementation);
            await Assert.That(JsonNode.DeepEquals(current, historical)).IsFalse();
            await Assert.That(current[RemoteCommitKey]!.GetValue<string>()).IsEqualTo(implementation);
            await Assert.That(historical[RemoteCommitKey]!.GetValue<string>()).IsEqualTo(implementation);
            if (!publishedExactly)
            {
                historical["summary"] = "never published receipt with the same implementation SHA";
            }

            var shared = Path.Combine(fixture.Root, "checkpoint-legacy-ledger");
            _ = Directory.CreateDirectory(shared);
            var state = new JsonObject
            {
                [RemoteClaimsKey] = new JsonObject(),
                ["completed"] = new JsonObject(),
                ["checkpoints"] = new JsonObject { [RemoteFirstId] = historical },
            };
            var statePath = Path.Combine(shared, "state.json");
            var originalState = state.ToJsonString();
            await File.WriteAllTextAsync(statePath, originalState);
            var work = new AgentWork(fixture.First, shared, RemoteName, RemoteBranch);
            if (!publishedExactly)
            {
                await Assert.That(Rejected(() => work.Execute(
                    PrepareCommand,
                    ClaimCommand,
                    SecondOwner,
                    RemoteDisjointId))).IsTrue();
                await Assert.That(work.Execute(RemoteListCommand)["reconciliationRequired"]).IsNotNull();
                await Assert.That(authority.Execute(RemoteListCommand)[ItemsKey]![2]![RemoteClaimKey]).IsNull();
                await Assert.That(await File.ReadAllTextAsync(statePath)).IsEqualTo(originalState);
                return;
            }

            var proposal = work.Execute(PrepareCommand, ClaimCommand, SecondOwner, RemoteDisjointId);
            var publication = PublishProposal(fixture.First, proposal);
            _ = work.Execute(ConfirmCommand, proposal[OperationIdKey]!.GetValue<string>(), publication);
            var visible = work.Execute(RemoteListCommand);
            await Assert.That(visible["reconciliationRequired"]).IsNull();
            await Assert.That(visible[ItemsKey]![2]![RemoteClaimKey]![RemoteOwnerKey]!.GetValue<string>())
                .IsEqualTo(SecondOwner);
            await Assert.That(JsonNode.DeepEquals(visible[ItemsKey]![0]![HistoricalCheckpointKey], current)).IsTrue();
            await Assert.That(await File.ReadAllTextAsync(statePath)).IsEqualTo(originalState);
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Old published checkpoints require exact receipts and implementation ancestry at publication.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task LegacyCheckpointBeyondHistoryWindowRequiresPublicationAncestry()
    {
        const int newerQueueCommits = 128;
        var fixture = CreateRemoteFixture();
        try
        {
            var root = fixture.First;
            var queuePath = Path.Combine(root, QueueDirectory, QueueFile);
            var baseline = Git(root, RemoteRevision, RemoteHead);
            var unrelatedImplementation = Git(root, "commit-tree", Git(root, RemoteRevision, "HEAD^{tree}"), "-p", baseline, "-m", "test: separate implementation");
            var invalidReceipt = MigrationReceipt(unrelatedImplementation);
            var queue = JsonNode.Parse(await File.ReadAllTextAsync(queuePath))!.AsObject();
            queue[ItemsKey]![0]![HistoricalCheckpointKey] = invalidReceipt.DeepClone();
            await File.WriteAllTextAsync(queuePath, queue.ToJsonString());
            CommitRemoteFixture(root);

            // This later merge makes the implementation an ancestor of authority,
            // but it was not an ancestor of the checkpoint publication itself.
            _ = Git(root, "merge", "--no-ff", unrelatedImplementation, "-m", "test: merge later implementation");
            var mergedParent = JsonNode.Parse(Git(root, "show", $"HEAD^1:{PublishedQueuePath}"))!;
            await Assert.That(JsonNode.DeepEquals(mergedParent[ItemsKey]![0]![HistoricalCheckpointKey], invalidReceipt)).IsTrue();
            queue["fixtureHistorySequence"] = -1;
            await File.WriteAllTextAsync(queuePath, queue.ToJsonString());
            CommitRemoteFixture(root);
            var validReceipt = MigrationReceipt(baseline);
            validReceipt[MigrationSummaryKey] = "independently published exact checkpoint";
            queue[ItemsKey]![0]![HistoricalCheckpointKey] = validReceipt.DeepClone();
            await File.WriteAllTextAsync(queuePath, queue.ToJsonString());
            CommitRemoteFixture(root);
            var publication = Git(root, RemoteRevision, RemoteHead);

            queue[ItemsKey]![0]![HistoricalCheckpointKey] = null;
            for (var index = 0; index < newerQueueCommits; index++)
            {
                queue["fixtureHistorySequence"] = index;
                await File.WriteAllTextAsync(queuePath, queue.ToJsonString());
                CommitRemoteFixture(root);
            }

            _ = Git(root, RemotePush, RemoteName, RemotePushTarget);
            var recent = Git(root, "log", "--format=%H", "--max-count=128", RemoteHead, "--", PublishedQueuePath);
            await Assert.That(recent.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Contains(publication, StringComparer.Ordinal)).IsFalse();

            var (work, statePath, original) = WriteMigrationState(root, fixture.Root, validReceipt, MigrationCheckpointsKey);
            await Assert.That(work.Execute(RemoteListCommand)[MigrationReconciliationKey]).IsNull();
            var proposal = work.Execute(PrepareCommand, ClaimCommand, SecondOwner, RemoteDisjointId);
            await Assert.That(proposal[OwnershipGrantedKey]!.GetValue<bool>()).IsFalse();
            await Assert.That(await File.ReadAllTextAsync(statePath)).IsEqualTo(original);

            await VerifyShallowHistoryFailsClosed(fixture.Root, fixture.Remote, validReceipt);

            var forged = validReceipt.DeepClone().AsObject();
            forged[MigrationSummaryKey] = "never published";
            await VerifyUnprovenHistoryFailsClosed(root, fixture.Root, forged);
            await VerifyUnprovenHistoryFailsClosed(root, fixture.Root, invalidReceipt);
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Checks that unproven evidence blocks preparation and preserves the ledger.</summary>
    /// <param name="root">The inspecting checkout.</param>
    /// <param name="fixture">The isolated fixture root.</param>
    /// <param name="receipt">The unproven receipt.</param>
    /// <returns>The asynchronous verification.</returns>
    private static async Task VerifyUnprovenHistoryFailsClosed(string root, string fixture, JsonObject receipt)
    {
        var (work, statePath, original) = WriteMigrationState(root, fixture, receipt, MigrationCheckpointsKey);
        await Assert.That(work.Execute(RemoteListCommand)[MigrationReconciliationKey]).IsNotNull();
        await Assert.That(Rejected(() => work.Execute(PrepareCommand, ClaimCommand, SecondOwner, RemoteDisjointId))).IsTrue();
        await Assert.That(await File.ReadAllTextAsync(statePath)).IsEqualTo(original);
    }

    /// <summary>Checks that a real shallow clone cannot prove an unavailable historical receipt.</summary>
    /// <param name="root">The isolated fixture root.</param>
    /// <param name="remote">The isolated remote repository.</param>
    /// <param name="receipt">The published historical receipt.</param>
    /// <returns>The asynchronous verification.</returns>
    private static async Task VerifyShallowHistoryFailsClosed(string root, string remote, JsonObject receipt)
    {
        var shallow = Path.Combine(root, "shallow-clone");
        _ = Git(root, RemoteClone, "--depth", "1", new Uri(remote).AbsoluteUri, shallow);
        await Assert.That(Git(shallow, RemoteRevision, "--is-shallow-repository")).IsEqualTo("true");
        var (work, statePath, original) = WriteMigrationState(shallow, Path.Combine(root, "shallow-ledger"), receipt, MigrationCheckpointsKey);
        await Assert.That(work.Execute(RemoteListCommand)[MigrationReconciliationKey]).IsNotNull();
        await Assert.That(Rejected(() => work.Execute(PrepareCommand, ClaimCommand, SecondOwner, RemoteDisjointId))).IsTrue();
        await Assert.That(await File.ReadAllTextAsync(statePath)).IsEqualTo(original);
    }

    /// <summary>Publishes distinct historical and current receipts for the same implementation SHA.</summary>
    /// <param name="authority">The explicit fixture publication operator.</param>
    /// <param name="implementation">The previously published implementation SHA.</param>
    /// <returns>The exact historical and superseding receipt values.</returns>
    private static (JsonNode Historical, JsonNode Current) PublishSupersededCheckpoints(
        RemoteFixtureCoordinator authority,
        string implementation)
    {
        var claim = authority.Execute(ClaimCommand, FirstOwner, RemoteFirstId);
        var token = claim[RemoteClaimKey]![TokenKey]!.GetValue<string>();
        _ = authority.Execute(
            RemoteCheckpoint,
            FirstOwner,
            RemoteFirstId,
            token,
            implementation,
            "first published checkpoint",
            RemoteTestEvidence,
            "first remaining action");
        var historical = authority.Execute(RemoteListCommand)[ItemsKey]![0]![HistoricalCheckpointKey]!.DeepClone();
        _ = authority.Execute(
            RemoteCheckpoint,
            FirstOwner,
            RemoteFirstId,
            token,
            implementation,
            "superseding published checkpoint",
            RemoteTestEvidence,
            "later remaining action");
        var current = authority.Execute(RemoteListCommand)[ItemsKey]![0]![HistoricalCheckpointKey]!;
        return (historical, current);
    }
}

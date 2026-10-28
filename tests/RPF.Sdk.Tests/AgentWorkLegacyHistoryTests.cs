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

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using RPF.BuildTools;

namespace RPF.Sdk.Tests;

/// <summary>Checks explicit migration evidence without rewriting attestations or granting ownership.</summary>
public sealed partial class AgentWorkTests
{
    /// <summary>The collection of legacy completion receipts.</summary>
    private const string MigrationCompletedKey = "completed";

    /// <summary>The collection of legacy checkpoint receipts.</summary>
    private const string MigrationCheckpointsKey = "checkpoints";

    /// <summary>The reconciliation diagnostic field.</summary>
    private const string MigrationReconciliationKey = "reconciliationRequired";

    /// <summary>The receipt summary field.</summary>
    private const string MigrationSummaryKey = "summary";

    /// <summary>The receipt test evidence field.</summary>
    private const string MigrationTestsKey = "tests";

    /// <summary>The nested fixture metadata field.</summary>
    private const string MigrationNestedKey = "nested";

    /// <summary>The receipt timestamp field.</summary>
    private const string MigrationRecordedKey = "recordedUtc";

    /// <summary>The malformed receipt value used by the type validation case.</summary>
    private const int MigrationInvalidSummaryValue = 17;

    /// <summary>The source branch evidence field.</summary>
    private const string MigrationSourceBranchKey = "sourceBranch";

    /// <summary>The source publication evidence field.</summary>
    private const string MigrationSourcePublicationKey = "sourcePublication";

    /// <summary>The current capability owner.</summary>
    private const string MigrationCurrentOwner = "current-owner";

    /// <summary>The local clone missing historical objects.</summary>
    private const string MigrationMissingObjects = "missing-objects";

    /// <summary>Only explicit-zone instants in receipt timestamp fields may compare equivalently.</summary>
    /// <param name="localTime">The legacy timestamp.</param>
    /// <param name="publishedTime">The published timestamp.</param>
    /// <param name="matches">Whether the receipt may reconcile.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments("2026-10-28T21:19:33.8158517+00:00", "2026-10-28T21:19:33.8158517Z", true)]
    [Arguments("2026-10-28T22:19:33.8158517+01:00", "2026-10-28T21:19:33.8158517Z", true)]
    [Arguments("2026-10-28T21:19:33.8158517+00:00", "2026-10-28T21:19:33.8158518Z", false)]
    [Arguments("2026-10-28T21:19:33", "2026-10-28T21:19:33Z", false)]
    [Arguments("2026-10-28T21:19:33", "2026-10-28T21:19:33", false)]
    [Arguments("2026-10-28 21:19:33Z", "2026-10-28T21:19:33Z", false)]
    [Arguments("2026-10-28T21:19:33+0000", "2026-10-28T21:19:33Z", false)]
    [Arguments("2026-10-28T21:19:33.Z", "2026-10-28T21:19:33Z", false)]
    [Arguments("2026-10-28T21:19:33.1Z", "2026-10-28T21:19:33.1000000+00:00", true)]
    [Arguments("invalid", "invalid", false)]
    public async Task MigrationReceiptTimestampEquivalenceIsStrict(string localTime, string publishedTime, bool matches)
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var queuePath = Path.Combine(fixture.First, QueueDirectory, QueueFile);
            var queue = JsonNode.Parse(await File.ReadAllTextAsync(queuePath))!.AsObject();
            var receipt = MigrationReceipt(Git(fixture.First, RemoteRevision, RemoteHead));
            receipt["completedUtc"] = publishedTime;
            queue[ItemsKey]![0]!["completion"] = receipt.DeepClone();
            queue[ItemsKey]![0]![StatusKey] = "complete";
            await File.WriteAllTextAsync(queuePath, queue.ToJsonString());
            CommitRemoteFixture(fixture.First);
            _ = Git(fixture.First, RemotePush, RemoteName, RemotePushTarget);
            receipt["completedUtc"] = localTime;
            var (work, statePath, original) = WriteMigrationState(fixture.First, fixture.Root, receipt, MigrationCompletedKey);
            await Assert.That(work.Execute(RemoteListCommand)[MigrationReconciliationKey] is null).IsEqualTo(matches);
            await Assert.That(await File.ReadAllTextAsync(statePath)).IsEqualTo(original);
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Changing any non-timestamp attestation or its structure fails reconciliation.</summary>
    /// <param name="field">The altered field.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(RemoteCommitKey)]
    [Arguments(MigrationSummaryKey)]
    [Arguments(MigrationTestsKey)]
    [Arguments(RemoteOwnerKey)]
    [Arguments("nextActions")]
    [Arguments("extra")]
    [Arguments("removed")]
    [Arguments("type")]
    [Arguments(MigrationNestedKey)]
    public async Task MigrationReceiptRejectsEveryOtherDifference(string field)
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var receipt = MigrationReceipt(Git(fixture.First, RemoteRevision, RemoteHead));
            var queuePath = Path.Combine(fixture.First, QueueDirectory, QueueFile);
            var queue = JsonNode.Parse(await File.ReadAllTextAsync(queuePath))!.AsObject();
            queue[ItemsKey]![0]![HistoricalCheckpointKey] = receipt.DeepClone();
            await File.WriteAllTextAsync(queuePath, queue.ToJsonString());
            CommitRemoteFixture(fixture.First);
            _ = Git(fixture.First, RemotePush, RemoteName, RemotePushTarget);
            if (field == "removed")
            {
                _ = receipt.Remove(MigrationSummaryKey);
            }
            else if (field == "type")
            {
                receipt[MigrationSummaryKey] = MigrationInvalidSummaryValue;
            }
            else if (field == MigrationNestedKey)
            {
                receipt[MigrationNestedKey]![MigrationRecordedKey] = "2026-10-28T21:19:33Z";
            }
            else
            {
                receipt[field] = "altered attestation";
            }

            var (work, statePath, original) = WriteMigrationState(fixture.First, fixture.Root, receipt, MigrationCheckpointsKey);
            await Assert.That(work.Execute(RemoteListCommand)[MigrationReconciliationKey]).IsNotNull();
            await Assert.That(await File.ReadAllTextAsync(statePath)).IsEqualTo(original);
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Branch evidence is acknowledged separately and never confers implementation ancestry or ownership.</summary>
    /// <param name="fault">The provenance fault, or none for independently verified evidence.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments("none")]
    [Arguments("missing-branch")]
    [Arguments("wrong-branch")]
    [Arguments("missing-commit")]
    [Arguments("implementation-not-ancestor")]
    [Arguments("wrong-receipt")]
    [Arguments("wrong-task")]
    [Arguments("unlabeled")]
    [Arguments("no-evidence")]
    [Arguments(MigrationMissingObjects)]
    [Arguments("unpublished-receipt")]
    [Arguments("malformed-branch")]
    [Arguments("revision-expression")]
    [Arguments("extra-evidence-field")]
    [Arguments("replacement-receipt")]
    [Arguments("grafted-implementation")]
    public async Task MigrationCheckpointRequiresPinnedPublishedBranchProvenance(string fault)
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var (implementation, receipt) = await PublishMigrationProvenance(fixture.First, fault);
            const string token = "current-private-capability";
            var claim = new JsonObject
            {
                [RemoteOwnerKey] = MigrationCurrentOwner,
                ["tokenHash"] = Convert.ToHexString(SHA256.HashData("current-private-capability"u8)),
                ["scopes"] = new JsonArray("src/"),
                [RemoteExpiryKey] = TimeProvider.System.GetUtcNow().AddMinutes(RemoteLegacyMinutes).ToString("O"),
            };
            await PublishMigrationClaim(fixture.First, claim);
            var inspectionRoot = fault == MigrationMissingObjects ? fixture.Second : fixture.First;
            var (work, statePath, original) = WriteMigrationState(inspectionRoot, fixture.Root, receipt, MigrationCheckpointsKey, claim);
            var before = Git(fixture.Remote, RemoteRevision, RemoteHead);
            var refsBefore = Git(inspectionRoot, "for-each-ref", "--format=%(refname) %(objectname)");
            var fetchHeadPath = Path.Combine(inspectionRoot, ".git", "FETCH_HEAD");
            await File.WriteAllTextAsync(fetchHeadPath, "preserved fetch head marker\n");
            var shallowPath = Path.Combine(inspectionRoot, ".git", "shallow");
            var shallowExisted = File.Exists(shallowPath);
            var visible = work.Execute(RemoteListCommand);
            await Assert.That(visible[MigrationReconciliationKey] is null).IsEqualTo(fault is "none" or MigrationMissingObjects);
            await Assert.That(visible[ItemsKey]![0]![RemoteClaimKey]![RemoteOwnerKey]!.GetValue<string>()).IsEqualTo(MigrationCurrentOwner);
            await Assert.That(visible[ItemsKey]![0]![HistoricalCheckpointKey]).IsNull();
            await VerifyMigrationProvenanceOperations(work, fault, token, implementation);

            await Assert.That(await File.ReadAllTextAsync(statePath)).IsEqualTo(original);
            await Assert.That(Git(fixture.Remote, RemoteRevision, RemoteHead)).IsEqualTo(before);
            await Assert.That(Git(inspectionRoot, "for-each-ref", "--format=%(refname) %(objectname)")).IsEqualTo(refsBefore);
            await Assert.That(await File.ReadAllTextAsync(fetchHeadPath)).IsEqualTo("preserved fetch head marker\n");
            await Assert.That(File.Exists(shallowPath)).IsEqualTo(shallowExisted);
            var published = JsonNode.Parse(Git(fixture.Remote, "show", "main:.agents/work-items.json"))!;
            await Assert.That(JsonNode.DeepEquals(published[RemoteCoordinationKey]![RemoteClaimsKey]![RemoteFirstId], claim)).IsTrue();
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Checks that invalid provenance blocks historical operations while valid evidence permits renewal.</summary>
    /// <param name="work">The migration work item.</param>
    /// <param name="fault">The provenance fault.</param>
    /// <param name="token">The current private capability.</param>
    /// <param name="implementation">The historical implementation revision.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    private static async Task VerifyMigrationProvenanceOperations(AgentWork work, string fault, string token, string implementation)
    {
        await Assert.That(Rejected(() => work.Execute(PrepareCommand, RenewCommand, "historical-owner", RemoteFirstId, token))).IsTrue();
        await Assert.That(Rejected(() => work.Execute(
            PrepareCommand,
            RemoteCheckpoint,
            MigrationCurrentOwner,
            RemoteFirstId,
            token,
            implementation,
            "new checkpoint",
            MigrationTestsKey,
            "next"))).IsTrue();
        await VerifyCurrentOwnerRenewal(work, fault, token);
    }

    /// <summary>Publishes the historical witness and applies the requested provenance fault.</summary>
    /// <param name="root">The disposable publishing clone.</param>
    /// <param name="fault">The fault to introduce.</param>
    /// <returns>The original implementation revision and local receipt.</returns>
    private static async Task<(string Implementation, JsonObject Receipt)> PublishMigrationProvenance(string root, string fault)
    {
        var main = Git(root, RemoteRevision, RemoteHead);
        _ = Git(root, "switch", "-c", "historical");
        await File.WriteAllTextAsync(Path.Combine(root, RemoteSourceDirectory, RemoteImplementationFile), "historical implementation");
        CommitRemotePaths(root, RemoteImplementationPath);
        var implementation = Git(root, RemoteRevision, RemoteHead);
        var receipt = MigrationReceipt(implementation);
        if (fault == "grafted-implementation")
        {
            receipt[RemoteCommitKey] = Git(
                root,
                "-c",
                "user.name=Fixture",
                "-c",
                "user.email=fixture@example.invalid",
                "commit-tree",
                Git(root, RemoteRevision, "HEAD^{tree}"),
                "-m",
                "test: unrelated root");
        }

        var publication = await PublishMigrationHistory(root, receipt, fault);
        var evidence = new JsonObject
        {
            ["id"] = RemoteFirstId,
            ["classification"] = "historical-branch-checkpoint",
            [MigrationSourceBranchKey] = "historical",
            [MigrationSourcePublicationKey] = publication,
            [nameof(receipt)] = receipt.DeepClone(),
        };
        ApplyMigrationEvidenceFault(evidence, receipt, fault, main, publication);
        var queuePath = Path.Combine(root, QueueDirectory, QueueFile);
        var queue = JsonNode.Parse(await File.ReadAllTextAsync(queuePath))!.AsObject();
        queue[RemoteCoordinationKey] = new JsonObject
        {
            ["version"] = 1,
            [RemoteClaimsKey] = new JsonObject(),
            [MigrationCompletedKey] = new JsonObject(),
            [MigrationCheckpointsKey] = new JsonObject(),
        };
        if (fault != "no-evidence")
        {
            queue[RemoteCoordinationKey]!["legacyCheckpointEvidence"] = new JsonArray(evidence);
        }

        await File.WriteAllTextAsync(queuePath, queue.ToJsonString());
        return (implementation, receipt);
    }

    /// <summary>Records historical receipts and optional local replacement or graft metadata.</summary>
    /// <param name="root">The disposable historical clone.</param>
    /// <param name="receipt">The historical receipt, possibly changed for a replacement test.</param>
    /// <param name="fault">The fault to introduce.</param>
    /// <returns>The pinned historical publication.</returns>
    private static async Task<string> PublishMigrationHistory(string root, JsonObject receipt, string fault)
    {
        var queuePath = Path.Combine(root, QueueDirectory, QueueFile);
        var sourceQueue = JsonNode.Parse(await File.ReadAllTextAsync(queuePath))!.AsObject();
        sourceQueue[ItemsKey]![0]![HistoricalCheckpointKey] = receipt.DeepClone();
        await File.WriteAllTextAsync(queuePath, sourceQueue.ToJsonString());
        CommitRemoteFixture(root);
        var publication = Git(root, RemoteRevision, RemoteHead);
        string? replacement = null;
        _ = Git(root, RemotePush, RemoteName, "HEAD:historical");
        if (fault == "replacement-receipt")
        {
            receipt[MigrationTestsKey] = "forged replacement receipt";
            sourceQueue[ItemsKey]![0]![HistoricalCheckpointKey] = receipt.DeepClone();
            await File.WriteAllTextAsync(queuePath, sourceQueue.ToJsonString());
            CommitRemoteFixture(root);
            replacement = Git(root, RemoteRevision, RemoteHead);
            _ = Git(root, "reset", "--hard", publication);
        }

        if (fault == "grafted-implementation")
        {
            await File.WriteAllTextAsync(Path.Combine(root, ".git", "info", "grafts"), $"{publication} {receipt[RemoteCommitKey]!.GetValue<string>()}\n");
        }

        _ = Git(root, "switch", RemoteBranch);
        if (replacement is not null)
        {
            _ = Git(root, "replace", publication, replacement);
        }

        return publication;
    }

    /// <summary>Changes only the witness fields needed by each invalid provenance scenario.</summary>
    /// <param name="evidence">The witness to change.</param>
    /// <param name="receipt">The private legacy receipt.</param>
    /// <param name="fault">The requested fault.</param>
    /// <param name="main">The original main revision.</param>
    /// <param name="publication">The historical publication revision.</param>
    private static void ApplyMigrationEvidenceFault(JsonObject evidence, JsonObject receipt, string fault, string main, string publication)
    {
        var mutations = new Dictionary<string, Action>(StringComparer.Ordinal)
        {
            ["missing-branch"] = () => evidence[MigrationSourceBranchKey] = "missing",
            ["wrong-branch"] = () => evidence[MigrationSourceBranchKey] = RemoteBranch,
            ["missing-commit"] = () => evidence[MigrationSourcePublicationKey] = new string('0', ShaLength),
            ["implementation-not-ancestor"] = () => evidence[MigrationSourcePublicationKey] = main,
            ["wrong-receipt"] = () => evidence[nameof(receipt)]![MigrationTestsKey] = "forged evidence",
            ["wrong-task"] = () => evidence["id"] = RemoteOverlapId,
            ["unlabeled"] = () => evidence.Remove("classification"),
            ["unpublished-receipt"] = () =>
            {
                receipt[MigrationTestsKey] = "never published";
                evidence[nameof(receipt)] = receipt.DeepClone();
            },
            ["malformed-branch"] = () => evidence[MigrationSourceBranchKey] = "../bad",
            ["revision-expression"] = () => evidence[MigrationSourcePublicationKey] = $"{publication}^",
            ["extra-evidence-field"] = () => evidence[TokenKey] = "untrusted-capability",
        };
        if (!mutations.TryGetValue(fault, out var mutate))
        {
            return;
        }

        mutate();
    }

    /// <summary>Verifies that valid historical evidence permits renewal without granting ownership.</summary>
    /// <param name="work">The migration work item.</param>
    /// <param name="fault">The provenance fault.</param>
    /// <param name="token">The current private capability.</param>
    /// <returns>The asynchronous verification.</returns>
    private static async Task VerifyCurrentOwnerRenewal(AgentWork work, string fault, string token)
    {
        if (fault is not ("none" or MigrationMissingObjects))
        {
            return;
        }

        // Verified migration permits a current owner operation but prepare still grants no ownership.
        var renewal = work.Execute(PrepareCommand, RenewCommand, MigrationCurrentOwner, RemoteFirstId, token);
        await Assert.That(renewal[OwnershipGrantedKey]!.GetValue<bool>()).IsFalse();
        await Assert.That(renewal[PublicationKey]!["content"]!.GetValue<string>().Contains(token, StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Publishes the current capability alongside the prepared historical evidence.</summary>
    /// <param name="root">The disposable publishing clone.</param>
    /// <param name="claim">The capability that must survive migration unchanged.</param>
    /// <returns>The asynchronous publication.</returns>
    private static async Task PublishMigrationClaim(string root, JsonObject claim)
    {
        var queuePath = Path.Combine(root, QueueDirectory, QueueFile);
        var queue = JsonNode.Parse(await File.ReadAllTextAsync(queuePath))!.AsObject();
        queue[RemoteCoordinationKey]![RemoteClaimsKey]![RemoteFirstId] = claim.DeepClone();
        await File.WriteAllTextAsync(queuePath, queue.ToJsonString());
        CommitRemoteFixture(root);
        _ = Git(root, RemotePush, RemoteName, RemotePushTarget);
    }

    /// <summary>Creates a receipt with an exact nested timestamp that must never be normalized.</summary>
    /// <param name="commit">The attested implementation revision.</param>
    /// <returns>The exact legacy receipt.</returns>
    private static JsonObject MigrationReceipt(string commit) => new()
    {
        [nameof(commit)] = commit, [MigrationSummaryKey] = "original summary", [MigrationTestsKey] = "exact scoped evidence",
        [RemoteOwnerKey] = "historical-owner", ["nextActions"] = "original remaining actions",
        [MigrationRecordedKey] = "2026-10-28T21:19:33+00:00",
        [MigrationNestedKey] = new JsonObject { [MigrationRecordedKey] = "2026-10-28T21:19:33+00:00" },
    };

    /// <summary>Writes only an isolated legacy fixture and preserves its exact bytes throughout observation.</summary>
    /// <param name="root">The clone inspected by the coordination instance.</param>
    /// <param name="fixture">The disposable fixture root.</param>
    /// <param name="receipt">The legacy receipt.</param>
    /// <param name="collection">The legacy receipt collection.</param>
    /// <param name="preservedClaim">The optional claim preserved alongside the receipt.</param>
    /// <returns>The instance, ledger path and original ledger bytes as text.</returns>
    private static (AgentWork Work, string StatePath, string Original) WriteMigrationState(string root, string fixture, JsonObject receipt, string collection, JsonObject? preservedClaim = null)
    {
        var shared = Path.Combine(fixture, "migration-ledger");
        _ = Directory.CreateDirectory(shared);
        var state = new JsonObject
        {
            [RemoteClaimsKey] = new JsonObject(), [MigrationCompletedKey] = new JsonObject(), [MigrationCheckpointsKey] = new JsonObject(),
        };
        state[collection]![RemoteFirstId] = receipt.DeepClone();
        if (preservedClaim is not null)
        {
            state[RemoteClaimsKey]![RemoteFirstId] = preservedClaim.DeepClone();
        }

        var original = $"  {state.ToJsonString()}\n";
        var path = Path.Combine(shared, "state.json");
        File.WriteAllText(path, original);
        return (new AgentWork(root, shared, RemoteName, RemoteBranch), path, original);
    }
}

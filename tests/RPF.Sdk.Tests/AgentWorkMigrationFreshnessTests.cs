// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using RPF.BuildTools;

namespace RPF.Sdk.Tests;

/// <summary>Requires authority freshness after delayed historical provenance validation.</summary>
public sealed partial class AgentWorkTests
{
    /// <summary>A release and reclaim during legacy validation cannot grant stale ownership or retire a ledger entry.</summary>
    /// <param name="command">The transition whose confirmation is delayed.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(RenewCommand)]
    [Arguments(RemoteRelease)]
    public async Task MigrationConfirmationRechecksAuthorityAfterDelayedLegacyValidation(string command)
    {
        const int confirmationTimeoutSeconds = 30;
        var fixture = CreateRemoteFixture();
        using var clock = new MigrationConfirmationClock();
        Task<bool>? confirmation = null;
        try
        {
            var first = RemoteWork(fixture.First).Execute(ClaimCommand, FirstOwner, RemoteFirstId);
            var token = first[RemoteClaimKey]![TokenKey]!.GetValue<string>();
            var receipt = await PublishUnrelatedMigrationEvidence(fixture.First);
            var shared = Path.Combine(fixture.Root, "delayed-legacy-ledger");
            _ = Directory.CreateDirectory(shared);
            var statePath = Path.Combine(shared, "state.json");
            var original = "  " + new JsonObject
            {
                ["claims"] = new JsonObject { [RemoteFirstId] = first[RemoteClaimKey]!.DeepClone() },
                ["completed"] = new JsonObject(),
                ["checkpoints"] = new JsonObject { [RemoteDisjointId] = receipt.DeepClone() },
                ["preservedMetadata"] = "exact legacy evidence",
            }.ToJsonString() + "\n";
            await File.WriteAllTextAsync(statePath, original);
            var work = new AgentWork(fixture.First, shared, RemoteName, RemoteBranch, clock);
            var prepared = work.Execute(PrepareCommand, command, FirstOwner, RemoteFirstId, token);
            var publication = PublishProposal(fixture.First, prepared);

            // The fifth clock read snapshots time for final legacy validation. At this
            // boundary the old implementation had already checked authority freshness.
            // Holding here models arbitrarily slow provenance Git calls without sleeps
            // or process-global transport overrides.
            clock.DelayOnFifthRead();
            confirmation = Task.Run(() => Rejected(() => work.Execute(ConfirmCommand, prepared[OperationIdKey]!.GetValue<string>(), publication)));
            await clock.Reached.WaitAsync(TimeSpan.FromSeconds(confirmationTimeoutSeconds));
            var second = RemoteWork(fixture.Second);
            if (command == RenewCommand)
            {
                _ = second.Execute(RemoteRelease, FirstOwner, RemoteFirstId, token);
            }

            var replacement = second.Execute(ClaimCommand, SecondOwner, RemoteFirstId);
            var authority = Git(fixture.Remote, RemoteRevision, RemoteHead);
            clock.Resume();
            await Assert.That(await confirmation.WaitAsync(TimeSpan.FromSeconds(confirmationTimeoutSeconds))).IsTrue();
            await Assert.That(await File.ReadAllTextAsync(statePath)).IsEqualTo(original);
            await Assert.That(Git(fixture.Remote, RemoteRevision, RemoteHead)).IsEqualTo(authority);
            var queue = JsonNode.Parse(Git(fixture.Remote, "show", "main:.agents/work-items.json"))!;
            await Assert.That(queue[RemoteCoordinationKey]![RemoteClaimsKey]![RemoteFirstId]![RemoteOwnerKey]!.GetValue<string>()).IsEqualTo(SecondOwner);
            await Assert.That(CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(replacement[RemoteClaimKey]![TokenKey]!.GetValue<string>()), Encoding.UTF8.GetBytes(token))).IsFalse();
            await Assert.That(JsonNode.DeepEquals(queue[RemoteCoordinationKey]!["legacyCheckpointEvidence"]![0]![nameof(receipt)], receipt)).IsTrue();
        }
        finally
        {
            clock.Resume();
            if (confirmation is not null)
            {
                _ = await confirmation.WaitAsync(TimeSpan.FromSeconds(confirmationTimeoutSeconds));
            }

            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Publishes a divergent historical witness for a task unrelated to the confirmed capability.</summary>
    /// <param name="root">The disposable clone to publish from.</param>
    /// <returns>The exact published receipt.</returns>
    private static async Task<JsonObject> PublishUnrelatedMigrationEvidence(string root)
    {
        _ = Git(root, "fetch", RemoteName, RemoteBranch);
        _ = Git(root, "reset", "--hard", "origin/main");
        _ = Git(root, "switch", "-c", "historical-delay");
        await File.WriteAllTextAsync(Path.Combine(root, "src", "implementation.txt"), "historical-only implementation");
        CommitRemotePaths(root, RemoteImplementationPath);
        var receipt = MigrationReceipt(Git(root, RemoteRevision, RemoteHead));
        var path = Path.Combine(root, QueueDirectory, QueueFile);
        var queue = JsonNode.Parse(await File.ReadAllTextAsync(path))!.AsObject();
        queue[ItemsKey]![2]!["lastCheckpoint"] = receipt.DeepClone();
        await File.WriteAllTextAsync(path, queue.ToJsonString());
        CommitRemoteFixture(root);
        var publication = Git(root, RemoteRevision, RemoteHead);
        _ = Git(root, "push", RemoteName, "HEAD:historical-delay");
        _ = Git(root, "switch", RemoteBranch);
        queue = JsonNode.Parse(await File.ReadAllTextAsync(path))!.AsObject();
        queue[RemoteCoordinationKey]!["legacyCheckpointEvidence"] = new JsonArray(new JsonObject
        {
            ["id"] = RemoteDisjointId, ["classification"] = "historical-branch-checkpoint",
            ["sourceBranch"] = "historical-delay", ["sourcePublication"] = publication, [nameof(receipt)] = receipt.DeepClone(),
        });
        await File.WriteAllTextAsync(path, queue.ToJsonString());
        CommitRemoteFixture(root);
        _ = Git(root, RemotePush, RemoteName, RemotePushTarget);
        return receipt;
    }

    /// <summary>A per-instance deterministic delay at the final legacy validation boundary.</summary>
    private sealed class MigrationConfirmationClock : TimeProvider, IDisposable
    {
        /// <summary>Maximum wait for the fixture to resume validation.</summary>
        private const int ResumeTimeoutSeconds = 45;

        /// <summary>The final validation time read.</summary>
        private const int ValidationReadNumber = 5;

        /// <summary>Releases validation after competing publication.</summary>
        private readonly ManualResetEventSlim _resume = new(false);

        /// <summary>Signals that validation reached the selected read.</summary>
        private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>The number of reads before validation pauses.</summary>
        private int _remaining = -1;

        /// <summary>Gets the signal that validation has paused.</summary>
        internal Task Reached => _reached.Task;

        /// <inheritdoc/>
        public override DateTimeOffset GetUtcNow()
        {
            if (Interlocked.Decrement(ref _remaining) == 0)
            {
                _reached.SetResult();
                if (!_resume.Wait(TimeSpan.FromSeconds(ResumeTimeoutSeconds)))
                {
                    throw new TimeoutException("Fixture did not resume delayed legacy validation.");
                }
            }

            return System.GetUtcNow();
        }

        /// <inheritdoc/>
        public void Dispose() => _resume.Dispose();

        /// <summary>Arms the delay at the final validation read.</summary>
        internal void DelayOnFifthRead() => Volatile.Write(ref _remaining, ValidationReadNumber);

        /// <summary>Allows validation to continue.</summary>
        internal void Resume() => _resume.Set();
    }
}

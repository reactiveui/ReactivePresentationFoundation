// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using RPF.BuildTools;

namespace RPF.Sdk.Tests;

/// <summary>Changes real disposable Git authority after staging and before its final observation.</summary>
public sealed partial class AgentWorkTests
{
    /// <summary>The temporary ledger file pattern observed at the staging boundary.</summary>
    private const string StagedLedgerPattern = "state.json.*.tmp";

    /// <summary>A competing published capability rejects staged reconciliation without changing any private ledger bytes.</summary>
    /// <param name="command">The transition whose ledger replacement is staged.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(RemoteCheckpoint)]
    [Arguments(RemoteRelease)]
    public async Task MigrationConfirmationRejectsAuthorityChangeWhileLedgerIsStaged(string command)
    {
        const int confirmationTimeoutSeconds = 30;
        var fixture = CreateRemoteFixture();
        Task<(bool ReturnedReceipt, bool AuthorityChanged)>? confirmation = null;
        using var clock = new StagedAuthorityClock();
        try
        {
            var implementation = Git(fixture.First, RemoteRevision, RemoteHead);
            var first = RemoteWork(fixture.First).Execute(ClaimCommand, FirstOwner, RemoteFirstId);
            var token = first[RemoteClaimKey]![TokenKey]!.GetValue<string>();
            var shared = Path.Combine(fixture.Root, "staged-authority-ledger");
            _ = Directory.CreateDirectory(shared);
            var statePath = Path.Combine(shared, "state.json");
            var original = StagedAuthorityLedger(first);
            await File.WriteAllBytesAsync(statePath, original);
            var work = new AgentWork(fixture.First, shared, RemoteName, RemoteBranch, clock);
            var prepared = command == RemoteCheckpoint
                ? work.Execute(PrepareCommand, command, FirstOwner, RemoteFirstId, token, implementation, RemoteDone, RemoteTestEvidence, RemoteContinue)
                : work.Execute(PrepareCommand, command, FirstOwner, RemoteFirstId, token);
            var publication = PublishProposal(fixture.First, prepared);
            clock.Arm(shared);
            confirmation = Task.Run(() => ConfirmStagedAuthority(work, prepared[OperationIdKey]!.GetValue<string>(), publication));
            await clock.Reached.WaitAsync(TimeSpan.FromSeconds(confirmationTimeoutSeconds));

            // The barrier observes a closed, flushed temporary ledger, not a guessed
            // read count. The original is still intact while another clone publishes.
            var temporary = Directory.GetFiles(shared, StagedLedgerPattern);
            await Assert.That(temporary.Length).IsEqualTo(1);
            await Assert.That((await File.ReadAllBytesAsync(statePath)).SequenceEqual(original)).IsTrue();
            await Assert.That((await File.ReadAllBytesAsync(temporary[0])).SequenceEqual(original)).IsFalse();
            var second = RemoteWork(fixture.Second);
            if (command == RemoteCheckpoint)
            {
                _ = second.Execute(RemoteRelease, FirstOwner, RemoteFirstId, token);
            }

            var replacement = second.Execute(ClaimCommand, SecondOwner, RemoteFirstId);
            var authority = Git(fixture.Remote, RemoteRevision, RemoteHead);
            await Assert.That(authority == publication).IsFalse();
            clock.Resume();
            var outcome = await confirmation.WaitAsync(TimeSpan.FromSeconds(confirmationTimeoutSeconds));
            await Assert.That(outcome.ReturnedReceipt).IsFalse();
            await Assert.That(outcome.AuthorityChanged).IsTrue();
            await Assert.That((await File.ReadAllBytesAsync(statePath)).SequenceEqual(original)).IsTrue();
            await Assert.That(Directory.GetFiles(shared, StagedLedgerPattern).Length).IsEqualTo(0);
            await Assert.That(Git(fixture.Remote, RemoteRevision, RemoteHead)).IsEqualTo(authority);
            var queue = JsonNode.Parse(Git(fixture.Remote, "show", "main:.agents/work-items.json"))!;
            await Assert.That(queue[RemoteCoordinationKey]![RemoteClaimsKey]![RemoteFirstId]![RemoteOwnerKey]!.GetValue<string>()).IsEqualTo(SecondOwner);
            await Assert.That(CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(replacement[RemoteClaimKey]![TokenKey]!.GetValue<string>()), Encoding.UTF8.GetBytes(token))).IsFalse();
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

    /// <summary>Captures rejection without returning or printing private receipt capabilities.</summary>
    /// <param name="work">The isolated coordination instance.</param>
    /// <param name="operation">The prepared operation identifier.</param>
    /// <param name="publication">The published proposal revision.</param>
    /// <returns>Whether a receipt was returned and whether authority changed.</returns>
    private static (bool ReturnedReceipt, bool AuthorityChanged) ConfirmStagedAuthority(AgentWork work, string operation, string publication)
    {
        try
        {
            _ = work.Execute(ConfirmCommand, operation, publication);
            return (true, false);
        }
        catch (InvalidOperationException exception)
        {
            return (false, exception.Message == "GitHub authority changed during confirmation; retry confirm against fresh state before starting work.");
        }
    }

    /// <summary>Creates the exact legacy ledger bytes preserved during staged validation.</summary>
    /// <param name="first">The original claim result.</param>
    /// <returns>The original ledger bytes.</returns>
    private static byte[] StagedAuthorityLedger(JsonObject first)
    {
        var state = new JsonObject
        {
            [RemoteClaimsKey] = new JsonObject { [RemoteFirstId] = first[RemoteClaimKey]!.DeepClone() },
            ["completed"] = new JsonObject(),
            ["checkpoints"] = new JsonObject(),
            ["preservedMetadata"] = "byte-exact staged authority audit",
        };
        return Encoding.UTF8.GetBytes($"  {state.ToJsonString()}\n");
    }

    /// <summary>Pauses on the actual staged file at the pre-authority deadline check.</summary>
    private sealed class StagedAuthorityClock : TimeProvider, IDisposable
    {
        /// <summary>Maximum wait for the fixture to publish competing authority.</summary>
        private const int ResumeTimeoutSeconds = 45;

        /// <summary>Allows staged validation to resume.</summary>
        private readonly ManualResetEventSlim _resume = new(false);

        /// <summary>Signals that a staged ledger was observed.</summary>
        private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>The fixed time used throughout confirmation.</summary>
        private readonly DateTimeOffset _now = System.GetUtcNow();

        /// <summary>The isolated shared ledger directory.</summary>
        private string? _shared;

        /// <summary>Whether the staging boundary has already been observed.</summary>
        private int _observed;

        /// <summary>Gets the signal that the ledger has been staged.</summary>
        internal Task Reached => _reached.Task;

        /// <inheritdoc/>
        public override DateTimeOffset GetUtcNow()
        {
            if (_shared is not null && Directory.GetFiles(_shared, StagedLedgerPattern).Length != 0 && Interlocked.Exchange(ref _observed, 1) == 0)
            {
                _reached.SetResult();
                if (!_resume.Wait(TimeSpan.FromSeconds(ResumeTimeoutSeconds)))
                {
                    throw new TimeoutException("Fixture did not resume staged authority validation.");
                }
            }

            return _now;
        }

        /// <inheritdoc/>
        public void Dispose() => _resume.Dispose();

        /// <summary>Arms observation of the shared ledger directory.</summary>
        /// <param name="shared">The directory holding the staged ledger.</param>
        internal void Arm(string shared) => _shared = shared;

        /// <summary>Resumes authority validation.</summary>
        internal void Resume() => _resume.Set();
    }
}

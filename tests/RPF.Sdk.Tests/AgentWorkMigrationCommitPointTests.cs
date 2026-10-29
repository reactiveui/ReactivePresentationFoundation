// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json.Nodes;
using RPF.BuildTools;

namespace RPF.Sdk.Tests;

/// <summary>Checks rejection before persistence and safe lease results after reconciliation commits.</summary>
public sealed partial class AgentWorkTests
{
    /// <summary>Expiry during staging rejects unchanged evidence; expiry or clock failure after commit withdraws ownership.</summary>
    /// <param name="fault">The precise clock boundary to exercise.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments("staged-expiry")]
    [Arguments("committed-expiry")]
    [Arguments("committed-clock-failure")]
    [Arguments("none")]
    public async Task MigrationConfirmationHasExplicitLedgerCommitPoint(string fault)
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var implementation = Git(fixture.First, RemoteRevision, RemoteHead);
            var first = RemoteWork(fixture.First).Execute(ClaimCommand, FirstOwner, RemoteFirstId);
            var token = first[RemoteClaimKey]![TokenKey]!.GetValue<string>();
            var shared = Path.Combine(fixture.Root, "commit-point-ledger");
            _ = Directory.CreateDirectory(shared);
            var statePath = Path.Combine(shared, "state.json");
            var original = await WriteCommitPointState(statePath, first);
            var clock = new LedgerCommitClock(statePath, original, TimeProvider.System);
            var work = new AgentWork(fixture.First, shared, RemoteName, RemoteBranch, clock);
            var prepared = work.Execute(PrepareCommand, RemoteCheckpoint, FirstOwner, RemoteFirstId, token, implementation, RemoteDone, RemoteTestEvidence, RemoteContinue);
            var publication = PublishProposal(fixture.First, prepared);
            var authority = Git(fixture.Remote, RemoteRevision, RemoteHead);
            var deadline = DateTimeOffset.Parse(prepared[PublicationKey]![ValidUntilKey]!.GetValue<string>(), System.Globalization.CultureInfo.InvariantCulture);
            clock.Arm(fault, deadline);
            var operation = prepared[OperationIdKey]!.GetValue<string>();
            if (fault == "staged-expiry")
            {
                await Assert.That(Rejected(() => work.Execute(ConfirmCommand, operation, publication))).IsTrue();
                await Assert.That(await File.ReadAllTextAsync(statePath)).IsEqualTo(original);
                await Assert.That(clock.ObservedStaging).IsTrue();
            }
            else
            {
                var receipt = work.Execute(ConfirmCommand, operation, publication);
                await Assert.That(receipt[OwnershipGrantedKey]!.GetValue<bool>()).IsEqualTo(fault == "none");
                await Assert.That(receipt[OperationIdKey]!.GetValue<string>()).IsEqualTo(operation);
                await Assert.That(receipt["coordinationCommit"]!.GetValue<string>()).IsEqualTo(publication);
                await Assert.That(clock.ObservedCommit).IsTrue();
                var persisted = await AssertCommittedMigrationState(statePath, implementation, first);
                if (fault == "committed-expiry")
                {
                    await Assert.That(Rejected(() => work.Execute(ConfirmCommand, operation, publication))).IsTrue();
                }
                else if (fault == "committed-clock-failure")
                {
                    clock.Recover();
                    var recovered = work.Execute(ConfirmCommand, operation, publication);
                    await Assert.That(recovered[OwnershipGrantedKey]!.GetValue<bool>()).IsTrue();
                    await Assert.That(recovered[OperationIdKey]!.GetValue<string>()).IsEqualTo(operation);
                }

                await Assert.That(await File.ReadAllTextAsync(statePath)).IsEqualTo(persisted);
            }

            await Assert.That(Directory.GetFiles(shared, "state.json.*.tmp").Length).IsEqualTo(0);
            await Assert.That(Git(fixture.Remote, RemoteRevision, RemoteHead)).IsEqualTo(authority);
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Writes a ledger whose formatting and unknown metadata must survive rejection.</summary>
    /// <param name="statePath">The ledger file.</param>
    /// <param name="first">The source claim response.</param>
    /// <returns>The exact ledger contents.</returns>
    private static async Task<string> WriteCommitPointState(string statePath, JsonObject first)
    {
        var state = new JsonObject
        {
            ["claims"] = new JsonObject { [RemoteFirstId] = first[RemoteClaimKey]!.DeepClone() },
            ["completed"] = new JsonObject(),
            ["checkpoints"] = new JsonObject(),
            ["preservedMetadata"] = "commit point audit data",
        };
        var original = $"  {state.ToJsonString()}\n";
        await File.WriteAllTextAsync(statePath, original);
        return original;
    }

    /// <summary>Checks that reconciliation preserves the source claim and audit metadata.</summary>
    /// <param name="statePath">The committed ledger file.</param>
    /// <param name="implementation">The expected implementation commit.</param>
    /// <param name="first">The original source claim response.</param>
    /// <returns>The exact committed ledger contents for replay checks.</returns>
    private static async Task<string> AssertCommittedMigrationState(string statePath, string implementation, JsonObject first)
    {
        var persisted = await File.ReadAllTextAsync(statePath);
        var retained = JsonNode.Parse(persisted)!;
        await Assert.That(retained["checkpoints"]![RemoteFirstId]!["commit"]!.GetValue<string>()).IsEqualTo(implementation);
        await Assert.That(retained["preservedMetadata"]!.GetValue<string>()).IsEqualTo("commit point audit data");
        await Assert.That(JsonNode.DeepEquals(retained["claims"]![RemoteFirstId], first[RemoteClaimKey])).IsTrue();
        return persisted;
    }

    /// <summary>Observes actual staging and ledger replacement, never an assumed clock-read count.</summary>
    /// <param name="statePath">The ledger file to observe.</param>
    /// <param name="original">The contents before reconciliation commits.</param>
    /// <param name="clock">The source of the fixture's initial instant.</param>
    private sealed class LedgerCommitClock(string statePath, string original, TimeProvider clock) : TimeProvider
    {
        /// <summary>The instant held stable until the controlled fault.</summary>
        private readonly DateTimeOffset _initial = clock.GetUtcNow();

        /// <summary>The clock fault selected by the test.</summary>
        private string? _fault;

        /// <summary>The proposal deadline to cross during expiry tests.</summary>
        private DateTimeOffset _deadline;

        /// <summary>Whether the selected persistence boundary has triggered expiry.</summary>
        private bool _expired;

        /// <summary>Gets a value indicating whether a staged ledger was observed.</summary>
        internal bool ObservedStaging { get; private set; }

        /// <summary>Gets a value indicating whether the committed ledger was observed.</summary>
        internal bool ObservedCommit { get; private set; }

        public override DateTimeOffset GetUtcNow()
        {
            if (_fault is null)
            {
                return _initial;
            }

            ObservedStaging |= Directory.GetFiles(Path.GetDirectoryName(statePath)!, "state.json.*.tmp").Length != 0;
            ObservedCommit |= File.ReadAllText(statePath) != original;
            if (_fault == "committed-clock-failure" && ObservedCommit)
            {
                throw new InvalidOperationException("Controlled postcommit clock failure.");
            }

            _expired |= (_fault == "staged-expiry" && ObservedStaging) || (_fault == "committed-expiry" && ObservedCommit);
            return _expired ? _deadline.AddTicks(1) : _initial;
        }

        /// <summary>Enables the selected clock fault at the proposal's deadline.</summary>
        /// <param name="fault">The boundary fault to trigger.</param>
        /// <param name="deadline">The proposal validity deadline.</param>
        internal void Arm(string fault, DateTimeOffset deadline)
        {
            _fault = fault;
            _deadline = deadline;
        }

        /// <summary>Restores the initial instant after a simulated clock failure.</summary>
        internal void Recover() => _fault = null;
    }
}

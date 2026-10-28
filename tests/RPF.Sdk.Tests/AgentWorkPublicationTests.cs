// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text.Json.Nodes;
using RPF.BuildTools;

namespace RPF.Sdk.Tests;

/// <summary>Checks explicit publication and confirmation of prepared coordination changes.</summary>
public sealed partial class AgentWorkTests
{
    /// <summary>Proposal preparation command.</summary>
    private const string PrepareCommand = "prepare";

    /// <summary>Publication confirmation command.</summary>
    private const string ConfirmCommand = "confirm";

    /// <summary>Proposal identifier field.</summary>
    private const string OperationIdKey = "operationId";

    /// <summary>Capability grant indicator.</summary>
    private const string OwnershipGrantedKey = "ownershipGranted";

    /// <summary>Candidate publication field.</summary>
    private const string PublicationKey = "publication";

    /// <summary>Repository-relative queue path.</summary>
    private const string PublishedQueuePath = ".agents/work-items.json";

    /// <summary>Authority reference.</summary>
    private const string AuthorityReference = "refs/heads/main";

    /// <summary>Predecessor publication deadline key.</summary>
    private const string ValidUntilKey = "validUntilUtc";

    /// <summary>Short fixture lease duration.</summary>
    private const int PublicationWindowSeconds = 5;

    /// <summary>Fixture value for ObjectInspectCommand.</summary>
    private const string ObjectInspectCommand = "cat-file";

    /// <summary>Fixture value for AllObjectsOption.</summary>
    private const string AllObjectsOption = "--batch-all-objects";

    /// <summary>Fixture value for ObjectTypeFormat.</summary>
    private const string ObjectTypeFormat = "--batch-check=%(objecttype)";

    /// <summary>Preparation and confirmation cannot publish or create commits.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PreparedClaimRequiresExplicitPublicationAndConfirmation()
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var work = new AgentWork(fixture.First, null, RemoteName, RemoteBranch);
            var remoteHead = Git(fixture.Remote, RemoteRevision, RemoteHead);
            var localHead = Git(fixture.First, RemoteRevision, RemoteHead);
            var commits = Git(fixture.First, ObjectInspectCommand, AllObjectsOption, ObjectTypeFormat);
            var proposal = work.Execute(PrepareCommand, ClaimCommand, FirstOwner, RemoteFirstId);
            var operation = proposal[OperationIdKey]!.GetValue<string>();
            await Assert.That(proposal[OwnershipGrantedKey]!.GetValue<bool>()).IsFalse();
            await Assert.That(Rejected(() => work.Execute(ConfirmCommand, operation, new string('0', ShaLength)))).IsTrue();
            await Assert.That(work.Execute(RemoteListCommand)[ItemsKey]![0]![RemoteClaimKey]).IsNull();
            await Assert.That(Git(fixture.Remote, RemoteRevision, RemoteHead)).IsEqualTo(remoteHead);
            await Assert.That(Git(fixture.First, RemoteRevision, RemoteHead)).IsEqualTo(localHead);
            var preparedObjects = Git(fixture.First, ObjectInspectCommand, AllObjectsOption, ObjectTypeFormat);
            await Assert.That(preparedObjects).IsEqualTo(commits);
            await Assert.That(Rejected(() => work.Execute(ClaimCommand, FirstOwner, RemoteFirstId))).IsTrue();
            var publicationCommit = PublishProposal(fixture.First, proposal);
            var confirmed = work.Execute(ConfirmCommand, operation, publicationCommit);
            await Assert.That(confirmed[OwnershipGrantedKey]!.GetValue<bool>()).IsTrue();
            await Assert.That(confirmed[RemoteClaimKey]![TokenKey]!.GetValue<string>()).IsNotEmpty();
            await Assert.That(work.Execute(ConfirmCommand, operation, publicationCommit)[RemoteClaimKey]![TokenKey]!.GetValue<string>())
                .IsEqualTo(confirmed[RemoteClaimKey]![TokenKey]!.GetValue<string>());
            await Assert.That(Git(fixture.First, RemoteRevision, RemoteHead)).IsEqualTo(localHead);
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>A stale candidate cannot overwrite a separately published disjoint claim.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task StalePreparedClaimCannotBePublishedOrConfirmed()
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var first = new AgentWork(fixture.First, null, RemoteName, RemoteBranch);
            var second = new AgentWork(fixture.Second, null, RemoteName, RemoteBranch);
            var stale = first.Execute(PrepareCommand, ClaimCommand, FirstOwner, RemoteFirstId);
            var accepted = second.Execute(PrepareCommand, ClaimCommand, SecondOwner, RemoteDisjointId);
            var acceptedCommit = PublishProposal(fixture.Second, accepted);
            _ = second.Execute(ConfirmCommand, accepted[OperationIdKey]!.GetValue<string>(), acceptedCommit);
            await Assert.That(Rejected(() => PublishProposal(fixture.First, stale))).IsTrue();
            await Assert.That(Rejected(() => first.Execute(ConfirmCommand, stale[OperationIdKey]!.GetValue<string>(), acceptedCommit)))
                .IsTrue();
            var visible = first.Execute(RemoteListCommand);
            await Assert.That(visible[ItemsKey]![0]![RemoteClaimKey]).IsNull();
            await Assert.That(visible[ItemsKey]![2]![RemoteClaimKey]![RemoteOwnerKey]!.GetValue<string>())
                .IsEqualTo(SecondOwner);
            var fresh = first.Execute(PrepareCommand, ClaimCommand, FirstOwner, RemoteFirstId);
            var freshCommit = PublishProposal(fixture.First, fresh);
            _ = first.Execute(ConfirmCommand, fresh[OperationIdKey]!.GetValue<string>(), freshCommit);
            await Assert.That(CountRemoteClaims(second.Execute(RemoteListCommand))).IsEqualTo(RemoteCompetitors);
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Historical publication cannot confirm ownership after its capability is released.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PublishedClaimCannotBeConfirmedAfterRelease()
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var work = new AgentWork(fixture.First, null, RemoteName, RemoteBranch);
            var proposal = work.Execute(PrepareCommand, ClaimCommand, FirstOwner, RemoteFirstId);
            var operation = proposal[OperationIdKey]!.GetValue<string>();
            var publicationCommit = PublishProposal(fixture.First, proposal);
            var confirmed = work.Execute(ConfirmCommand, operation, publicationCommit);
            var token = confirmed[RemoteClaimKey]![TokenKey]!.GetValue<string>();
            _ = RemoteWork(fixture.First).Execute(RemoteRelease, FirstOwner, RemoteFirstId, token);
            await Assert.That(Rejected(() => work.Execute(ConfirmCommand, operation, publicationCommit))).IsTrue();
            var visible = work.Execute(RemoteListCommand);
            await Assert.That(visible[ItemsKey]![0]![StatusKey]!.GetValue<string>()).IsEqualTo("ready");
            await Assert.That(visible[ItemsKey]![0]![RemoteClaimKey]).IsNull();
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Confirmed release and completion retire only the matching reconciled legacy capability.</summary>
    /// <param name="command">The terminating transition.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(RemoteRelease)]
    [Arguments(CompleteCommand)]
    public async Task ConfirmedTerminationRetiresOnlyMatchingLegacyCapability(string command)
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var implementation = Git(fixture.First, RemoteRevision, RemoteHead);
            var first = RemoteWork(fixture.First).Execute(ClaimCommand, FirstOwner, RemoteFirstId);
            var other = RemoteWork(fixture.Second).Execute(ClaimCommand, SecondOwner, RemoteDisjointId);
            var token = first[RemoteClaimKey]![TokenKey]!.GetValue<string>();
            var state = new JsonObject
            {
                [RemoteClaimsKey] = new JsonObject
                {
                    [RemoteFirstId] = first[RemoteClaimKey]!.DeepClone(),
                    [RemoteDisjointId] = other[RemoteClaimKey]!.DeepClone(),
                },
                ["completed"] = new JsonObject(),
                ["checkpoints"] = new JsonObject(),
                ["preservedMetadata"] = "legacy audit data",
            };
            var shared = Path.Combine(fixture.Root, "legacy-ledger");
            _ = Directory.CreateDirectory(shared);
            var statePath = Path.Combine(shared, "state.json");
            await File.WriteAllTextAsync(statePath, state.ToJsonString());
            var work = new AgentWork(fixture.First, shared, RemoteName, RemoteBranch);
            var proposal = command == RemoteRelease
                ? work.Execute(PrepareCommand, command, FirstOwner, RemoteFirstId, token)
                : work.Execute(
                    PrepareCommand,
                    command,
                    FirstOwner,
                    RemoteFirstId,
                    token,
                    implementation,
                    RemoteDone,
                    RemoteTestEvidence);
            var publicationCommit = PublishProposal(fixture.First, proposal);
            _ = work.Execute(ConfirmCommand, proposal[OperationIdKey]!.GetValue<string>(), publicationCommit);
            await Assert.That(File.Exists(statePath)).IsTrue();
            var retained = JsonNode.Parse(await File.ReadAllTextAsync(statePath))!;
            await Assert.That(retained[RemoteClaimsKey]![RemoteFirstId]).IsNull();
            await Assert.That(JsonNode.DeepEquals(
                retained[RemoteClaimsKey]![RemoteDisjointId],
                state[RemoteClaimsKey]![RemoteDisjointId])).IsTrue();
            await Assert.That(retained["preservedMetadata"]!.GetValue<string>()).IsEqualTo("legacy audit data");
            await Assert.That(work.Execute(RemoteListCommand)["reconciliationRequired"]).IsNull();
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Late publication cannot renew or complete an expired predecessor capability.</summary>
    /// <param name="command">The owned operation prepared before expiry.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(RenewCommand)]
    [Arguments(CompleteCommand)]
    public async Task ExpiredPredecessorCannotBeResurrectedByDelayedPublication(string command)
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var clock = new PublicationTimeProvider(TimeProvider.System.GetUtcNow());
            var implementation = Git(fixture.First, RemoteRevision, RemoteHead);
            var initial = RemoteWork(fixture.First).Execute(ClaimCommand, FirstOwner, RemoteFirstId);
            var token = initial[RemoteClaimKey]![TokenKey]!.GetValue<string>();
            _ = Git(fixture.Second, RemotePull, RemoteFastForward, RemoteName, RemoteBranch);
            var path = Path.Combine(fixture.Second, QueueDirectory, QueueFile);
            var queue = JsonNode.Parse(await File.ReadAllTextAsync(path))!;
            var deadline = clock.GetUtcNow().AddSeconds(PublicationWindowSeconds);
            queue[RemoteCoordinationKey]![RemoteClaimsKey]![RemoteFirstId]![RemoteExpiryKey] = deadline.ToString("O");
            await File.WriteAllTextAsync(path, queue.ToJsonString());
            CommitRemoteFixture(fixture.Second);
            _ = Git(fixture.Second, RemotePush, RemoteName, RemotePushTarget);
            var work = new AgentWork(fixture.First, null, RemoteName, RemoteBranch, clock);
            var proposal = command == RenewCommand
                ? work.Execute(PrepareCommand, command, FirstOwner, RemoteFirstId, token)
                : work.Execute(
                    PrepareCommand,
                    command,
                    FirstOwner,
                    RemoteFirstId,
                    token,
                    implementation,
                    RemoteDone,
                    RemoteTestEvidence);
            var validUntil = DateTimeOffset.Parse(proposal[PublicationKey]![ValidUntilKey]!.GetValue<string>(), CultureInfo.InvariantCulture);
            await Assert.That(validUntil).IsEqualTo(deadline);
            clock.Advance(TimeSpan.FromSeconds(PublicationWindowSeconds + 1));

            await Assert.That(Rejected(() => PublishProposal(fixture.First, proposal, timeProvider: clock))).IsTrue();
            var publicationCommit = PublishProposal(fixture.First, proposal, checkDeadline: false, timeProvider: clock);
            await Assert.That(Rejected(() => work.Execute(ConfirmCommand, proposal[OperationIdKey]!.GetValue<string>(), publicationCommit)))
                .IsTrue();
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Shared coordination accepts participants without locally configured signing trust.</summary>
    /// <param name="command">The receipt operation.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(RemoteCheckpoint)]
    [Arguments(CompleteCommand)]
    public async Task RemoteAcceptsImplementationWithoutLocallyTrustedSigningIdentity(string command)
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var implementation = Git(fixture.First, RemoteRevision, RemoteHead);
            var claim = RemoteWork(fixture.First).Execute(ClaimCommand, FirstOwner, RemoteFirstId);
            var token = claim[RemoteClaimKey]![TokenKey]!.GetValue<string>();
            var noTrust = Path.Combine(fixture.Root, "empty-allowed-signers");
            await File.WriteAllTextAsync(noTrust, string.Empty);
            _ = Git(fixture.First, "config", "--local", "gpg.ssh.allowedSignersFile", noTrust);
            var work = new AgentWork(fixture.First, null, RemoteName, RemoteBranch);
            string[] arguments = command == RemoteCheckpoint
                ? [command, FirstOwner, RemoteFirstId, token, implementation, RemoteDone, RemoteTestEvidence, RemoteContinue]
                : [command, FirstOwner, RemoteFirstId, token, implementation, RemoteDone, RemoteTestEvidence];
            var prepared = work.Execute(PrepareCommand, arguments);
            await Assert.That(prepared[OwnershipGrantedKey]!.GetValue<bool>()).IsFalse();
            var publication = PublishProposal(fixture.First, prepared);
            var confirmed = work.Execute(ConfirmCommand, prepared[OperationIdKey]!.GetValue<string>(), publication);
            await Assert.That(confirmed["id"]!.GetValue<string>()).IsEqualTo(RemoteFirstId);
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Exact queue contents cannot authorize changing the queue's executable metadata.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ConfirmRejectsPublicationThatChangesQueueExecutableMode()
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var work = new AgentWork(fixture.First, null, RemoteName, RemoteBranch);
            var proposal = work.Execute(PrepareCommand, ClaimCommand, FirstOwner, RemoteFirstId);
            var publication = PublishProposal(fixture.First, proposal, executableQueue: true);
            await Assert.That(Rejected(() => work.Execute(
                ConfirmCommand,
                proposal[OperationIdKey]!.GetValue<string>(),
                publication))).IsTrue();
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Explicit test operator: commits and compare-and-swap publishes one prepared queue.</summary>
    /// <param name="root">The proposing checkout.</param>
    /// <param name="proposal">The independently reviewed publication proposal.</param>
    /// <param name="checkDeadline">Whether the test operator follows the publication deadline.</param>
    /// <param name="timeProvider">The deterministic test publication clock.</param>
    /// <param name="executableQueue">Whether to deliberately publish invalid executable queue metadata.</param>
    /// <returns>The explicitly published signed commit.</returns>
    private static string PublishProposal(
        string root,
        JsonObject proposal,
        bool checkDeadline = true,
        TimeProvider? timeProvider = null,
        bool executableQueue = false)
    {
        var publication = proposal[PublicationKey]!;
        VerifyPublicationDeadline(publication, checkDeadline, timeProvider ?? TimeProvider.System);
        var parent = Directory.GetParent(root)!.FullName;
        var publisher = Path.Combine(parent, $"publisher-{Guid.NewGuid():N}");
        var remote = Git(root, RemoteCommand, "get-url", RemoteName);
        _ = Git(parent, RemoteClone, remote, publisher);
        var expected = publication["sha"]!.GetValue<string>();
        var current = Git(publisher, RemoteRevision, $"{RemoteHead}:{PublishedQueuePath}");
        if (current != expected)
        {
            throw new InvalidOperationException("Prepared queue is stale; prepare it again against current authority.");
        }

        var head = Git(publisher, RemoteRevision, RemoteHead);
        if (head != publication["expectedCommit"]!.GetValue<string>())
        {
            throw new InvalidOperationException("Prepared authority tip changed before explicit publication.");
        }

        File.WriteAllText(Path.Combine(publisher, QueueDirectory, QueueFile), publication["content"]!.GetValue<string>());
        if (executableQueue)
        {
            _ = Git(publisher, RemoteAdd, PublishedQueuePath);
            _ = Git(publisher, "update-index", "--chmod=+x", PublishedQueuePath);
            _ = Git(publisher, RemoteCommitKey, "-m", "test: publish executable fixture queue");
        }
        else
        {
            CommitRemoteFixture(publisher);
        }

        VerifyPublicationDeadline(publication, checkDeadline, timeProvider ?? TimeProvider.System);
        _ = Git(
            publisher,
            RemotePush,
            $"--force-with-lease={AuthorityReference}:{head}",
            RemoteName,
            RemotePushTarget);
        return Git(publisher, RemoteRevision, RemoteHead);
    }

    /// <summary>Checks publication freshness immediately before the fixture CAS.</summary>
    /// <param name="publication">The prepared explicit publication parameters.</param>
    /// <param name="checkDeadline">Whether to enforce the operator deadline.</param>
    /// <param name="clock">The publication clock.</param>
    private static void VerifyPublicationDeadline(JsonNode publication, bool checkDeadline, TimeProvider clock)
    {
        if (!checkDeadline || publication[ValidUntilKey] is not JsonNode value ||
            DateTimeOffset.Parse(value.GetValue<string>(), CultureInfo.InvariantCulture) > clock.GetUtcNow())
        {
            return;
        }

        throw new InvalidOperationException("Prepared capability deadline elapsed before publication.");
    }

    /// <summary>Provides a private deterministic proposal clock without process-global state.</summary>
    /// <param name="now">The initial time.</param>
    private sealed class PublicationTimeProvider(DateTimeOffset now) : TimeProvider
    {
        /// <summary>The controlled current time.</summary>
        private DateTimeOffset _now = now;

        /// <inheritdoc/>
        public override DateTimeOffset GetUtcNow() => _now;

        /// <summary>Advances proposal time without sleeping.</summary>
        /// <param name="elapsed">The deterministic elapsed interval.</param>
        internal void Advance(TimeSpan elapsed) => _now += elapsed;
    }

    /// <summary>Composes the tool with an explicitly separate fixture publication operator.</summary>
    /// <param name="root">The independent test checkout.</param>
    private sealed class RemoteFixtureCoordinator(string root)
    {
        /// <summary>Read-only inspection and proposal preparation/verification tool.</summary>
        private readonly AgentWork _work = new(root, null, RemoteName, RemoteBranch);

        /// <summary>Explicitly publishes prepared test operations with bounded stale-candidate retries.</summary>
        /// <param name="command">The queue operation.</param>
        /// <param name="arguments">The operator arguments.</param>
        /// <returns>The confirmed operation receipt or public listing.</returns>
        internal JsonObject Execute(string command, params string[] arguments)
        {
            if (command == RemoteListCommand)
            {
                return _work.Execute(command, arguments);
            }

            const int retries = 8;
            for (var attempt = 0; attempt < retries; attempt++)
            {
                var proposal = _work.Execute(PrepareCommand, [command, .. arguments]);
                string publicationCommit;
                try
                {
                    publicationCommit = PublishProposal(root, proposal);
                }
                catch (InvalidOperationException) when (attempt < retries - 1)
                {
                    continue;
                }

                return _work.Execute(ConfirmCommand, proposal[OperationIdKey]!.GetValue<string>(), publicationCommit);
            }

            throw new InvalidOperationException("Fixture publication retry limit exceeded.");
        }
    }
}

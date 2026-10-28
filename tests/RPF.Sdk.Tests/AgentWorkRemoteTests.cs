// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json.Nodes;

namespace RPF.Sdk.Tests;

/// <summary>Exercises distributed coordination through independent Git clones.</summary>
public sealed partial class AgentWorkTests
{
    /// <summary>Independent contenders.</summary>
    private const int RemoteCompetitors = 2;

    /// <summary>Remaining legacy reservation minutes.</summary>
    private const int RemoteLegacyMinutes = 20;

    /// <summary>Fixture value for RemoteFirstId.</summary>
    private const string RemoteFirstId = "one";

    /// <summary>Fixture value for RemoteOverlapId.</summary>
    private const string RemoteOverlapId = "two";

    /// <summary>Fixture value for RemoteDisjointId.</summary>
    private const string RemoteDisjointId = "three";

    /// <summary>Fixture value for RemoteClaimKey.</summary>
    private const string RemoteClaimKey = "claim";

    /// <summary>Fixture value for RemoteOwnerKey.</summary>
    private const string RemoteOwnerKey = "owner";

    /// <summary>Fixture value for RemoteCoordinationKey.</summary>
    private const string RemoteCoordinationKey = "coordination";

    /// <summary>Fixture value for RemoteClaimsKey.</summary>
    private const string RemoteClaimsKey = "claims";

    /// <summary>Fixture value for RemoteListCommand.</summary>
    private const string RemoteListCommand = "list";

    /// <summary>Fixture value for RemoteName.</summary>
    private const string RemoteName = "origin";

    /// <summary>Fixture value for RemoteBranch.</summary>
    private const string RemoteBranch = "main";

    /// <summary>Fixture value for RemotePush.</summary>
    private const string RemotePush = "push";

    /// <summary>Fixture value for RemotePushTarget.</summary>
    private const string RemotePushTarget = "HEAD:main";

    /// <summary>Fixture value for RemoteRelease.</summary>
    private const string RemoteRelease = "release";

    /// <summary>Fixture value for RemoteInProgress.</summary>
    private const string RemoteInProgress = "in-progress";

    /// <summary>Fixture value for RemoteLegacyOwner.</summary>
    private const string RemoteLegacyOwner = "published-owner";

    /// <summary>Fixture value for RemoteLegacyToken.</summary>
    private const string RemoteLegacyToken = "published-token";

    /// <summary>Fixture value for RemoteSourceDirectory.</summary>
    private const string RemoteSourceDirectory = "src";

    /// <summary>Fixture value for RemoteImplementationPath.</summary>
    private const string RemoteImplementationPath = "src/implementation.txt";

    /// <summary>Fixture value for RemoteImplementationFile.</summary>
    private const string RemoteImplementationFile = "implementation.txt";

    /// <summary>Fixture value for RemoteCheckpoint.</summary>
    private const string RemoteCheckpoint = "checkpoint";

    /// <summary>Fixture value for RemoteTestEvidence.</summary>
    private const string RemoteTestEvidence = "tests passed";

    /// <summary>Fixture value for RemoteRevision.</summary>
    private const string RemoteRevision = "rev-parse";

    /// <summary>Fixture value for RemoteHead.</summary>
    private const string RemoteHead = "HEAD";

    /// <summary>Fixture value for RemotePull.</summary>
    private const string RemotePull = "pull";

    /// <summary>Fixture value for RemoteFastForward.</summary>
    private const string RemoteFastForward = "--ff-only";

    /// <summary>Fixture value for RemoteStagedFile.</summary>
    private const string RemoteStagedFile = "staged.txt";

    /// <summary>Fixture value for RemoteUnstagedContent.</summary>
    private const string RemoteUnstagedContent = "unstaged content";

    /// <summary>Fixture value for RemoteUnownedFile.</summary>
    private const string RemoteUnownedFile = "unowned.txt";

    /// <summary>Fixture value for RemoteWriteTree.</summary>
    private const string RemoteWriteTree = "write-tree";

    /// <summary>Fixture value for RemotePorcelain.</summary>
    private const string RemotePorcelain = "--porcelain=v1";

    /// <summary>Fixture value for RemoteCommand.</summary>
    private const string RemoteCommand = "remote";

    /// <summary>Fixture value for RemoteSetUrl.</summary>
    private const string RemoteSetUrl = "set-url";

    /// <summary>Fixture value for RemoteCompletionKey.</summary>
    private const string RemoteCompletionKey = "completion";

    /// <summary>Fixture value for RemoteScopedEvidence.</summary>
    private const string RemoteScopedEvidence = "scoped tests passed";

    /// <summary>Fixture value for RemoteNextAction.</summary>
    private const string RemoteNextAction = "finish acceptance";

    /// <summary>Fixture value for RemoteExpiryKey.</summary>
    private const string RemoteExpiryKey = "expiresUtc";

    /// <summary>Fixture value for RemoteDone.</summary>
    private const string RemoteDone = "done";

    /// <summary>Fixture value for RemoteCommitKey.</summary>
    private const string RemoteCommitKey = "commit";

    /// <summary>Fixture value for RemoteClone.</summary>
    private const string RemoteClone = "clone";

    /// <summary>Fixture value for RemoteAdd.</summary>
    private const string RemoteAdd = "add";

    /// <summary>Fixture value for RemotePartial.</summary>
    private const string RemotePartial = "partial";

    /// <summary>Fixture value for RemoteContinue.</summary>
    private const string RemoteContinue = "continue";

    /// <summary>Competing clones must publish exactly one capability for overlapping scopes.</summary>
    /// <param name="competingId">The identical or overlapping task.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(RemoteFirstId)]
    [Arguments(RemoteOverlapId)]
    public async Task RemoteClonesSerializeOverlappingClaims(string competingId)
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var first = RemoteWork(fixture.First);
            var second = RemoteWork(fixture.Second);
            using var barrier = new Barrier(RemoteCompetitors);
            var results = await Task.WhenAll(
                Task.Run(() => Contend(first, barrier, FirstOwner, RemoteFirstId)),
                Task.Run(() => Contend(second, barrier, SecondOwner, competingId)));
            await Assert.That(CountSuccessfulClaims(results)).IsEqualTo(1);
            var visible = RemoteWork(fixture.Second).Execute(RemoteListCommand);
            await Assert.That(CountRemoteClaims(visible)).IsEqualTo(1);
            await Assert.That(visible[NextReadyKey]!.AsArray().Count).IsEqualTo(1);
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>A rejected push must retry from current remote state without losing another claim.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RemoteDisjointClaimsSurviveContentionAndPreserveCheckout()
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var head = Git(fixture.First, RemoteRevision, RemoteHead);
            await File.WriteAllTextAsync(Path.Combine(fixture.First, RemoteStagedFile), "staged content");
            _ = Git(fixture.First, RemoteAdd, RemoteStagedFile);
            await File.WriteAllTextAsync(Path.Combine(fixture.First, RemoteStagedFile), RemoteUnstagedContent);
            await File.WriteAllTextAsync(Path.Combine(fixture.First, "untracked.txt"), "untracked content");
            var index = Git(fixture.First, RemoteWriteTree);
            var status = Git(fixture.First, StatusKey, RemotePorcelain);
            var first = RemoteWork(fixture.First);
            var second = RemoteWork(fixture.Second);
            using var barrier = new Barrier(RemoteCompetitors);
            var results = await Task.WhenAll(
                Task.Run(() => Contend(first, barrier, FirstOwner, RemoteFirstId)),
                Task.Run(() => Contend(second, barrier, SecondOwner, RemoteDisjointId)));
            await Assert.That(results[0] && results[1]).IsTrue();
            var visible = second.Execute(RemoteListCommand);
            await Assert.That(
                visible[ItemsKey]![0]![RemoteClaimKey]![RemoteOwnerKey]!.GetValue<string>())
                .IsEqualTo(FirstOwner);
            await Assert.That(
                visible[ItemsKey]![2]![RemoteClaimKey]![RemoteOwnerKey]!.GetValue<string>())
                .IsEqualTo(SecondOwner);
            await Assert.That(Git(fixture.First, RemoteRevision, RemoteHead)).IsEqualTo(head);
            await Assert.That(Git(fixture.First, RemoteWriteTree)).IsEqualTo(index);
            await Assert.That(Git(fixture.First, StatusKey, RemotePorcelain)).IsEqualTo(status);
            await Assert.That(
                await File.ReadAllTextAsync(Path.Combine(fixture.First, RemoteStagedFile)))
                .IsEqualTo(RemoteUnstagedContent);
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Remote failures cannot grant capabilities using stale local queues or ledgers.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RemoteUnavailabilityFailsClosedAndRecovers()
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var work = RemoteWork(fixture.First);
            var claim = work.Execute(ClaimCommand, FirstOwner, RemoteFirstId);
            var token = claim[RemoteClaimKey]![TokenKey]!.GetValue<string>();
            var queuePath = Path.Combine(fixture.First, QueueDirectory, QueueFile);
            var queue = await File.ReadAllTextAsync(queuePath);
            var head = Git(fixture.First, RemoteRevision, RemoteHead);
            _ = Git(fixture.First, RemoteCommand, RemoteSetUrl, RemoteName, Path.Combine(fixture.Root, "missing.git"));
            await Assert.That(Rejected(() => work.Execute(RemoteListCommand))).IsTrue();
            await Assert.That(Rejected(() => work.Execute(ClaimCommand, SecondOwner, RemoteDisjointId))).IsTrue();
            await Assert.That(Rejected(() => work.Execute(RenewCommand, FirstOwner, RemoteFirstId, token))).IsTrue();
            await Assert.That(await File.ReadAllTextAsync(queuePath)).IsEqualTo(queue);
            await Assert.That(Git(fixture.First, RemoteRevision, RemoteHead)).IsEqualTo(head);
            _ = Git(fixture.First, RemoteCommand, RemoteSetUrl, RemoteName, fixture.Remote);
            var restored = work.Execute(RemoteListCommand);
            await AssertRedactedRemoteList(restored);
            _ = work.Execute(RenewCommand, FirstOwner, RemoteFirstId, token);
            await Assert.That(restored[ItemsKey]![2]![RemoteClaimKey]).IsNull();
            await Assert.That(
                Rejected(() => RemoteWork(fixture.Second).Execute(ClaimCommand, SecondOwner, RemoteOverlapId)))
                .IsTrue();
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Replacement capabilities invalidate old owners and tokens in every clone.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RemoteReclaimsExpiredLeasesAndRejectsStaleTokens()
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var first = RemoteWork(fixture.First);
            var second = RemoteWork(fixture.Second);
            var old = first.Execute(
                ClaimCommand,
                FirstOwner,
                RemoteFirstId)[RemoteClaimKey]![TokenKey]!.GetValue<string>();
            await Assert.That(Rejected(() => second.Execute(RenewCommand, SecondOwner, RemoteFirstId, old))).IsTrue();
            await Assert.That(
                Rejected(() => first.Execute(RemoteRelease, FirstOwner, RemoteFirstId, "wrong")))
                .IsTrue();
            _ = Git(fixture.Second, RemotePull, RemoteFastForward, RemoteName, RemoteBranch);
            var path = Path.Combine(fixture.Second, QueueDirectory, QueueFile);
            var queue = JsonNode.Parse(await File.ReadAllTextAsync(path))!;
            queue[RemoteCoordinationKey]![RemoteClaimsKey]![RemoteFirstId]![RemoteExpiryKey] =
                TimeProvider.System.GetUtcNow().AddMinutes(-1).ToString("O");
            await File.WriteAllTextAsync(path, queue.ToJsonString());
            CommitRemoteFixture(fixture.Second);
            _ = Git(fixture.Second, RemotePush, RemoteName, RemotePushTarget);
            await Assert.That(Rejected(() => first.Execute(RenewCommand, FirstOwner, RemoteFirstId, old))).IsTrue();
            var fresh = second.Execute(
                ClaimCommand,
                SecondOwner,
                RemoteFirstId)[RemoteClaimKey]![TokenKey]!.GetValue<string>();
            await Assert.That(fresh).IsNotEqualTo(old);
            await Assert.That(Rejected(() => first.Execute(RemoteRelease, FirstOwner, RemoteFirstId, old))).IsTrue();
            await AssertRedactedRemoteList(first.Execute(RemoteListCommand));
            _ = first.Execute(RenewCommand, SecondOwner, RemoteFirstId, fresh);
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Releasing a remote capability frees its scope and permanently invalidates its token.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RemoteReleaseAllowsOverlappingScopeReclaim()
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var first = RemoteWork(fixture.First);
            var second = RemoteWork(fixture.Second);
            var old = first.Execute(
                ClaimCommand,
                FirstOwner,
                RemoteFirstId)[RemoteClaimKey]![TokenKey]!.GetValue<string>();
            _ = first.Execute(RemoteRelease, FirstOwner, RemoteFirstId, old);
            await Assert.That(
                second.Execute(RemoteListCommand)[ItemsKey]![0]![StatusKey]!.GetValue<string>())
                .IsEqualTo("ready");
            _ = second.Execute(ClaimCommand, SecondOwner, RemoteOverlapId);
            await Assert.That(Rejected(() => first.Execute(RenewCommand, FirstOwner, RemoteFirstId, old))).IsTrue();
            await Assert.That(Rejected(() => first.Execute(ClaimCommand, FirstOwner, RemoteFirstId))).IsTrue();
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Receipts reject mixed-scope commits and commits not yet published to the authority.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RemoteRejectsUnpublishedAndPartiallyUnownedImplementationCommits()
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var work = RemoteWork(fixture.First);
            var token = work.Execute(
                ClaimCommand,
                FirstOwner,
                RemoteFirstId)[RemoteClaimKey]![TokenKey]!.GetValue<string>();
            _ = Git(fixture.First, RemotePull, RemoteFastForward, RemoteName, RemoteBranch);
            await File.WriteAllTextAsync(
                Path.Combine(
                    fixture.First,
                    RemoteSourceDirectory,
                    RemoteImplementationFile),
                "unpublished change");
            CommitRemotePaths(fixture.First, RemoteImplementationPath);
            var unpublished = Git(fixture.First, RemoteRevision, RemoteHead);
            await Assert.That(
                Rejected(() => work.Execute(
                    RemoteCheckpoint,
                    FirstOwner,
                    RemoteFirstId,
                    token,
                    unpublished,
                    RemotePartial,
                    RemoteTestEvidence,
                    RemoteContinue)))
                .IsTrue();
            await File.WriteAllTextAsync(
                Path.Combine(
                    fixture.First,
                    RemoteSourceDirectory,
                    RemoteImplementationFile),
                "mixed change");
            await File.WriteAllTextAsync(Path.Combine(fixture.First, RemoteUnownedFile), "outside owned scope");
            CommitRemotePaths(fixture.First, RemoteImplementationPath, RemoteUnownedFile);
            _ = Git(fixture.First, RemotePush, RemoteName, RemotePushTarget);
            var mixed = Git(fixture.First, RemoteRevision, RemoteHead);
            await Assert.That(
                Rejected(() => work.Execute(
                    CompleteCommand,
                    FirstOwner,
                    RemoteFirstId,
                    token,
                    mixed,
                    RemoteDone,
                    RemoteTestEvidence)))
                .IsTrue();
            var visible = RemoteWork(fixture.Second).Execute(RemoteListCommand);
            await Assert.That(visible[ItemsKey]![0]![StatusKey]!.GetValue<string>()).IsEqualTo(RemoteInProgress);
            await Assert.That(visible[ItemsKey]![0]![RemoteCompletionKey]).IsNull();
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Orphaned published work holds its scopes without blocking unrelated work.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RemoteOrphanedInProgressWorkHoldsScopesAndAllowsDisjointClaims()
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var path = Path.Combine(fixture.First, QueueDirectory, QueueFile);
            var queue = JsonNode.Parse(await File.ReadAllTextAsync(path))!;
            queue[ItemsKey]![0]![StatusKey] = RemoteInProgress;
            await File.WriteAllTextAsync(path, queue.ToJsonString());
            CommitRemoteFixture(fixture.First);
            _ = Git(fixture.First, RemotePush, RemoteName, RemotePushTarget);
            var staleClone = RemoteWork(fixture.Second);
            var visible = staleClone.Execute(RemoteListCommand);
            await AssertRedactedRemoteList(visible);
            await Assert.That(visible[ItemsKey]![0]![StatusKey]!.GetValue<string>()).IsEqualTo(RemoteInProgress);
            await Assert.That(visible[NextReadyKey]!.AsArray().Count).IsEqualTo(1);
            await Assert.That(visible[NextReadyKey]![0]!.GetValue<string>()).IsEqualTo(RemoteDisjointId);
            await Assert.That(Rejected(() => staleClone.Execute(ClaimCommand, SecondOwner, RemoteFirstId))).IsTrue();
            await Assert.That(Rejected(() => staleClone.Execute(ClaimCommand, SecondOwner, RemoteOverlapId))).IsTrue();
            _ = staleClone.Execute("claim-next", SecondOwner);
            var afterClaim = RemoteWork(fixture.First).Execute(RemoteListCommand);
            await Assert.That(afterClaim[ItemsKey]![0]![StatusKey]!.GetValue<string>()).IsEqualTo(RemoteInProgress);
            await Assert.That(
                afterClaim[ItemsKey]![2]![RemoteClaimKey]![RemoteOwnerKey]!.GetValue<string>())
                .IsEqualTo(SecondOwner);
            await Assert.That(Rejected(() => staleClone.Execute(ClaimCommand, FirstOwner, RemoteOverlapId))).IsTrue();
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Remote checkpoint and completion receipts override a stale clone manifest.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RemotePreservesCheckpointAndCompletionReceipts()
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var first = RemoteWork(fixture.First);
            var second = RemoteWork(fixture.Second);
            var commit = Git(fixture.First, RemoteRevision, RemoteHead);
            var token = first.Execute(
                ClaimCommand,
                FirstOwner,
                RemoteFirstId)[RemoteClaimKey]![TokenKey]!.GetValue<string>();
            _ = second.Execute(ClaimCommand, SecondOwner, RemoteDisjointId);
            _ = first.Execute(
                RemoteCheckpoint,
                FirstOwner,
                RemoteFirstId,
                token,
                commit,
                RemotePartial,
                RemoteScopedEvidence,
                RemoteNextAction);
            await Assert.That(
                second.Execute(RemoteListCommand)[ItemsKey]![0]!["lastCheckpoint"]!["nextActions"]!.GetValue<string>())
                .IsEqualTo(RemoteNextAction);
            _ = first.Execute(
                CompleteCommand,
                FirstOwner,
                RemoteFirstId,
                token,
                commit,
                RemoteDone,
                RemoteScopedEvidence);
            var visible = second.Execute(RemoteListCommand);
            await Assert.That(visible[ItemsKey]![0]![StatusKey]!.GetValue<string>()).IsEqualTo(CompleteCommand);
            await Assert.That(
                visible[ItemsKey]![0]![RemoteCompletionKey]![RemoteCommitKey]!.GetValue<string>())
                .IsEqualTo(commit);
            await Assert.That(
                visible[ItemsKey]![2]![RemoteClaimKey]![RemoteOwnerKey]!.GetValue<string>())
                .IsEqualTo(SecondOwner);
            await Assert.That(Rejected(() => second.Execute(ClaimCommand, SecondOwner, RemoteFirstId))).IsTrue();
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Published reservations from the local-only coordinator remain exclusive after migration.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RemoteHonorsPreviouslyPublishedReservation()
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var path = Path.Combine(fixture.First, QueueDirectory, QueueFile);
            var queue = JsonNode.Parse(await File.ReadAllTextAsync(path))!;
            queue[ItemsKey]![0]![StatusKey] = RemoteInProgress;
            queue[ItemsKey]![0]![RemoteClaimKey] = new JsonObject
            {
                [RemoteOwnerKey] = RemoteLegacyOwner,
                [TokenKey] = RemoteLegacyToken,
                [RemoteExpiryKey] = TimeProvider.System.GetUtcNow().AddMinutes(RemoteLegacyMinutes).ToString("O"),
                ["scopes"] = new JsonArray("src/"),
            };
            await File.WriteAllTextAsync(path, queue.ToJsonString());
            CommitRemoteFixture(fixture.First);
            _ = Git(fixture.First, RemotePush, RemoteName, RemotePushTarget);
            var staleClone = RemoteWork(fixture.Second);
            await AssertRedactedRemoteList(staleClone.Execute(RemoteListCommand));
            await Assert.That(Rejected(() => staleClone.Execute(ClaimCommand, SecondOwner, RemoteFirstId))).IsTrue();
            await Assert.That(Rejected(() => staleClone.Execute(ClaimCommand, SecondOwner, RemoteOverlapId))).IsTrue();
            _ = staleClone.Execute(ClaimCommand, SecondOwner, RemoteDisjointId);
            var visible = staleClone.Execute(RemoteListCommand);
            await AssertRedactedRemoteList(visible);
            await Assert.That(
                visible[ItemsKey]![0]![RemoteClaimKey]![RemoteOwnerKey]!.GetValue<string>())
                .IsEqualTo(RemoteLegacyOwner);
            _ = Git(fixture.Second, "fetch", RemoteName, RemoteBranch);
            var published = Git(fixture.Second, "show", "origin/main:.agents/work-items.json");
            await Assert.That(published.Contains(RemoteLegacyToken, StringComparison.Ordinal)).IsFalse();
            await Assert.That(published.Contains("\"token\"", StringComparison.Ordinal)).IsFalse();
            await Assert.That(
                Rejected(() => staleClone.Execute(RenewCommand, RemoteLegacyOwner, RemoteFirstId, RemoteLegacyToken)))
                .IsTrue();
            await Assert.That(
                Rejected(() => staleClone.Execute(RemoteRelease, RemoteLegacyOwner, RemoteFirstId, RemoteLegacyToken)))
                .IsTrue();
            var publishedQueue = JsonNode.Parse(published)!;
            await Assert.That(
                publishedQueue[RemoteCoordinationKey]![RemoteClaimsKey]![RemoteFirstId]!["tokenHash"])
                .IsNull();
            await Assert.That(Rejected(() => staleClone.Execute(ClaimCommand, FirstOwner, RemoteOverlapId))).IsTrue();
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Changing queue scopes cannot extend an already granted capability.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RemoteRejectsOwnerOperationsAfterPublishedScopeDrift()
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var first = RemoteWork(fixture.First);
            var commit = Git(fixture.First, RemoteRevision, RemoteHead);
            var claim = first.Execute(ClaimCommand, FirstOwner, RemoteFirstId);
            var token = claim[RemoteClaimKey]![TokenKey]!.GetValue<string>();
            _ = Git(fixture.Second, RemotePull, RemoteFastForward, RemoteName, RemoteBranch);
            var path = Path.Combine(fixture.Second, QueueDirectory, QueueFile);
            var queue = JsonNode.Parse(await File.ReadAllTextAsync(path))!;
            queue[ItemsKey]![0]!["scopes"] = new JsonArray("docs/");
            await File.WriteAllTextAsync(path, queue.ToJsonString());
            CommitRemoteFixture(fixture.Second);
            _ = Git(fixture.Second, RemotePush, RemoteName, RemotePushTarget);
            await Assert.That(Rejected(() => first.Execute(RenewCommand, FirstOwner, RemoteFirstId, token))).IsTrue();
            await Assert.That(Rejected(() => first.Execute(RemoteRelease, FirstOwner, RemoteFirstId, token))).IsTrue();
            await Assert.That(Rejected(() => first.Execute(
                RemoteCheckpoint,
                FirstOwner,
                RemoteFirstId,
                token,
                commit,
                RemotePartial,
                RemoteTestEvidence,
                RemoteContinue))).IsTrue();
            await Assert.That(Rejected(() => first.Execute(
                CompleteCommand,
                FirstOwner,
                RemoteFirstId,
                token,
                commit,
                RemoteDone,
                RemoteTestEvidence))).IsTrue();
            await Assert.That(Rejected(() => first.Execute(ClaimCommand, SecondOwner, RemoteOverlapId))).IsTrue();
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>Creates an explicit remote coordinator for a clone.</summary>
    /// <param name="root">The independent checkout.</param>
    /// <returns>The remote coordinator.</returns>
    private static RemoteFixtureCoordinator RemoteWork(string root) => new(root);

    /// <summary>Checks that public listings expose neither capabilities nor their verification hashes.</summary>
    /// <param name="queue">The public remote list response.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertRedactedRemoteList(JsonObject queue)
    {
        var json = queue.ToJsonString();
        await Assert.That(json.Contains("\"token\"", StringComparison.Ordinal)).IsFalse();
        await Assert.That(json.Contains("\"tokenHash\"", StringComparison.Ordinal)).IsFalse();
        await Assert.That(queue[RemoteCoordinationKey]).IsNull();
    }

    /// <summary>Counts winning claims.</summary>
    /// <param name="results">The claim results.</param>
    /// <returns>The successful claim count.</returns>
    private static int CountSuccessfulClaims(bool[] results)
    {
        var count = 0;
        foreach (var result in results)
        {
            if (result)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Counts public active reservations.</summary>
    /// <param name="queue">The list response.</param>
    /// <returns>The active reservation count.</returns>
    private static int CountRemoteClaims(JsonObject queue)
    {
        var count = 0;
        foreach (var item in queue[ItemsKey]!.AsArray())
        {
            if (item![RemoteClaimKey] is not null)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Starts two independent coordinators at the same instant.</summary>
    /// <param name="work">The coordinator.</param>
    /// <param name="barrier">The simultaneous start gate.</param>
    /// <param name="owner">The owner.</param>
    /// <param name="id">The task.</param>
    /// <returns>Whether the claim won.</returns>
    private static bool Contend(RemoteFixtureCoordinator work, Barrier barrier, string owner, string id)
    {
        barrier.SignalAndWait();
        return !Rejected(() => work.Execute(ClaimCommand, owner, id));
    }

    /// <summary>Creates a bare remote and two independent committed clones.</summary>
    /// <returns>The fixture paths.</returns>
    private static (string Root, string Remote, string First, string Second) CreateRemoteFixture()
    {
        var root = CreateFixture();
        var remote = Path.Combine(root, "origin.git");
        var first = Path.Combine(root, "first-clone");
        var second = Path.Combine(root, "second-clone");
        _ = Git(root, "init", "--bare", "--initial-branch=main", remote);
        _ = Git(root, RemoteClone, remote, first);
        _ = Directory.CreateDirectory(Path.Combine(first, QueueDirectory));
        File.Copy(Path.Combine(root, QueueDirectory, QueueFile), Path.Combine(first, QueueDirectory, QueueFile));
        _ = Directory.CreateDirectory(Path.Combine(first, RemoteSourceDirectory));
        File.WriteAllText(
            Path.Combine(
                first,
                RemoteSourceDirectory,
                RemoteImplementationFile),
            "tested implementation");
        CommitRemoteFixture(first);
        CommitRemotePaths(first, RemoteImplementationPath);
        _ = Git(first, RemotePush, RemoteName, RemotePushTarget);
        _ = Git(root, RemoteClone, remote, second);
        return (root, remote, first, second);
    }

    /// <summary>Commits only the fixture queue with local isolated identity.</summary>
    /// <param name="root">The fixture checkout.</param>
    private static void CommitRemoteFixture(string root)
    {
        CommitRemotePaths(root, ".agents/work-items.json");
    }

    /// <summary>Commits explicit fixture paths with an isolated identity.</summary>
    /// <param name="root">The fixture checkout.</param>
    /// <param name="paths">The exact changed paths.</param>
    private static void CommitRemotePaths(string root, params string[] paths)
    {
        _ = Git(root, [RemoteAdd, "--", .. paths]);
        _ = Git(
            root,
            "-c",
            "user.name=AgentWorkTests",
            "-c",
            "user.email=agentwork@example.invalid",
            "-c",
            "commit.gpgsign=true",
            "-c",
            "core.hooksPath=.git/no-hooks",
            RemoteCommitKey,
            "-m",
            "test: publish fixture queue");
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text.Json.Nodes;
using RPF.BuildTools;

namespace RPF.Sdk.Tests;

/// <summary>Checks the recorded lease deadline across independent remote clients.</summary>
public sealed partial class AgentWorkTests
{
    /// <summary>The updated duration for newly prepared claims and renewals.</summary>
    private const int FourHourLeaseHours = 4;

    /// <summary>The duration of a previously published shorter claim.</summary>
    private const int PreviousLeaseMinutes = 30;

    /// <summary>A claim remains exclusive for four hours without renewal and expires at its deadline.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RemoteClaimExpiresAfterFourHoursWithoutRenewal()
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var start = TimeProvider.System.GetUtcNow();
            var clock = new PublicationTimeProvider(start);
            var owner = new AgentWork(fixture.First, null, RemoteName, RemoteBranch, clock);
            var contender = new AgentWork(fixture.Second, null, RemoteName, RemoteBranch, clock);
            var proposal = owner.Execute(PrepareCommand, ClaimCommand, FirstOwner, RemoteFirstId);
            var claim = proposal["privateReceipt"]![RemoteClaimKey]!;
            var token = claim[TokenKey]!.GetValue<string>();
            var expires = DateTimeOffset.Parse(claim[RemoteExpiryKey]!.GetValue<string>(), CultureInfo.InvariantCulture);
            await Assert.That(expires).IsEqualTo(start.AddHours(FourHourLeaseHours));
            await Assert.That(DateTimeOffset.Parse(proposal[PublicationKey]![ValidUntilKey]!.GetValue<string>(), CultureInfo.InvariantCulture))
                .IsEqualTo(expires);
            var commit = PublishProposal(fixture.First, proposal, timeProvider: clock);
            _ = owner.Execute(ConfirmCommand, proposal[OperationIdKey]!.GetValue<string>(), commit);

            clock.Advance(TimeSpan.FromHours(FourHourLeaseHours) - TimeSpan.FromTicks(1));
            await Assert.That(Rejected(() => contender.Execute(PrepareCommand, ClaimCommand, SecondOwner, RemoteFirstId))).IsTrue();
            var release = owner.Execute(PrepareCommand, RemoteRelease, FirstOwner, RemoteFirstId, token);
            await Assert.That(DateTimeOffset.Parse(release[PublicationKey]![ValidUntilKey]!.GetValue<string>(), CultureInfo.InvariantCulture))
                .IsEqualTo(expires);

            clock.Advance(TimeSpan.FromTicks(1));
            await Assert.That(Rejected(() => owner.Execute(PrepareCommand, RemoteRelease, FirstOwner, RemoteFirstId, token))).IsTrue();
            var replacement = contender.Execute(PrepareCommand, ClaimCommand, SecondOwner, RemoteFirstId);
            var replacementCommit = PublishProposal(fixture.Second, replacement, timeProvider: clock);
            var confirmed = contender.Execute(ConfirmCommand, replacement[OperationIdKey]!.GetValue<string>(), replacementCommit);
            await Assert.That(confirmed[RemoteClaimKey]![TokenKey]!.GetValue<string>()).IsNotEqualTo(token);
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>An explicit renewal receives four hours while publication remains bounded by the predecessor.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RemoteExplicitRenewalExtendsFromRenewalTime()
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var start = TimeProvider.System.GetUtcNow();
            var clock = new PublicationTimeProvider(start);
            var owner = new AgentWork(fixture.First, null, RemoteName, RemoteBranch, clock);
            var proposal = owner.Execute(PrepareCommand, ClaimCommand, FirstOwner, RemoteFirstId);
            var commit = PublishProposal(fixture.First, proposal, timeProvider: clock);
            var claim = owner.Execute(ConfirmCommand, proposal[OperationIdKey]!.GetValue<string>(), commit);
            var token = claim[RemoteClaimKey]![TokenKey]!.GetValue<string>();

            clock.Advance(TimeSpan.FromHours(1));
            var renewal = owner.Execute(PrepareCommand, RenewCommand, FirstOwner, RemoteFirstId, token);
            await Assert.That(DateTimeOffset.Parse(renewal[PublicationKey]![ValidUntilKey]!.GetValue<string>(), CultureInfo.InvariantCulture))
                .IsEqualTo(start.AddHours(FourHourLeaseHours));
            var renewalCommit = PublishProposal(fixture.First, renewal, timeProvider: clock);
            _ = owner.Execute(ConfirmCommand, renewal[OperationIdKey]!.GetValue<string>(), renewalCommit);
            var visible = owner.Execute(RemoteListCommand)[ItemsKey]![0]![RemoteClaimKey]!;
            await Assert.That(DateTimeOffset.Parse(visible[RemoteExpiryKey]!.GetValue<string>(), CultureInfo.InvariantCulture))
                .IsEqualTo(start.AddHours(FourHourLeaseHours + 1));
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }

    /// <summary>An already published shorter lease keeps its deadline after the duration change.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RemotePreviouslyPublishedShortLeaseKeepsItsExpiry()
    {
        var fixture = CreateRemoteFixture();
        try
        {
            var start = TimeProvider.System.GetUtcNow();
            var clock = new PublicationTimeProvider(start);
            var owner = new AgentWork(fixture.First, null, RemoteName, RemoteBranch, clock);
            var contender = new AgentWork(fixture.Second, null, RemoteName, RemoteBranch, clock);
            var proposal = owner.Execute(PrepareCommand, ClaimCommand, FirstOwner, RemoteFirstId);
            var commit = PublishProposal(fixture.First, proposal, timeProvider: clock);
            var claim = owner.Execute(ConfirmCommand, proposal[OperationIdKey]!.GetValue<string>(), commit);
            var token = claim[RemoteClaimKey]![TokenKey]!.GetValue<string>();

            _ = Git(fixture.Second, RemotePull, RemoteFastForward, RemoteName, RemoteBranch);
            var path = Path.Combine(fixture.Second, QueueDirectory, QueueFile);
            var queue = JsonNode.Parse(await File.ReadAllTextAsync(path))!;
            var expiry = start.AddMinutes(PreviousLeaseMinutes);
            queue[RemoteCoordinationKey]![RemoteClaimsKey]![RemoteFirstId]![RemoteExpiryKey] = expiry.ToString("O", CultureInfo.InvariantCulture);
            await File.WriteAllTextAsync(path, queue.ToJsonString());
            CommitRemoteFixture(fixture.Second);
            _ = Git(fixture.Second, RemotePush, RemoteName, RemotePushTarget);

            clock.Advance(TimeSpan.FromMinutes(PreviousLeaseMinutes) - TimeSpan.FromTicks(1));
            await Assert.That(Rejected(() => contender.Execute(PrepareCommand, ClaimCommand, SecondOwner, RemoteFirstId))).IsTrue();
            var release = owner.Execute(PrepareCommand, RemoteRelease, FirstOwner, RemoteFirstId, token);
            await Assert.That(DateTimeOffset.Parse(release[PublicationKey]![ValidUntilKey]!.GetValue<string>(), CultureInfo.InvariantCulture))
                .IsEqualTo(expiry);

            clock.Advance(TimeSpan.FromTicks(1));
            await Assert.That(Rejected(() => owner.Execute(PrepareCommand, RemoteRelease, FirstOwner, RemoteFirstId, token))).IsTrue();
            var replacement = contender.Execute(PrepareCommand, ClaimCommand, SecondOwner, RemoteFirstId);
            await Assert.That(replacement[OwnershipGrantedKey]!.GetValue<bool>()).IsFalse();
        }
        finally
        {
            DeleteFixture(fixture.Root);
        }
    }
}

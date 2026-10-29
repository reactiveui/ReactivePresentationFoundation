// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json.Nodes;

namespace RPF.BuildTools;

/// <summary>Prepares private proposals and confirms explicitly published queue transitions.</summary>
/// <param name="root">The local repository.</param>
/// <param name="shared">The private coordination directory.</param>
/// <param name="remote">The Git remote.</param>
/// <param name="branch">The authority branch.</param>
/// <param name="time">The operation clock.</param>
internal sealed class AgentWorkRemote(string root, string shared, string remote, string branch, TimeProvider time)
{
    /// <summary>Capability grant indicator.</summary>
    private const string OwnershipGrantedKey = "ownershipGranted";

    /// <summary>Protocol field or operation name.</summary>
    private const string DeadlineKey = "validUntilUtc";

    /// <summary>Completion transition name.</summary>
    private const string CompleteCommand = "complete";

    /// <summary>Protocol field or operation name.</summary>
    private const string BranchKey = "branch";

    /// <summary>Protocol field or operation name.</summary>
    private const string ArgumentsKey = "arguments";

    /// <summary>Protocol field or operation name.</summary>
    private const string PublicationKey = "publication";

    /// <summary>Protocol field or operation name.</summary>
    private const string ResultKey = "result";

    /// <summary>Protocol field or operation name.</summary>
    private const string QueueKey = "queue";

    /// <summary>Protocol field or operation name.</summary>
    private const string OperationKey = "operationId";

    /// <summary>Protocol field or operation name.</summary>
    private const string CheckpointCommand = "checkpoint";

    /// <summary>Protocol field or operation name.</summary>
    private const string OperationsKey = "operations";

    /// <summary>Protocol field or operation name.</summary>
    private const string RecordKey = "record";

    /// <summary>Protocol field or operation name.</summary>
    private const string CoordinationKey = "coordination";

    /// <summary>Read-only Git transport.</summary>
    private readonly AgentWorkRemoteGit _git = new(root, remote, branch);

    /// <summary>Reads the authority without publishing any changes.</summary>
    /// <param name="command">List, prepare or confirm.</param>
    /// <param name="arguments">The operation arguments.</param>
    /// <param name="verifyCommit">The implementation validator.</param>
    /// <returns>A listing, private proposal or confirmed receipt.</returns>
    internal JsonObject Execute(string command, string[] arguments, Action<JsonObject, string> verifyCommit)
    {
        if (command is not "list" and not "prepare" and not "confirm")
        {
            throw new InvalidOperationException("Remote transitions require prepare, explicit GitHub publication with an expected-tip lease, then confirm. This tool never commits or pushes.");
        }

        File.WriteAllText(Path.Combine(shared, "remote-authority"), "Explicit GitHub queue publication protocol 1");
        var snapshot = _git.Read();
        var context = new AgentWorkContext(snapshot.Queue, time.GetUtcNow());
        var reconciliation = AgentWorkLegacy.Reconciliation(
            snapshot.Queue,
            shared,
            time.GetUtcNow(),
            (id, receipt) => _git.HasCheckpointWitness(snapshot.Commit, id, receipt) || _git.HasMigratedCheckpointWitness(snapshot.Queue, id, receipt));
        if (command == "list")
        {
            var listing = context.List();
            listing["reconciliationRequired"] = reconciliation;
            return listing;
        }

        if (reconciliation is not null && command != "confirm")
        {
            throw new InvalidOperationException(reconciliation);
        }

        return command == "prepare" ? Prepare(snapshot, context, arguments, verifyCommit) : Confirm(snapshot, context, arguments);
    }

    /// <summary>Identifies commands whose confirmed receipt may confer a live capability.</summary>
    /// <param name="command">The confirmed operation.</param>
    /// <returns>Whether ownership may be granted.</returns>
    private static bool GrantsOwnership(string command) => IsClaim(command) || command is "renew" or CheckpointCommand;

    /// <summary>Applies a proposed transition only to an isolated document.</summary>
    /// <param name="context">The isolated queue.</param>
    /// <param name="request">The validated operation.</param>
    /// <param name="verifyCommit">The implementation validator.</param>
    /// <returns>The private operation receipt.</returns>
    private static JsonObject Apply(AgentWorkContext context, AgentWorkRequest request, Action<JsonObject, string> verifyCommit)
    {
        var target = context.Find(request);
        if (IsClaim(request.Command))
        {
            return context.Claim(target, request);
        }

        context.VerifyOwner(target, request);
        if (request.Command is CheckpointCommand or CompleteCommand)
        {
            verifyCommit(target, request.Commit);
        }

        return request.Command switch
        {
            "renew" => context.Renew(target),
            "release" => context.Release(target),
            CheckpointCommand => context.Checkpoint(target, request),
            CompleteCommand => context.Complete(target, request),
            _ => throw new ArgumentException("Unknown transition.", nameof(request)),
        };
    }

    /// <summary>Writes a private proposal with flushed atomic replacement.</summary>
    /// <param name="path">The private destination.</param>
    /// <param name="proposal">The private proposal and capability.</param>
    private static void WriteProposal(string path, JsonObject proposal)
    {
        var temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, proposal, AgentWorkJsonContext.Default.JsonObject);
                stream.Flush(true);
            }

            File.Move(temporary, path);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    /// <summary>Recognizes transitions that create a fresh capability.</summary>
    /// <param name="command">The transition name.</param>
    /// <returns>Whether this is a claim transition.</returns>
    private static bool IsClaim(string command) => command is "claim" or "claim-next";

    /// <summary>Captures the predecessor lease deadline before proposing any renewal.</summary>
    /// <param name="queue">The predecessor authority.</param>
    /// <param name="context">The validated context.</param>
    /// <param name="request">The proposed transition.</param>
    /// <returns>The predecessor deadline, or null for a fresh claim.</returns>
    private static string? ReadDeadline(JsonObject queue, AgentWorkContext context, AgentWorkRequest request)
    {
        if (IsClaim(request.Command))
        {
            return null;
        }

        var target = context.Find(request);
        context.VerifyOwner(target, request);
        return queue[CoordinationKey]!["claims"]![target["id"]!.GetValue<string>()]!["expiresUtc"]!.GetValue<string>();
    }

    /// <summary>Builds a candidate without granting ownership or publishing it.</summary>
    /// <param name="snapshot">The fresh GitHub snapshot.</param>
    /// <param name="context">The isolated validated context.</param>
    /// <param name="arguments">The transition followed by its arguments.</param>
    /// <param name="verifyCommit">The implementation validator.</param>
    /// <returns>The private proposal and explicit publication parameters.</returns>
    private JsonObject Prepare(AgentWorkRemoteSnapshot snapshot, AgentWorkContext context, string[] arguments, Action<JsonObject, string> verifyCommit)
    {
        if (arguments.Length == 0)
        {
            throw new ArgumentException("prepare requires a transition name.", nameof(arguments));
        }

        var request = new AgentWorkRequest(arguments[0], arguments[1..]);
        var targetId = context.Find(request)["id"]!.GetValue<string>();
        var deadline = ReadDeadline(snapshot.Queue, context, request);
        var result = Apply(context, request, verifyCommit);
        VerifyHandoff(request, snapshot.Commit);

        var operation = Guid.NewGuid().ToString("N");
        var queue = context.Export();
        deadline ??= queue[CoordinationKey]!["claims"]![targetId]!["expiresUtc"]!.GetValue<string>();
        var record = new JsonObject
        {
            ["id"] = result["id"]!.DeepClone(), ["owner"] = request.Owner, ["command"] = request.Command, ["baseCommit"] = snapshot.Commit, [DeadlineKey] = deadline,
        };
        queue[CoordinationKey]![OperationsKey] ??= new JsonObject();
        queue[CoordinationKey]![OperationsKey]![operation] = record.DeepClone();
        var publication = new JsonObject
        {
            [BranchKey] = branch,
            ["path"] = AgentWorkRemoteGit.QueuePath,
            ["sha"] = snapshot.Blob,
            ["expectedCommit"] = snapshot.Commit,
            ["content"] = AgentWork.Format(queue),
            ["message"] = $"chore(agents): {request.Command} work queue",
            [DeadlineKey] = deadline,
        };
        var originalArguments = new JsonArray();
        foreach (var argument in arguments)
        {
            JsonNode? value = JsonValue.Create(argument, AgentWorkJsonContext.Default.String);
            originalArguments.Add(value);
        }

        var proposal = new JsonObject { [OperationKey] = operation, [ArgumentsKey] = originalArguments, [ResultKey] = result.DeepClone(), [RecordKey] = record, [QueueKey] = queue };
        VerifyDeadline(proposal);
        var directory = Path.Combine(shared, "proposals");
        _ = Directory.CreateDirectory(directory);
        WriteProposal(Path.Combine(directory, $"{operation}.json"), proposal);
        return new JsonObject { [OperationKey] = operation, [OwnershipGrantedKey] = false, [PublicationKey] = publication, ["privateReceipt"] = result };
    }

    /// <summary>Requires published implementation ancestry for durable handoffs.</summary>
    /// <param name="request">The handoff request.</param>
    /// <param name="authority">The prepared authority commit.</param>
    private void VerifyHandoff(AgentWorkRequest request, string authority)
    {
        if (request.Command is not CheckpointCommand and not CompleteCommand || _git.IsAncestor(request.Commit, authority))
        {
            return;
        }

        throw new InvalidOperationException("Implementation commit must already be published in the authority branch history.");
    }

    /// <summary>Confirms a proposal against freshly fetched published state.</summary>
    /// <param name="snapshot">The fresh authority snapshot.</param>
    /// <param name="context">The fresh validated context.</param>
    /// <param name="arguments">The private operation identifier and explicitly published commit.</param>
    /// <returns>The confirmed receipt, granting ownership only for a live capability.</returns>
    private JsonObject Confirm(AgentWorkRemoteSnapshot snapshot, AgentWorkContext context, string[] arguments)
    {
        if (arguments.Length != 2 || !Guid.TryParseExact(arguments[0], "N", out _))
        {
            throw new ArgumentException("confirm requires the private operationId and explicitly published commit SHA.", nameof(arguments));
        }

        var operation = arguments[0];
        var proposal = JsonNode.Parse(File.ReadAllText(Path.Combine(shared, "proposals", $"{operation}.json")))!.AsObject();
        VerifyDeadline(proposal);
        _git.VerifyPublication(proposal, arguments[1], snapshot.Commit);
        if (!JsonNode.DeepEquals(proposal[RecordKey], snapshot.Queue[CoordinationKey]?[OperationsKey]?[operation]))
        {
            throw new InvalidOperationException("Proposal is not published in the current GitHub queue; no ownership is granted.");
        }

        if (!_git.IsAncestor(proposal[RecordKey]!["baseCommit"]!.GetValue<string>(), snapshot.Commit))
        {
            throw new InvalidOperationException("Published proposal history does not extend its prepared authority snapshot.");
        }

        var result = proposal[ResultKey]!.DeepClone().AsObject();
        AgentWorkRemoteConfirmation.Verify(context, snapshot.Queue, proposal, result);
        VerifyDeadline(proposal);
        var deadline = DateTimeOffset.Parse(proposal[RecordKey]![DeadlineKey]!.GetValue<string>(), System.Globalization.CultureInfo.InvariantCulture);
        var command = proposal[RecordKey]!["command"]!.GetValue<string>();
        var grantsOwnership = GrantsOwnership(command);
        result[OwnershipGrantedKey] = false;
        result[OperationKey] = operation;
        result["coordinationCommit"] = arguments[1];
        result["verifiedAuthorityCommit"] = snapshot.Commit;
        var liveResult = result.DeepClone().AsObject();
        liveResult[OwnershipGrantedKey] = grantsOwnership;
        AgentWorkLegacy.Confirm(
            snapshot.Queue,
            shared,
            proposal,
            result,
            time.GetUtcNow(),
            (id, receipt) => _git.HasCheckpointWitness(snapshot.Commit, id, receipt) || _git.HasMigratedCheckpointWitness(snapshot.Queue, id, receipt),
            () =>
            {
                VerifyDeadline(proposal);
                if (!_git.IsCurrent(snapshot.Commit))
                {
                    throw new InvalidOperationException("GitHub authority changed during confirmation; retry confirm against fresh state before starting work.");
                }

                VerifyDeadline(proposal);
            });

        // The atomic ledger replacement is the local reconciliation commit point.
        // All rejection and receipt construction precede it. Expiry or an unavailable
        // clock after that point withdraws the grant without rejecting persisted work.
        return grantsOwnership && HasLiveDeadline(deadline) ? liveResult : result;
    }

    /// <summary>Fails closed on postcommit clock failure without rejecting a persisted reconciliation.</summary>
    /// <param name="deadline">The parsed capability deadline.</param>
    /// <returns>Whether ownership is still live at the final clock observation.</returns>
    private bool HasLiveDeadline(DateTimeOffset deadline)
    {
        try
        {
            return deadline > time.GetUtcNow();
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>Rejects publication or confirmation after the prepared capability deadline.</summary>
    /// <param name="proposal">The private operation proposal.</param>
    private void VerifyDeadline(JsonObject proposal)
    {
        var deadline = proposal[RecordKey]![DeadlineKey]!.GetValue<string>();
        if (DateTimeOffset.Parse(deadline, System.Globalization.CultureInfo.InvariantCulture) > time.GetUtcNow())
        {
            return;
        }

        throw new InvalidOperationException("Proposal deadline elapsed; no ownership is granted. A late external publication requires explicit reconciliation.");
    }
}

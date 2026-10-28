// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json.Nodes;

namespace RPF.BuildTools;

/// <summary>Validates live capabilities and receipts after explicit external publication.</summary>
internal static class AgentWorkRemoteConfirmation
{
    /// <summary>Protocol field or operation name.</summary>
    private const string TokenHashKey = "tokenHash";

    /// <summary>Protocol field or operation name.</summary>
    private const string QueueKey = "queue";

    /// <summary>Protocol field or operation name.</summary>
    private const string ClaimsKey = "claims";

    /// <summary>Protocol field or operation name.</summary>
    private const string ArgumentsKey = "arguments";

    /// <summary>Protocol field or operation name.</summary>
    private const string CoordinationKey = "coordination";

    /// <summary>Protocol field or operation name.</summary>
    private const string ClaimKey = "claim";

    /// <summary>Validates a prepared operation against freshly fetched GitHub state.</summary>
    /// <param name="context">The live context.</param>
    /// <param name="queue">The live queue.</param>
    /// <param name="proposal">The private proposal.</param>
    /// <param name="result">The private result.</param>
    internal static void Verify(AgentWorkContext context, JsonObject queue, JsonObject proposal, JsonObject result)
    {
        var command = proposal["record"]!["command"]!.GetValue<string>();
        var id = result["id"]!.GetValue<string>();
        if (command == "complete")
        {
            Match(proposal[QueueKey]![CoordinationKey]!["completed"]![id], queue[CoordinationKey]!["completed"]?[id]);
            return;
        }

        var arguments = new List<string>();
        foreach (var node in proposal[ArgumentsKey]!.AsArray())
        {
            arguments.Add(node!.GetValue<string>());
        }

        var request = command is ClaimKey or "claim-next"
            ? new AgentWorkRequest("renew", [result[ClaimKey]!["owner"]!.GetValue<string>(), id, result[ClaimKey]!["token"]!.GetValue<string>()])
            : new AgentWorkRequest(command, arguments.ToArray()[1..]);
        if (command == "release")
        {
            VerifyReleased(queue, id, request);
            return;
        }

        var target = context.Find(request);
        context.VerifyOwner(target, request);
        Match(proposal[QueueKey]![CoordinationKey]![ClaimsKey]![id]!["scopes"], queue[CoordinationKey]![ClaimsKey]![id]!["scopes"]);
        Match(proposal[QueueKey]![CoordinationKey]![ClaimsKey]![id]!["expiresUtc"], queue[CoordinationKey]![ClaimsKey]![id]!["expiresUtc"]);
        if (command != "checkpoint")
        {
            return;
        }

        Match(FindItem(proposal[QueueKey]!.AsObject(), id)["lastCheckpoint"], target["lastCheckpoint"]);
    }

    /// <summary>Ensures a published release did not leave its old capability active.</summary>
    /// <param name="queue">The live authority.</param>
    /// <param name="id">The released identity.</param>
    /// <param name="request">The private release request.</param>
    private static void VerifyReleased(JsonObject queue, string id, AgentWorkRequest request)
    {
        var claim = queue[CoordinationKey]![ClaimsKey]?[id];
        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(request.Token)));
        var actualHash = claim?[TokenHashKey]?.GetValue<string>() ?? string.Empty;
        if (claim?["owner"]?.GetValue<string>() != request.Owner || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(actualHash), Encoding.UTF8.GetBytes(tokenHash)))
        {
            return;
        }

        throw new InvalidOperationException("Published release still retains its original capability; reconcile before continuing.");
    }

    /// <summary>Requires exact published receipt or claimed scopes.</summary>
    /// <param name="expected">The prepared value.</param>
    /// <param name="actual">The freshly published value.</param>
    private static void Match(JsonNode? expected, JsonNode? actual)
    {
        if (expected is not null && JsonNode.DeepEquals(expected, actual))
        {
            return;
        }

        throw new InvalidOperationException("Published operation no longer matches its prepared receipt or owned scopes.");
    }

    /// <summary>Finds a task's prepared tracked receipt.</summary>
    /// <param name="queue">The prepared queue.</param>
    /// <param name="id">The task identity.</param>
    /// <returns>The matching task.</returns>
    private static JsonObject FindItem(JsonObject queue, string id)
    {
        foreach (var node in queue["items"]!.AsArray())
        {
            var item = node!.AsObject();
            if (item[nameof(id)]!.GetValue<string>() == id)
            {
                return item;
            }
        }

        throw new InvalidDataException("Prepared task is missing.");
    }
}

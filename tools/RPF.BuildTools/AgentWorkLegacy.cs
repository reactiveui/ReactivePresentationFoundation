// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text.Json.Nodes;

namespace RPF.BuildTools;

/// <summary>Reconciles legacy local state once before selecting remote authority.</summary>
internal static partial class AgentWorkLegacy
{
    /// <summary>Returns a reconciliation warning, retaining read-only queue access.</summary>
    /// <param name="queue">The freshly fetched queue.</param>
    /// <param name="shared">The private local ledger directory.</param>
    /// <param name="now">The operation clock snapshot.</param>
    /// <param name="checkpointWitness">Verifies exact historical checkpoint publication.</param>
    /// <returns>A warning, or null when the legacy state is reconciled.</returns>
    internal static string? Reconciliation(JsonObject queue, string shared, DateTimeOffset now, Func<string, JsonNode, bool> checkpointWitness)
    {
        var path = Path.Combine(shared, "state.json");
        if (!File.Exists(path))
        {
            return null;
        }

        var content = File.ReadAllBytes(path);
        var state = JsonNode.Parse(content)!.AsObject();
        return Validate(queue, state, now, checkpointWitness);
    }

    /// <summary>Validates every remaining legacy claim and handoff.</summary>
    /// <param name="queue">The freshly fetched authority.</param>
    /// <param name="state">The proposed local ledger.</param>
    /// <param name="now">The operation clock snapshot.</param>
    /// <param name="checkpointWitness">Verifies exact historical checkpoint publication.</param>
    /// <returns>A reconciliation warning, or null.</returns>
    private static string? Validate(JsonObject queue, JsonObject state, DateTimeOffset now, Func<string, JsonNode, bool> checkpointWitness)
    {
        foreach (var entry in state["claims"]!.AsObject())
        {
            if (!ClaimMatches(queue, entry.Key, entry.Value!.AsObject(), now))
            {
                return "Active local legacy lease requires explicit remote reconciliation before remote work.";
            }
        }

        return !ReceiptsMatch(queue, state, "completed", "completion", checkpointWitness) || !ReceiptsMatch(queue, state, "checkpoints", "lastCheckpoint", checkpointWitness)
            ? "Local legacy handoff evidence requires explicit remote reconciliation before remote work."
            : null;
    }

    /// <summary>Checks a live private legacy capability against its published reservation.</summary>
    /// <param name="queue">The authoritative document.</param>
    /// <param name="id">The task identifier.</param>
    /// <param name="claim">The local private claim.</param>
    /// <param name="now">The operation clock snapshot.</param>
    /// <returns>Whether the claim is expired or explicitly reconciled.</returns>
    private static bool ClaimMatches(JsonObject queue, string id, JsonObject claim, DateTimeOffset now)
    {
        var expiry = DateTimeOffset.Parse(claim["expiresUtc"]!.GetValue<string>(), CultureInfo.InvariantCulture);
        if (expiry <= now)
        {
            return true;
        }

        var published = queue["coordination"]?["claims"]?[id]?.AsObject();
        if (published is null || !IdentityMatches(published, claim))
        {
            return false;
        }

        if (DateTimeOffset.Parse(published["expiresUtc"]!.GetValue<string>(), CultureInfo.InvariantCulture) < expiry)
        {
            return false;
        }

        return TokenMatches(published, claim);
    }

    /// <summary>Checks owner identity and exact owned prefixes.</summary>
    /// <param name="published">The published reservation.</param>
    /// <param name="claim">The legacy claim.</param>
    /// <returns>Whether both identify the same owned work.</returns>
    private static bool IdentityMatches(JsonObject published, JsonObject claim) =>
        published["owner"]?.GetValue<string>() == claim["owner"]?.GetValue<string>() && JsonNode.DeepEquals(published["scopes"], claim["scopes"]);

    /// <summary>Checks the private capability without publishing it.</summary>
    /// <param name="published">The remote reservation.</param>
    /// <param name="claim">The private legacy claim.</param>
    /// <returns>Whether the private capability matches the remote digest.</returns>
    private static bool TokenMatches(JsonObject published, JsonObject claim)
    {
        var token = claim["token"]?.GetValue<string>();
        var expected = token is null ? claim["tokenHash"]?.GetValue<string>() : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        var actual = published["tokenHash"]?.GetValue<string>();
        return expected is not null && actual is not null &&
            CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected.ToUpperInvariant()), Encoding.UTF8.GetBytes(actual.ToUpperInvariant()));
    }

    /// <summary>Checks durable receipts before retiring the local ledger.</summary>
    /// <param name="queue">The authoritative queue.</param>
    /// <param name="state">The legacy private ledger.</param>
    /// <param name="collection">The receipt collection name.</param>
    /// <param name="field">The tracked task receipt field.</param>
    /// <param name="checkpointWitness">Verifies exact historical checkpoint publication.</param>
    /// <returns>Whether all receipts are already represented remotely.</returns>
    private static bool ReceiptsMatch(JsonObject queue, JsonObject state, string collection, string field, Func<string, JsonNode, bool> checkpointWitness)
    {
        if (state[collection] is not JsonObject receipts)
        {
            return true;
        }

        foreach (var entry in receipts)
        {
            if (AgentWorkReceipt.Equivalent(entry.Value, queue["coordination"]?[collection]?[entry.Key]))
            {
                continue;
            }

            if (CurrentReceiptMatches(queue, entry.Key, field, entry.Value))
            {
                continue;
            }

            if (collection != "checkpoints" || entry.Value is null || !checkpointWitness(entry.Key, entry.Value))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks an exact current tracked receipt.</summary>
    /// <param name="queue">The authoritative queue.</param>
    /// <param name="id">The task identity.</param>
    /// <param name="field">The receipt field.</param>
    /// <param name="receipt">The local receipt.</param>
    /// <returns>Whether the exact tracked receipt matches.</returns>
    private static bool CurrentReceiptMatches(JsonObject queue, string id, string field, JsonNode? receipt)
    {
        var item = FindItem(queue, id);
        return item is not null && AgentWorkReceipt.Equivalent(receipt, item[field]);
    }

    /// <summary>Finds a task by its exact identity.</summary>
    /// <param name="queue">The authoritative queue.</param>
    /// <param name="id">The task identifier.</param>
    /// <returns>The task or null.</returns>
    private static JsonObject? FindItem(JsonObject queue, string id)
    {
        foreach (var node in queue["items"]!.AsArray())
        {
            var item = node!.AsObject();
            if (item[nameof(id)]!.GetValue<string>() == id)
            {
                return item;
            }
        }

        return null;
    }
}

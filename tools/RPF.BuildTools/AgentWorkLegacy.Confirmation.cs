// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json.Nodes;

namespace RPF.BuildTools;

/// <summary>Retires only exactly matching legacy state after confirmed publication.</summary>
internal static partial class AgentWorkLegacy
{
    /// <summary>Protocol field or operation name.</summary>
    private const string CheckpointsKey = "checkpoints";

    /// <summary>Protocol field or operation name.</summary>
    private const string CompleteCommand = "complete";

    /// <summary>Reconciles one explicitly published transition while retaining unrelated state.</summary>
    /// <param name="queue">The freshly verified GitHub queue.</param>
    /// <param name="shared">The private ledger directory.</param>
    /// <param name="proposal">The private published proposal.</param>
    /// <param name="result">The verified receipt.</param>
    /// <param name="now">The operation clock snapshot.</param>
    /// <param name="checkpointWitness">Verifies exact historical checkpoint publication.</param>
    /// <param name="verifyAuthority">Revalidates authority freshness after provenance checks and before persistence.</param>
    internal static void Confirm(JsonObject queue, string shared, JsonObject proposal, JsonObject result, DateTimeOffset now, Func<string, JsonNode, bool> checkpointWitness, Action verifyAuthority)
    {
        var path = Path.Combine(shared, "state.json");
        if (!File.Exists(path))
        {
            verifyAuthority();
            return;
        }

        var state = JsonNode.Parse(File.ReadAllBytes(path))!.AsObject();
        var original = state.DeepClone();
        var id = result["id"]!.GetValue<string>();
        var command = proposal["record"]!["command"]!.GetValue<string>();
        if (command is "release" or CompleteCommand or "checkpoint")
        {
            ReconcileTarget(state, proposal, id, command);
        }

        var warning = Validate(queue, state, now, checkpointWitness);
        if (warning is not null)
        {
            throw new InvalidOperationException(warning);
        }

        if (JsonNode.DeepEquals(original, state))
        {
            verifyAuthority();
            return;
        }

        WriteReconciledState(path, state, verifyAuthority);
    }

    /// <summary>Reconciles only the task and capability proven by the publication.</summary>
    /// <param name="state">The private ledger.</param>
    /// <param name="proposal">The verified proposal.</param>
    /// <param name="id">The verified task identity.</param>
    /// <param name="command">The verified transition.</param>
    private static void ReconcileTarget(JsonObject state, JsonObject proposal, string id, string command)
    {
        var prepared = proposal["queue"]!.AsObject();
        var target = FindItem(prepared, id) ?? throw new InvalidDataException("Prepared task is missing.");
        if (state["claims"]![id] is JsonObject legacy)
        {
            var token = proposal["arguments"]![3]!.GetValue<string>();
            var expected = new JsonObject
            {
                ["owner"] = proposal["record"]!["owner"]!.DeepClone(),
                ["scopes"] = target["scopes"]!.DeepClone(),
                ["tokenHash"] = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))),
            };
            if (IdentityMatches(expected, legacy) && TokenMatches(expected, legacy) && command is "release" or CompleteCommand)
            {
                _ = state["claims"]!.AsObject().Remove(id);
            }
        }

        if (command == "checkpoint")
        {
            state[CheckpointsKey] ??= new JsonObject();
            state[CheckpointsKey]![id] = prepared["coordination"]![CheckpointsKey]![id]!.DeepClone();
        }
        else if (command == CompleteCommand)
        {
            state["completed"]![id] = prepared["coordination"]!["completed"]![id]!.DeepClone();
        }
    }

    /// <summary>Atomically persists the reconciled private ledger under the caller's lock.</summary>
    /// <param name="path">The existing ledger path.</param>
    /// <param name="state">The validated replacement.</param>
    /// <param name="verifyAuthority">Last rejecting validation, after staging and before the atomic commit point.</param>
    private static void WriteReconciledState(string path, JsonObject state, Action verifyAuthority)
    {
        var temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        var committed = false;
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, state, AgentWorkJsonContext.Default.JsonObject);
                stream.Flush(true);
            }

            verifyAuthority();
            File.Move(temporary, path, true);
            committed = true;
        }
        finally
        {
            if (!committed)
            {
                File.Delete(temporary);
            }
        }
    }
}

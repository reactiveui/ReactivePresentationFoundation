// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json.Nodes;

namespace RPF.BuildTools;

/// <summary>Verifies exact superseded checkpoint attestations against authoritative history.</summary>
internal sealed partial class AgentWorkRemoteGit
{
    /// <summary>Maximum queue-changing commits inspected for a historical witness.</summary>
    private const int HistoryLimit = 128;

    /// <summary>Finds exact historical publication without modifying any local ledger.</summary>
    /// <param name="authority">The freshly observed authoritative tip.</param>
    /// <param name="id">The task identity.</param>
    /// <param name="receipt">The exact local checkpoint attestation.</param>
    /// <returns>Whether exact publication and implementation ancestry are both proven.</returns>
    internal bool HasCheckpointWitness(string authority, string id, JsonNode receipt)
    {
        try
        {
            if (!ValidImplementation(receipt, authority))
            {
                return false;
            }

            var commits = Git("log", "--full-history", "--format=%H", $"--max-count={HistoryLimit}", authority, "--", QueuePath);
            foreach (var commit in commits.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var queue = JsonNode.Parse(Git("show", $"{commit}:{QueuePath}"))!.AsObject();
                if (ContainsCheckpoint(queue, id, receipt))
                {
                    return true;
                }
            }

            return false;
        }
        catch (Exception exception) when (exception is InvalidOperationException or JsonException or InvalidDataException or FormatException)
        {
            return false;
        }
    }

    /// <summary>Matches every attestation field against an actual published queue.</summary>
    /// <param name="queue">The historical authoritative queue.</param>
    /// <param name="id">The exact task identity.</param>
    /// <param name="receipt">The local checkpoint receipt.</param>
    /// <returns>Whether an exact published checkpoint exists.</returns>
    private static bool ContainsCheckpoint(JsonObject queue, string id, JsonNode receipt)
    {
        if (AgentWorkReceipt.Equivalent(receipt, queue["coordination"]?["checkpoints"]?[id]))
        {
            return true;
        }

        if (queue["items"] is not JsonArray items)
        {
            return false;
        }

        foreach (var node in items)
        {
            if (node is JsonObject item && item[nameof(id)]?.GetValue<string>() == id && AgentWorkReceipt.Equivalent(receipt, item["lastCheckpoint"]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks source ancestry without mistaking it for attestation publication.</summary>
    /// <param name="receipt">The local attestation.</param>
    /// <param name="authority">The current authoritative tip.</param>
    /// <returns>Whether the receipt identifies a full ancestor implementation SHA.</returns>
    private bool ValidImplementation(JsonNode receipt, string authority)
    {
        const int shaLength = 40;
        var commit = receipt["commit"]?.GetValue<string>();
        if (commit is null || commit.Length != shaLength)
        {
            return false;
        }

        foreach (var character in commit)
        {
            if (!Uri.IsHexDigit(character))
            {
                return false;
            }
        }

        return IsAncestor(commit, authority);
    }
}

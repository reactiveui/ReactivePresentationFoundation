// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json.Nodes;

namespace RPF.BuildTools;

/// <summary>Checks explicitly acknowledged historical branch evidence without granting a capability.</summary>
internal sealed partial class AgentWorkRemoteGit
{
    /// <summary>Verifies an exact archived receipt against a pinned, still published source branch.</summary>
    /// <param name="authorityQueue">The freshly observed authority queue, containing explicit migration evidence.</param>
    /// <param name="id">The task identity.</param>
    /// <param name="receipt">The unchanged private legacy receipt.</param>
    /// <returns>Whether publication on the named source branch is independently verifiable.</returns>
    internal bool HasMigratedCheckpointWitness(JsonObject authorityQueue, string id, JsonNode receipt)
    {
        if (authorityQueue["coordination"]?["legacyCheckpointEvidence"] is not JsonArray entries)
        {
            return false;
        }

        foreach (var node in entries)
        {
            if (VerifyMigrationEntry(node, id, receipt))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Recognizes immutable SHA-1 commit identities without revision expressions.</summary>
    /// <param name="value">The proposed identity.</param>
    /// <returns>Whether the value is a full hexadecimal identity.</returns>
    private static bool FullSha(string value)
    {
        if (value.Length != 40)
        {
            return false;
        }

        foreach (var character in value)
        {
            if (!Uri.IsHexDigit(character))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Requires a separately labeled record containing only the five provenance fields.</summary>
    /// <param name="node">The explicitly acknowledged evidence.</param>
    /// <param name="id">The task identity.</param>
    /// <param name="receipt">The unchanged legacy receipt.</param>
    /// <returns>Whether this record acknowledges precisely the same receipt.</returns>
    private static bool MigrationEntryMatches(JsonNode? node, string id, JsonNode receipt) =>
        node is JsonObject evidence && evidence.Count == 5 && evidence[nameof(id)]?.GetValue<string>() == id &&
        evidence["classification"]?.GetValue<string>() == "historical-branch-checkpoint" && AgentWorkReceipt.Equivalent(receipt, evidence[nameof(receipt)]);

    /// <summary>Bounds the explicitly named source reference before transport or revision lookup.</summary>
    /// <param name="sourceBranch">The source branch name.</param>
    /// <returns>Whether the name is nonempty and reasonably bounded.</returns>
    private static bool ValidSourceBranch(string sourceBranch) => !string.IsNullOrWhiteSpace(sourceBranch) && sourceBranch.Length <= 256;

    /// <summary>Rejects unverifiable provenance while leaving every private claim and receipt untouched.</summary>
    /// <param name="node">The explicitly acknowledged evidence.</param>
    /// <param name="id">The task identity.</param>
    /// <param name="receipt">The unchanged legacy receipt.</param>
    /// <returns>Whether exact publication on the named source branch is proven.</returns>
    private bool VerifyMigrationEntry(JsonNode? node, string id, JsonNode receipt)
    {
        try
        {
            return MigrationEntryMatches(node, id, receipt) && VerifyMigrationSource(node!.AsObject(), id, receipt);
        }
        catch (Exception exception) when (exception is InvalidOperationException or JsonException or InvalidDataException or FormatException or ArgumentException)
        {
            return false;
        }
    }

    /// <summary>Checks a pinned source publication against stable observations of its exact branch.</summary>
    /// <param name="evidence">The labeled evidence record.</param>
    /// <param name="id">The task identity.</param>
    /// <param name="receipt">The unchanged legacy receipt.</param>
    /// <returns>Whether source ancestry and exact receipt publication are proven.</returns>
    private bool VerifyMigrationSource(JsonObject evidence, string id, JsonNode receipt)
    {
        var sourceBranch = evidence["sourceBranch"]?.GetValue<string>();
        var publication = evidence["sourcePublication"]?.GetValue<string>();
        if (sourceBranch is null || !ValidSourceBranch(sourceBranch) || publication is null || !FullSha(publication))
        {
            return false;
        }

        _ = Git("check-ref-format", $"refs/heads/{sourceBranch}");
        var tip = SourceTip(sourceBranch);

        AcquireSourceObjects(publication, tip);

        return IsAncestor(publication, tip) && SourceReceiptMatches(publication, id, receipt) && SourceTip(sourceBranch) == tip;
    }

    /// <summary>Acquires missing objects only for an independently observed immutable remote tip.</summary>
    /// <param name="publication">The pinned historical publication.</param>
    /// <param name="tip">The full source tip observed on the configured authority remote.</param>
    private void AcquireSourceObjects(string publication, string tip)
    {
        if (IsAncestor(publication, tip))
        {
            return;
        }

        // No ref, FETCH_HEAD or shallow boundary is written. The existing process
        // timeout bounds transport time; immutable ancestry must still be proven.
        _ = Git("fetch", "--no-tags", "--no-write-fetch-head", "--refmap=", remote, tip);
    }

    /// <summary>Requires immutable implementation ancestry and the exact pinned queue receipt.</summary>
    /// <param name="publication">The pinned source publication.</param>
    /// <param name="id">The task identity.</param>
    /// <param name="receipt">The unchanged legacy receipt.</param>
    /// <returns>Whether the original source objects prove the receipt.</returns>
    private bool SourceReceiptMatches(string publication, string id, JsonNode receipt) =>
        ValidImplementation(receipt, publication) && JsonNode.Parse(Git("show", $"{publication}:{QueuePath}")) is JsonObject queue && ContainsCheckpoint(queue, id, receipt);

    /// <summary>Reads only an exact source branch from the configured authority remote.</summary>
    /// <param name="sourceBranch">The explicitly named source branch.</param>
    /// <returns>The observed full tip identity.</returns>
    private string SourceTip(string sourceBranch)
    {
        var reference = $"refs/heads/{sourceBranch}";
        var fields = Git("ls-remote", "--exit-code", remote, reference).Split('\t');
        return fields.Length == 2 && fields[1] == reference && FullSha(fields[0])
            ? fields[0]
            : throw new InvalidDataException("Cannot verify the exact historical source branch.");
    }
}

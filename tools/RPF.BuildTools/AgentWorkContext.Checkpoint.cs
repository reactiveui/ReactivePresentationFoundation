// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text.Json.Nodes;

namespace RPF.BuildTools;

/// <summary>Partial implementation handoff operations.</summary>
internal sealed partial class AgentWorkContext
{
    /// <summary>Records a tested partial implementation without releasing ownership.</summary>
    /// <param name="target">The owned item.</param>
    /// <param name="request">The verified arguments.</param>
    /// <returns>The checkpoint receipt.</returns>
    internal JsonObject Checkpoint(JsonObject target, AgentWorkRequest request)
    {
        var id = Text(target, "id");
        var receipt = new JsonObject
        {
            ["commit"] = request.Commit,
            ["summary"] = request.Summary,
            ["tests"] = request.Tests,
            ["nextActions"] = request.NextActions,
            ["recordedUtc"] = _now.ToString("O", CultureInfo.InvariantCulture),
            [OwnerKey] = request.Owner,
        };
        _state["checkpoints"]![id] = receipt;
        target[StatusKey] = "in-progress";
        target["lastCheckpoint"] = receipt.DeepClone();
        Save();
        UpdateHandoff();
        if (!_remote)
        {
            Write(_queuePath, _queue);
        }

        return Receipt(id, "checkpoint");
    }

    /// <summary>Reconciles shared checkpoint evidence into stale manifests.</summary>
    /// <param name="target">The work item.</param>
    /// <param name="id">The task identity.</param>
    private void ApplyCheckpoint(JsonObject target, string id)
    {
        if (_state["checkpoints"]![id] is not JsonNode checkpoint)
        {
            return;
        }

        target["lastCheckpoint"] = checkpoint.DeepClone();
    }
}

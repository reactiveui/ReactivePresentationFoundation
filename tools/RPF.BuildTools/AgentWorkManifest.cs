// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json.Nodes;

namespace RPF.BuildTools;

/// <summary>Validates tracked task identities, statuses, scopes and dependency ordering before mutation.</summary>
internal static class AgentWorkManifest
{
    /// <summary>Validates a queue document.</summary>
    /// <param name="queue">The tracked queue.</param>
    internal static void Validate(JsonObject queue)
    {
        var items = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
        foreach (var node in queue[nameof(items)]!.AsArray())
        {
            var item = node!.AsObject();
            var id = item["id"]!.GetValue<string>();
            if (string.IsNullOrWhiteSpace(id) || !items.TryAdd(id, item))
            {
                throw new InvalidDataException("Every work item needs a unique nonempty id.");
            }

            ValidateItem(item);
        }

        var visiting = new HashSet<string>(StringComparer.Ordinal);
        var visited = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in items.Keys)
        {
            Visit(id, items, visiting, visited);
        }
    }

    /// <summary>Validates an item's status and file scopes.</summary>
    /// <param name="item">The task object.</param>
    private static void ValidateItem(JsonObject item)
    {
        var status = item["status"]!.GetValue<string>();
        if (status is not "ready" and not "in-progress" and not "complete" and not "blocked")
        {
            throw new InvalidDataException("Task status must be ready, in-progress, complete or blocked.");
        }

        if (item["priority"]!.GetValue<int>() <= 0 || item["scopes"]!.AsArray().Count == 0)
        {
            throw new InvalidDataException("Tasks need a positive priority and nonempty owned scopes.");
        }

        foreach (var node in item["scopes"]!.AsArray())
        {
            ValidateScope(node!.GetValue<string>());
        }
    }

    /// <summary>Validates a normalized repository-relative scope prefix.</summary>
    /// <param name="scope">The prefix.</param>
    private static void ValidateScope(string scope)
    {
        if (string.IsNullOrWhiteSpace(scope) || Path.IsPathRooted(scope) || scope.Contains('\\', StringComparison.Ordinal))
        {
            throw new InvalidDataException("Scopes must be repository-relative prefixes with forward slashes.");
        }

        foreach (var segment in scope.Split('/'))
        {
            if (segment is "." or "..")
            {
                throw new InvalidDataException("Scopes cannot contain traversal segments.");
            }
        }
    }

    /// <summary>Visits dependencies and rejects missing references or cycles.</summary>
    /// <param name="id">The task identity.</param>
    /// <param name="items">The item index.</param>
    /// <param name="visiting">The active traversal path.</param>
    /// <param name="visited">The validated tasks.</param>
    private static void Visit(string id, Dictionary<string, JsonObject> items, HashSet<string> visiting, HashSet<string> visited)
    {
        if (visited.Contains(id))
        {
            return;
        }

        if (!items.TryGetValue(id, out var item) || !visiting.Add(id))
        {
            throw new InvalidDataException("Task dependencies must exist and cannot form cycles.");
        }

        foreach (var dependency in item["dependsOn"]!.AsArray())
        {
            Visit(dependency!.GetValue<string>(), items, visiting, visited);
        }

        _ = visiting.Remove(id);
        _ = visited.Add(id);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text.Json.Nodes;

namespace RPF.BuildTools;

/// <summary>Storage and readiness operations for the work ledger.</summary>
internal sealed partial class AgentWorkContext
{
    /// <summary>Tracked item collection key.</summary>
    private const string ItemsKey = "items";

    /// <summary>Reads a string field.</summary>
    /// <param name="item">The item value.</param>
    /// <param name="key">The key value.</param>
    /// <returns>The operation result.</returns>
    private static string Text(JsonObject item, string key) => item[key]?.GetValue<string>() ?? string.Empty;

    /// <summary>Reads an object document.</summary>
    /// <param name="path">The path value.</param>
    /// <returns>The operation result.</returns>
    private static JsonObject Read(string path) => JsonNode.Parse(File.ReadAllText(path))!.AsObject();

    /// <summary>Writes a flushed temporary file and atomically replaces its destination.</summary>
    /// <param name="path">The path value.</param>
    /// <param name="value">The JSON document.</param>
    private static void Write(string path, JsonObject value)
    {
        var temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, value, AgentWorkJsonContext.Default.JsonObject);
                stream.Flush(true);
            }

            File.Move(temporary, path, true);
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }
        }
    }

    /// <summary>Compares path-prefix scope ownership.</summary>
    /// <param name="first">The first value.</param>
    /// <param name="second">The second value.</param>
    /// <returns>The operation result.</returns>
    private static bool ScopesOverlap(JsonObject first, JsonObject second)
    {
        foreach (var a in first["scopes"]!.AsArray())
        {
            foreach (var b in second["scopes"]!.AsArray())
            {
                var left = a!.GetValue<string>();
                var right = b!.GetValue<string>();
                if (left.StartsWith(right, StringComparison.OrdinalIgnoreCase) || right.StartsWith(left, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Builds an operation receipt.</summary>
    /// <param name="id">The id value.</param>
    /// <param name="operation">The operation value.</param>
    /// <returns>The operation result.</returns>
    private JsonObject Receipt(string id, string operation)
    {
        UpdateHandoff();
        return new JsonObject { [nameof(id)] = id, [nameof(operation)] = operation, [NextKey] = _queue[NextKey]?.DeepClone() };
    }

    /// <summary>Formats a lease expiry.</summary>
    /// <returns>The operation result.</returns>
    private string Expiry() => (_now + TimeSpan.FromMinutes(LeaseMinutes)).ToString("O", CultureInfo.InvariantCulture);

    /// <summary>Checks effective completion.</summary>
    /// <param name="item">The item value.</param>
    /// <returns>The operation result.</returns>
    private bool Done(JsonObject item) => Text(item, StatusKey) == CompleteStatus || _completed.ContainsKey(Text(item, "id"));

    /// <summary>Checks whether a claim has not expired.</summary>
    /// <param name="id">The id value.</param>
    /// <returns>The operation result.</returns>
    private bool Active(string id) => _claims[id] is JsonObject claim && DateTimeOffset.Parse(Text(claim, ExpiryKey), CultureInfo.InvariantCulture) > _now;

    /// <summary>Checks readiness and dependencies.</summary>
    /// <param name="item">The item value.</param>
    /// <returns>The operation result.</returns>
    private bool Ready(JsonObject item)
    {
        if (Done(item) || Text(item, StatusKey) == "blocked" || Orphan(item) || Active(Text(item, "id")))
        {
            return false;
        }

        foreach (var dependency in item["dependsOn"]!.AsArray())
        {
            if (!DependencyDone(dependency!.GetValue<string>()))
            {
                return false;
            }
        }

        return ScopesAvailable(item);
    }

    /// <summary>Checks a required task's completion.</summary>
    /// <param name="id">The id value.</param>
    /// <returns>The operation result.</returns>
    private bool DependencyDone(string id)
    {
        foreach (var node in _queue[ItemsKey]!.AsArray())
        {
            var item = node!.AsObject();
            if (Text(item, "id") == id)
            {
                return Done(item);
            }
        }

        return false;
    }

    /// <summary>Returns the effective visible state.</summary>
    /// <param name="item">The item value.</param>
    /// <returns>The operation result.</returns>
    private string EffectiveStatus(JsonObject item)
    {
        if (Done(item))
        {
            return CompleteStatus;
        }

        if (Active(Text(item, "id")) || Orphan(item))
        {
            return "in-progress";
        }

        return Ready(item) ? "ready" : "blocked";
    }

    /// <summary>Checks overlapping active ownership.</summary>
    /// <param name="target">The target value.</param>
    /// <returns>Whether every scope is available.</returns>
    private bool ScopesAvailable(JsonObject target)
    {
        if (_remote)
        {
            foreach (var node in _queue[ItemsKey]!.AsArray())
            {
                var item = node!.AsObject();
                if (Orphan(item) && ScopesOverlap(target, item))
                {
                    return false;
                }
            }
        }

        foreach (var entry in _claims)
        {
            if (Active(entry.Key) && entry.Value is JsonObject other && ScopesOverlap(target, other))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Retains an unreconciled published task as a scope hold.</summary>
    /// <param name="item">The published task.</param>
    /// <returns>Whether ownership is missing and must be reconciled explicitly.</returns>
    private bool Orphan(JsonObject item) => _remote && Text(item, StatusKey) == "in-progress" && !_claims.ContainsKey(Text(item, "id"));

    /// <summary>Reconciles shared receipts and computes the prioritized next actions.</summary>
    private void UpdateHandoff()
    {
        var ready = new SortedDictionary<int, List<string>>();
        foreach (var node in _queue[ItemsKey]!.AsArray())
        {
            var item = node!.AsObject();
            var id = Text(item, "id");
            ApplyCheckpoint(item, id);
            if (Done(item))
            {
                item[StatusKey] = CompleteStatus;
                if (_completed[id] is JsonNode receipt)
                {
                    item["completion"] = receipt.DeepClone();
                }
            }

            if (Ready(item))
            {
                var priority = item["priority"]!.GetValue<int>();
                if (!ready.TryGetValue(priority, out var bucket))
                {
                    bucket = [];
                    ready.Add(priority, bucket);
                }

                bucket.Add(id);
            }
        }

        var next = new JsonArray();
        foreach (var bucket in ready.Values)
        {
            foreach (var id in bucket)
            {
                JsonNode? value = JsonValue.Create(id, AgentWorkJsonContext.Default.String);
                next.Add(value);
            }
        }

        _queue[NextKey] = next;
    }
}

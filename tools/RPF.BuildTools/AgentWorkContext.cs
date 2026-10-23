// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text.Json.Nodes;

namespace RPF.BuildTools;

/// <summary>Queue and shared ledger loaded while the caller holds the lock.</summary>
internal sealed partial class AgentWorkContext
{
    /// <summary>Session owner key.</summary>
    private const string OwnerKey = "owner";

    /// <summary>Status key.</summary>
    private const string StatusKey = "status";

    /// <summary>Complete status.</summary>
    private const string CompleteStatus = "complete";

    /// <summary>Claim expiry key.</summary>
    private const string ExpiryKey = "expiresUtc";

    /// <summary>Next ready key.</summary>
    private const string NextKey = "nextReady";

    /// <summary>Lease length in minutes.</summary>
    private const int LeaseMinutes = 30;

    /// <summary>Tracked queue path.</summary>
    private readonly string _queuePath;

    /// <summary>Shared ledger path.</summary>
    private readonly string _statePath;

    /// <summary>Tracked queue.</summary>
    private readonly JsonObject _queue;

    /// <summary>Shared ledger.</summary>
    private readonly JsonObject _state;

    /// <summary>Claim map.</summary>
    private readonly JsonObject _claims;

    /// <summary>Completion tombstones.</summary>
    private readonly JsonObject _completed;

    /// <summary>Operation clock snapshot.</summary>
    private readonly DateTimeOffset _now;

    /// <summary>Initializes a new instance of the <see cref="AgentWorkContext"/> class.</summary>
    /// <param name="root">The root value.</param>
    /// <param name="shared">The shared value.</param>
    /// <param name="now">The now value.</param>
    public AgentWorkContext(string root, string shared, DateTimeOffset now)
    {
        _queuePath = Path.Combine(root, ".agents", "work-items.json");
        _statePath = Path.Combine(shared, "state.json");
        _queue = Read(_queuePath);
        AgentWorkManifest.Validate(_queue);
        _state = File.Exists(_statePath) ? Read(_statePath) : new JsonObject { ["claims"] = new JsonObject(), ["completed"] = new JsonObject() };
        _claims = _state["claims"]!.AsObject();
        _completed = _state["completed"]!.AsObject();
        _now = now;
        if (_state["checkpoints"] is not null)
        {
            return;
        }

        _state["checkpoints"] = new JsonObject();
    }

    /// <summary>Lists effective status without modifying the tracked manifest.</summary>
    /// <returns>The operation result.</returns>
    internal JsonObject List()
    {
        foreach (var node in _queue["items"]!.AsArray())
        {
            var item = node!.AsObject();
            var key = Text(item, "id");
            item[StatusKey] = EffectiveStatus(item);
            ApplyCheckpoint(item, key);
            item["claim"] = Active(key) ? _claims[key]!.DeepClone() : null;
            if (_completed[key] is JsonNode receipt)
            {
                item["completion"] = receipt.DeepClone();
            }
        }

        UpdateHandoff();
        return _queue;
    }

    /// <summary>Finds an explicit item or the highest priority ready item.</summary>
    /// <param name="request">The request value.</param>
    /// <returns>The operation result.</returns>
    internal JsonObject Find(AgentWorkRequest request)
    {
        JsonObject? best = null;
        var priority = int.MaxValue;
        foreach (var node in _queue["items"]!.AsArray())
        {
            var item = node!.AsObject();
            if (request.Command != "claim-next" && Text(item, "id") == request.Id)
            {
                return item;
            }

            if (request.Command == "claim-next" && Ready(item) && (best is null || item[nameof(priority)]!.GetValue<int>() < priority))
            {
                best = item;
                priority = item[nameof(priority)]!.GetValue<int>();
            }
        }

        return best ?? throw new InvalidOperationException("No matching ready work item.");
    }

    /// <summary>Creates an exclusive capability after checking readiness and scope overlap.</summary>
    /// <param name="target">The target value.</param>
    /// <param name="request">The request value.</param>
    /// <returns>The operation result.</returns>
    internal JsonObject Claim(JsonObject target, AgentWorkRequest request)
    {
        if (!Ready(target))
        {
            throw new InvalidOperationException("Item is complete, leased or dependency blocked.");
        }

        var id = Text(target, "id");
        var claim = new JsonObject { [OwnerKey] = request.Owner, ["token"] = Guid.NewGuid().ToString("N"), [ExpiryKey] = Expiry() };
        claim["scopes"] = target["scopes"]!.DeepClone();
        _claims[id] = claim;
        return new JsonObject { [nameof(id)] = id, [nameof(claim)] = claim.DeepClone() };
    }

    /// <summary>Checks that the caller holds the active capability.</summary>
    /// <param name="target">The target value.</param>
    /// <param name="request">The request value.</param>
    internal void VerifyOwner(JsonObject target, AgentWorkRequest request)
    {
        var id = Text(target, "id");
        if (!Active(id) || _claims[id] is not JsonObject claim || Text(claim, OwnerKey) != request.Owner || string.IsNullOrWhiteSpace(request.Token))
        {
            throw new InvalidOperationException("Matching active owner and token required.");
        }

        var supplied = Encoding.UTF8.GetBytes(request.Token);
        var actual = Encoding.UTF8.GetBytes(Text(claim, "token"));
        if (CryptographicOperations.FixedTimeEquals(supplied, actual))
        {
            return;
        }

        throw new InvalidOperationException("Matching active owner and token required.");
    }

    /// <summary>Renews an active lease.</summary>
    /// <param name="target">The target value.</param>
    /// <returns>The operation result.</returns>
    internal JsonObject Renew(JsonObject target)
    {
        var id = Text(target, "id");
        _claims[id]![ExpiryKey] = Expiry();
        return Receipt(id, "renew");
    }

    /// <summary>Releases an active lease.</summary>
    /// <param name="target">The target value.</param>
    /// <returns>The operation result.</returns>
    internal JsonObject Release(JsonObject target)
    {
        var id = Text(target, "id");
        _ = _claims.Remove(id);
        return Receipt(id, "release");
    }

    /// <summary>Writes shared tombstones before the tracked queue handoff.</summary>
    /// <param name="target">The target value.</param>
    /// <param name="request">The request value.</param>
    /// <returns>The operation result.</returns>
    internal JsonObject Complete(JsonObject target, AgentWorkRequest request)
    {
        var id = Text(target, "id");
        _completed[id] = new JsonObject
        {
            ["commit"] = request.Commit,
            ["summary"] = request.Summary,
            ["tests"] = request.Tests,
            ["completedUtc"] = _now.ToString("O", CultureInfo.InvariantCulture),
            [OwnerKey] = request.Owner,
        };
        _ = _claims.Remove(id);
        Save();
        UpdateHandoff();
        Write(_queuePath, _queue);
        return Receipt(id, CompleteStatus);
    }

    /// <summary>Persists the shared ledger.</summary>
    internal void Save() => Write(_statePath, _state);
}

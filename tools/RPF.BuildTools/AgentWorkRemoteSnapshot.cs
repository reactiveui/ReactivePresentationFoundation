// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json.Nodes;

namespace RPF.BuildTools;

/// <summary>An immutable Git snapshot of the published authority.</summary>
/// <param name="Commit">The observed authority tip.</param>
/// <param name="Blob">The queue content identity.</param>
/// <param name="Queue">The parsed queue.</param>
internal sealed record AgentWorkRemoteSnapshot(string Commit, string Blob, JsonObject Queue);

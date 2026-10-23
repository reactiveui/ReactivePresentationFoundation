// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.Engine;

/// <summary>One unit of queued work for the media worker: an open or a command.</summary>
/// <param name="Open">The open request, or null for a command.</param>
/// <param name="Command">The command, when <paramref name="Open"/> is null.</param>
/// <param name="Epoch">The epoch the command was accepted under.</param>
internal sealed record QueuedWork(OpenRequest? Open, NativeCommand Command, long Epoch);

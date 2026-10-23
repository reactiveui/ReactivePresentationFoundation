// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.Engine;

/// <summary>The parameters of a request to open a source.</summary>
/// <param name="Path">The absolute local path.</param>
/// <param name="Generation">The source generation.</param>
/// <param name="Epoch">The epoch the open is valid under.</param>
/// <param name="Desired">The state to reach once open.</param>
/// <param name="Scrub">Whether scrubbing previews are wanted.</param>
/// <param name="Rate">The playback rate.</param>
/// <param name="Volume">The volume.</param>
/// <param name="Balance">The balance.</param>
/// <param name="Muted">Whether output is muted.</param>
internal sealed record OpenRequest(string Path, ulong Generation, long Epoch, uint Desired, bool Scrub, double Rate, double Volume, double Balance, bool Muted);

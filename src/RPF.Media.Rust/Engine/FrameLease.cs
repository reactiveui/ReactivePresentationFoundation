// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.Engine;

/// <summary>A frame lease: the session that issued it and the picture it keeps alive.</summary>
/// <param name="Session">The session handle.</param>
/// <param name="Pixels">The retained picture.</param>
internal sealed record FrameLease(ulong Session, PixelBuffer Pixels);

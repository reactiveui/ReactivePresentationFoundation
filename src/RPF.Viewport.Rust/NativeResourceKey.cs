// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Rust;

/// <summary>Separates resource kinds even when a caller supplies equal managed identities.</summary>
/// <param name="Kind">The native mesh/material kind.</param>
/// <param name="Id">The stable prepared identity.</param>
internal readonly record struct NativeResourceKey(uint Kind, ulong Id);

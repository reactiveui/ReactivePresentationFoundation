// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Rust.Engine;

/// <summary>Changes a session state snapshot in place.</summary>
/// <param name="state">The state to change.</param>
internal delegate void StateMutator(ref NativeState state);

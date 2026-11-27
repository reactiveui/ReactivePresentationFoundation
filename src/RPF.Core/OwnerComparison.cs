// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Core;

/// <summary>Compares the accepted owner pair after a store write, reading and updating a caller-owned state instead of a captured closure.</summary>
/// <typeparam name="TState">The caller state.</typeparam>
/// <param name="state">The state passed to the store write.</param>
/// <returns>Whether the pair is equal, or null when the typed values must be compared.</returns>
internal delegate bool? OwnerComparison<TState>(ref TState state);

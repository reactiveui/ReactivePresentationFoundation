// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Accessibility.Mirror;

/// <summary>Reads one value out of a node. Callers pass a static lambda, so reading allocates no closure.</summary>
/// <typeparam name="T">The type of the value.</typeparam>
/// <param name="node">The node.</param>
/// <returns>The value.</returns>
internal delegate T NodeReader<out T>(ref NodeData node);

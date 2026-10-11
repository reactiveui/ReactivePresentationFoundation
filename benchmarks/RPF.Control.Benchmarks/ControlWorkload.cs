// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Control.Benchmarks;

/// <summary>Identifies one control workload and its result-producing operation.</summary>
/// <param name="Control">The control label.</param>
/// <param name="Name">The workload label.</param>
/// <param name="Invoke">The measured operation.</param>
internal sealed record ControlWorkload(string Control, string Name, Func<long> Invoke);

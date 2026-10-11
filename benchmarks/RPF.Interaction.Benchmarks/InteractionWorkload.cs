// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Interaction.Benchmarks;

/// <summary>Describes a synchronous measured operation with setup and correctness checks outside measurement.</summary>
/// <param name="Control">The measured control or scheduling primitive.</param>
/// <param name="Name">The composite operation label.</param>
/// <param name="Invoke">The result-producing measured operation.</param>
/// <param name="Prepare">The unmeasured reset before calibration and sampling.</param>
/// <param name="Validate">The unmeasured invariant check after one operation.</param>
internal sealed record InteractionWorkload(string Control, string Name, Func<long> Invoke, Action Prepare, Action<long> Validate);

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.FallbackGuard.Benchmarks;

/// <summary>An item that the schema and parse workloads read.</summary>
public sealed class SampleItem
{
    /// <summary>Gets or sets the name.</summary>
    public string? Name { get; set; }

    /// <summary>Gets or sets the count.</summary>
    public int Count { get; set; }
}

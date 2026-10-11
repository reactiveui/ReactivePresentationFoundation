// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.FallbackGuard.Benchmarks;

/// <summary>A content collection that the parse workload fills.</summary>
[ContentProperty(nameof(Items))]
public sealed class SampleHolder
{
    /// <summary>Gets or sets the title.</summary>
    public string? Title { get; set; }

    /// <summary>Gets the items.</summary>
    public List<SampleItem> Items { get; } = [];
}

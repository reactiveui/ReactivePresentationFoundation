// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace DeferredFixture;

/// <summary>Provides a distinct owner for a nested compiled property.</summary>
public sealed class NestedParent
{
    /// <summary>Gets or sets the explicitly nested object.</summary>
    public NestedNode? Child { get; set; }

    /// <summary>Gets or sets the property serialized after the child.</summary>
    public string? Label { get; set; }
}

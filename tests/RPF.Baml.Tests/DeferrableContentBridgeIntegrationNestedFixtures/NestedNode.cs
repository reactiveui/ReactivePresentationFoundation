// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace DeferredFixture;

/// <summary>Tracks constructions of SDK-compiled nested resource nodes.</summary>
public sealed class NestedNode
{
    /// <summary>Initializes a new instance of the <see cref="NestedNode"/> class.</summary>
    public NestedNode() => Constructions++;

    /// <summary>Gets or sets the isolated test construction count.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets the explicitly nested object.</summary>
    public NestedNode? Child { get; set; }

    /// <summary>Gets or sets the compiled scalar value.</summary>
    public string? Label { get; set; }
}

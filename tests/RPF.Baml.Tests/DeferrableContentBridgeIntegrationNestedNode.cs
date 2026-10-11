// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>A potential member of a nested collection.</summary>
public sealed class DeferrableContentBridgeIntegrationNestedNode
{
    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationNestedNode"/> class.</summary>
    public DeferrableContentBridgeIntegrationNestedNode() => Constructions++;

    /// <summary>Gets or sets the number of node constructions.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets the node label.</summary>
    public string? Label { get; set; }
}

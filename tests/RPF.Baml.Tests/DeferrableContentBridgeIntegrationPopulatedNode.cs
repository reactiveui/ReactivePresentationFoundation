// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>A node added to a populated nested item.</summary>
public sealed class DeferrableContentBridgeIntegrationPopulatedNode
{
    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationPopulatedNode"/> class.</summary>
    public DeferrableContentBridgeIntegrationPopulatedNode() => Constructions++;

    /// <summary>Gets or sets the constructor count.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets the SDK node label.</summary>
    public string? Label { get; set; }
}

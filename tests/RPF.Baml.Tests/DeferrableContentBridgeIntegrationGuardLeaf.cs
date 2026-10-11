// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>An ordinary first list item in the compiled fixture.</summary>
public sealed class DeferrableContentBridgeIntegrationGuardLeaf
{
    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationGuardLeaf"/> class.</summary>
    public DeferrableContentBridgeIntegrationGuardLeaf() => Constructions++;

    /// <summary>Gets or sets the number of leaf constructions.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets the label declared in the SDK fixture.</summary>
    public string? Label { get; set; }
}

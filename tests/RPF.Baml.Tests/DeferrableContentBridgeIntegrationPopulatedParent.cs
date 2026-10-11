// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>An outer list of populated collection-valued items.</summary>
public sealed class DeferrableContentBridgeIntegrationPopulatedParent
{
    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationPopulatedParent"/> class.</summary>
    public DeferrableContentBridgeIntegrationPopulatedParent() => Constructions++;

    /// <summary>Gets or sets the constructor count.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets the collection getter count.</summary>
    public static int GetterCalls { get; set; }

    /// <summary>Gets the original outer list.</summary>
    public List<DeferrableContentBridgeIntegrationPopulatedItem> OriginalChildren { get; } = [];

    /// <summary>Gets the outer list used by the compiled resource.</summary>
    public List<DeferrableContentBridgeIntegrationPopulatedItem> Children
    {
        get
        {
            GetterCalls++;
            return OriginalChildren;
        }
    }
}

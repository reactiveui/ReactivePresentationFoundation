// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>Provides a list whose elements are themselves collection objects.</summary>
public sealed class DeferrableContentBridgeIntegrationNestedParent
{
    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationNestedParent"/> class.</summary>
    public DeferrableContentBridgeIntegrationNestedParent() => Constructions++;

    /// <summary>Gets or sets the number of parent constructions.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets the number of collection getter calls.</summary>
    public static int GetterCalls { get; set; }

    /// <summary>Gets the original list to observe retrieval identity.</summary>
    public List<DeferrableContentBridgeIntegrationNestedItem> OriginalChildren { get; } = [];

    /// <summary>Gets the collection populated by the compiled resource.</summary>
    public List<DeferrableContentBridgeIntegrationNestedItem> Children
    {
        get
        {
            GetterCalls++;
            return OriginalChildren;
        }
    }
}

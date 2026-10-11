// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>An outer list used for complex members following nested Items.</summary>
public sealed class DeferrableContentBridgeIntegrationComplexAfterParent
{
    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationComplexAfterParent"/> class.</summary>
    public DeferrableContentBridgeIntegrationComplexAfterParent() => Constructions++;

    /// <summary>Gets or sets the parent constructor count.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets the outer collection getter count.</summary>
    public static int GetterCalls { get; set; }

    /// <summary>Gets the original outer collection.</summary>
    public List<DeferrableContentBridgeIntegrationComplexAfterItem> OriginalChildren { get; } = [];

    /// <summary>Gets the collection populated by compiled BAML.</summary>
    public List<DeferrableContentBridgeIntegrationComplexAfterItem> Children
    {
        get
        {
            GetterCalls++;
            return OriginalChildren;
        }
    }
}

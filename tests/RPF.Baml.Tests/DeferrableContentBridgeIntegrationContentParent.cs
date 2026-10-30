// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>An outer list whose item overrides its XAML content property.</summary>
public sealed class DeferrableContentBridgeIntegrationContentParent
{
    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationContentParent"/> class.</summary>
    public DeferrableContentBridgeIntegrationContentParent() => Constructions++;

    /// <summary>Gets or sets the constructor count.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets the number of outer list getter calls.</summary>
    public int ChildrenGetterCalls { get; private set; }

    /// <summary>Gets the original outer list.</summary>
    public List<DeferrableContentBridgeIntegrationContentItem> OriginalChildren { get; } = [];

    /// <summary>Gets the outer list.</summary>
    public List<DeferrableContentBridgeIntegrationContentItem> Children
    {
        get
        {
            ChildrenGetterCalls++;
            return OriginalChildren;
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>A writable list whose first child opens the implicit Items sequence.</summary>
public sealed class DeferrableContentBridgeIntegrationOpenItemsParent
{
    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationOpenItemsParent"/> class.</summary>
    public DeferrableContentBridgeIntegrationOpenItemsParent() => Constructions++;

    /// <summary>Gets or sets the number of parent constructions.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets the number of list getter calls.</summary>
    public static int GetterCalls { get; set; }

    /// <summary>Gets or sets the number of list setter calls.</summary>
    public static int SetterCalls { get; set; }

    /// <summary>Gets or sets the SDK-compiled writable collection property.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2305",
        Justification = "The SDK fixture needs a writable collection property to test its direct-assignment guard.")]
    public List<object> Children
    {
        get
        {
            GetterCalls++;
            return field;
        }

        set
        {
            SetterCalls++;
            field = value;
        }
    } = [];
}

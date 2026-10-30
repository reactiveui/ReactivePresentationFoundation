// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>A list that is assignable to the tested property as well as its item type.</summary>
/// <remarks>Deriving from List&lt;object&gt; is essential for this CLR assignability control.</remarks>
public sealed class DeferrableContentBridgeIntegrationOpenItemsBucket : List<object>
{
    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationOpenItemsBucket"/> class.</summary>
    public DeferrableContentBridgeIntegrationOpenItemsBucket() => Constructions++;

    /// <summary>Gets or sets the number of bucket constructions.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets the label declared in the SDK fixture.</summary>
    public string? Label { get; set; }
}

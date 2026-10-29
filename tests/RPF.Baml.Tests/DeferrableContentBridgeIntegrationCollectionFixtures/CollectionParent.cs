// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>Exposes a constructor-owned generic list to compiled collection replay.</summary>
public sealed class CollectionParent
{
    /// <summary>Initializes a new instance of the <see cref="CollectionParent"/> class.</summary>
    public CollectionParent() => Constructions++;

    /// <summary>Gets or sets the observed constructor count.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets the observed getter count.</summary>
    public static int GetterCalls { get; set; }

    /// <summary>Gets the list retained independently from its replay property.</summary>
    public List<CollectionNode> OriginalChildren { get; } = new();

    /// <summary>Gets the getter-only collection populated by the SDK fixture.</summary>
    public List<CollectionNode> Children
    {
        get
        {
            GetterCalls++;
            return OriginalChildren;
        }
    }

    /// <summary>Gets or sets the scalar serialized after the collection closes.</summary>
    public string? Label { get; set; }
}

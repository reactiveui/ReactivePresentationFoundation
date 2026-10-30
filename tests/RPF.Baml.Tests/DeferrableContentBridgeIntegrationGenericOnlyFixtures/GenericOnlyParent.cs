// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>Exposes a generic-only list through the SDK-compiled interface property.</summary>
public sealed class GenericOnlyParent
{
    /// <summary>The current collection returned by the compiled property.</summary>
    private IList<GenericOnlyNode> _children;

    /// <summary>Initializes a new instance of the <see cref="GenericOnlyParent"/> class.</summary>
    public GenericOnlyParent()
    {
        Constructions++;
        OriginalChildren = new();
        _children = OriginalChildren;
    }

    /// <summary>Gets or sets the number of parent constructions.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets the number of collection getter calls.</summary>
    public static int GetterCalls { get; set; }

    /// <summary>Gets or sets the number of collection setter calls.</summary>
    public static int SetterCalls { get; set; }

    /// <summary>Gets the collection retained from construction.</summary>
    public GenericOnlyList OriginalChildren { get; }

    /// <summary>Gets or sets the collection described by the SDK fixture.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2305",
        Justification = "The SDK fixture requires a writable collection property to verify retrieval without replacement.")]
    public IList<GenericOnlyNode> Children
    {
        get
        {
            GetterCalls++;
            return _children;
        }

        set
        {
            SetterCalls++;
            _children = value;
        }
    }

    /// <summary>Gets or sets the scalar resource marker.</summary>
    public string? Label { get; set; }
}

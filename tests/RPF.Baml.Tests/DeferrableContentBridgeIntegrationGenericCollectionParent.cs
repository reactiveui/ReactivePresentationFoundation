// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>Declares the tested property as exactly ICollection of node.</summary>
public sealed class DeferrableContentBridgeIntegrationGenericCollectionParent
{
    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationGenericCollectionParent"/> class.</summary>
    public DeferrableContentBridgeIntegrationGenericCollectionParent() => Constructions++;

    /// <summary>Gets or sets the parent construction count.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets the collection getter count.</summary>
    public static int GetterCalls { get; set; }

    /// <summary>Gets or sets the collection setter count.</summary>
    public static int SetterCalls { get; set; }

    /// <summary>Gets or sets whether the collection getter returns null.</summary>
    public static bool ReturnNull { get; set; }

    /// <summary>Gets or sets whether the collection getter throws.</summary>
    public static bool ThrowGetter { get; set; }

    /// <summary>Gets or sets whether the getter returns the failing collection.</summary>
    public static bool UseFailingCollection { get; set; }

    /// <summary>Gets the failing collection retained by this resource.</summary>
    public DeferrableContentBridgeIntegrationGenericCollectionFailure FailingChildren { get; } = new();

    /// <summary>Gets the last collection returned by the getter.</summary>
    public ICollection<GenericOnlyNode>? LastReturned { get; private set; }

    /// <summary>Gets the collection created for this resource.</summary>
    public GenericOnlyList OriginalChildren { get; } = new();

    /// <summary>Gets or sets the collection declared by the SDK fixture.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2305",
        Justification = "The SDK compiler requires this ICollection<T> fixture property to be writable.")]
    public ICollection<GenericOnlyNode> Children
    {
        get
        {
            GetterCalls++;
            LastReturned = GetChildren(field);
            return LastReturned!;
        }

        set
        {
            SetterCalls++;
            field = value;
        }
    } = null!;

    /// <summary>Selects the collection returned by the fixture getter.</summary>
    /// <param name="assigned">The collection supplied to the setter, when present.</param>
    /// <returns>The selected collection, or null for the null-getter case.</returns>
    private ICollection<GenericOnlyNode>? GetChildren(ICollection<GenericOnlyNode>? assigned)
    {
        if (ThrowGetter)
        {
            throw new InvalidOperationException("generic collection getter failure");
        }

        if (ReturnNull)
        {
            return null;
        }

        return UseFailingCollection ? FailingChildren : assigned ?? OriginalChildren;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>Hides the serialized base property with an unrelated same-name CLR member.</summary>
public sealed class HiddenParent : HiddenHolder
{
    /// <summary>The number of preinitialized base child levels.</summary>
    private const int ChildLevels = 2;

    /// <summary>Initializes a new instance of the <see cref="HiddenParent"/> class.</summary>
    public HiddenParent()
        : this(ChildLevels)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="HiddenParent"/> class.</summary>
    /// <param name="depth">The remaining child depth.</param>
    internal HiddenParent(int depth)
        : base(depth)
    {
        Constructions++;
        OriginalHiddenChild = depth > 0 ? new(0) : null;
    }

    /// <summary>Gets or sets the parent and child construction count.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets the hidden getter count.</summary>
    public static int HiddenGets { get; set; }

    /// <summary>Gets or sets the hidden setter count.</summary>
    public static int HiddenSets { get; set; }

    /// <summary>Gets the independently retained hidden child.</summary>
    public HiddenParent? OriginalHiddenChild { get; }

    /// <summary>Gets or sets the hidden member that serialized base ownership must bypass.</summary>
    public new HiddenParent? Child
    {
        get
        {
            HiddenGets++;
            return field ?? OriginalHiddenChild;
        }

        set
        {
            HiddenSets++;
            field = value;
        }
    }

    /// <summary>Gets or sets the scalar declared by the serialized derived type.</summary>
    public string? Label { get; set; }
}

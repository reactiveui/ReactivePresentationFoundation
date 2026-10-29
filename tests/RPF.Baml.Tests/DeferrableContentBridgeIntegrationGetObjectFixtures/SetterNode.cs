// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>Provides constructor-created child chains for mixed legacy fallback regression tests.</summary>
public sealed class SetterNode
{
    /// <summary>The number of preinitialized child levels.</summary>
    private const int ChildLevels = 2;

    /// <summary>Initializes a new instance of the <see cref="SetterNode"/> class.</summary>
    public SetterNode()
        : this(ChildLevels)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SetterNode"/> class.</summary>
    /// <param name="remaining">The remaining child levels.</param>
    private SetterNode(int remaining)
    {
        Constructions++;
        OriginalChild = remaining > 0 ? new(remaining - 1) : null;
    }

    /// <summary>Gets or sets the number of child and parent constructions.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets the observed setter calls.</summary>
    public static int SetterCalls { get; set; }

    /// <summary>Gets the independently retained constructor-created child.</summary>
    public SetterNode? OriginalChild { get; }

    /// <summary>Gets or sets the writable retrieved child.</summary>
    public SetterNode? Child
    {
        get => field ?? OriginalChild;
        set
        {
            SetterCalls++;
            field = value;
        }
    }

    /// <summary>Gets or sets the compiled scalar value.</summary>
    public string? Label { get; set; }
}

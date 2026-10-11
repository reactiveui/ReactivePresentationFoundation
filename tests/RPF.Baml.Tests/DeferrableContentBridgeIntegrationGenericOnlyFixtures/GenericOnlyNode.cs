// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>Records deferred construction of a generic-only list item.</summary>
public sealed class GenericOnlyNode
{
    /// <summary>Initializes a new instance of the <see cref="GenericOnlyNode"/> class.</summary>
    public GenericOnlyNode() => Constructions++;

    /// <summary>Gets or sets the number of item constructions.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets the compiled item marker.</summary>
    public string? Label { get; set; }
}

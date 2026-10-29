// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>Counts child creation to detect accidental StartObject substitution.</summary>
public sealed class GetterNode
{
    /// <summary>Initializes a new instance of the <see cref="GetterNode"/> class.</summary>
    public GetterNode() => Constructions++;

    /// <summary>Gets or sets the construction count.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets the compiled scalar property.</summary>
    public string? Label { get; set; }
}

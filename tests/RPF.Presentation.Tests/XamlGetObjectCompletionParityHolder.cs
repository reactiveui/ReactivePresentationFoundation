// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Supplies ordinary and collection members for retrieved-object completion.</summary>
public sealed class XamlGetObjectCompletionParityHolder
{
    /// <summary>Gets or sets the retrievable ordinary member.</summary>
    public XamlGetObjectCompletionParityLeaf Value
    {
        get;
        set
        {
            field = value;
            ValueAssignments++;
        }
    } = new();

    /// <summary>Gets the number of ordinary assignments performed by the writer.</summary>
    public int ValueAssignments { get; private set; }

    /// <summary>Gets or sets the namespace observed after completing the retrieved member.</summary>
    public string? Scope { get; set; }

    /// <summary>Gets a base-declared collection with a different runtime Add method.</summary>
    public XamlGetObjectCompletionParityCollection DeclaredItems { get; } = new XamlGetObjectCompletionParityDerivedCollection();

    /// <summary>Gets the base-declared ambient object.</summary>
    public XamlGetObjectCompletionParityAmbientBase Ambient { get; } = new XamlGetObjectCompletionParityAmbientDerived();

    /// <summary>Gets the collection used to verify multiple item values.</summary>
    public Collection<XamlGetObjectCompletionParityLeaf> Items { get; } = [];
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlTreeNode.cs.
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>The node of a definition attribute such as x:Uid.</summary>
internal sealed class BamlDefAttributeNode : BamlTreeNode
{
    /// <summary>Initializes a new instance of the <see cref="BamlDefAttributeNode"/> class.</summary>
    /// <param name="name">The name of the attribute.</param>
    /// <param name="value">The value of the attribute.</param>
    /// <param name="record">The record that holds the attribute, or null for an attribute that is created.</param>
    internal BamlDefAttributeNode(string name, string value, BamlRecord record = null)
        : base(BamlNodeType.DefAttribute)
    {
        Name = name;
        Value = value;
        Record = record;
    }

    /// <summary>Gets the name of the attribute.</summary>
    internal string Name { get; }

    /// <summary>Gets the value of the attribute.</summary>
    internal string Value { get; }

    /// <summary>Gets the record that holds the attribute.</summary>
    internal BamlRecord Record { get; }

    /// <inheritdoc/>
    internal override BamlTreeNode Copy() => new BamlDefAttributeNode(Name, Value, Record);

    /// <inheritdoc/>
    internal override void Serialize(BamlTreeWriter writer) => writer.WriteDefAttribute(Record, Name, Value);
}

#nullable restore annotations

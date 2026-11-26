// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlTreeNode.cs.
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>The node of the end of an element.</summary>
internal sealed class BamlEndElementNode : BamlTreeNode
{
    /// <summary>Initializes a new instance of the <see cref="BamlEndElementNode"/> class.</summary>
    /// <param name="record">The end record, or null to write an ElementEnd record.</param>
    internal BamlEndElementNode(BamlRecord record = null)
        : base(BamlNodeType.EndElement) => Record = record;

    /// <summary>Gets the end record.</summary>
    internal BamlRecord Record { get; }

    /// <inheritdoc/>
    internal override BamlTreeNode Copy() => new BamlEndElementNode(Record);

    /// <inheritdoc/>
    internal override void Serialize(BamlTreeWriter writer) => writer.WriteEndElement(Record);
}

#nullable restore annotations

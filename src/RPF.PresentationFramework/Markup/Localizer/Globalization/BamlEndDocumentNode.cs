// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlTreeNode.cs.
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>The node of the end of the document.</summary>
internal sealed class BamlEndDocumentNode : BamlTreeNode
{
    /// <summary>Initializes a new instance of the <see cref="BamlEndDocumentNode"/> class.</summary>
    /// <param name="record">The DocumentEnd record, or null to write a default one.</param>
    internal BamlEndDocumentNode(BamlRecord record)
        : base(BamlNodeType.EndDocument) => Record = record;

    /// <summary>Gets the DocumentEnd record.</summary>
    internal BamlRecord Record { get; }

    /// <inheritdoc/>
    internal override BamlTreeNode Copy() => new BamlEndDocumentNode(Record);

    /// <inheritdoc/>
    internal override void Serialize(BamlTreeWriter writer) => writer.WriteEndDocument(Record);
}

#nullable restore annotations

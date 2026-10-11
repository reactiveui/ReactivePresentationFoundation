// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlTreeNode.cs.
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>The node of the end of a complex property.</summary>
internal sealed class BamlEndComplexPropertyNode : BamlTreeNode
{
    /// <summary>Initializes a new instance of the <see cref="BamlEndComplexPropertyNode"/> class.</summary>
    /// <param name="record">The end record.</param>
    internal BamlEndComplexPropertyNode(BamlRecord record)
        : base(BamlNodeType.EndComplexProperty) => Record = record;

    /// <summary>Gets the end record.</summary>
    internal BamlRecord Record { get; }

    /// <inheritdoc/>
    internal override BamlTreeNode Copy() => new BamlEndComplexPropertyNode(Record);

    /// <inheritdoc/>
    internal override void Serialize(BamlTreeWriter writer) => writer.Emit(Record);
}

#nullable restore annotations

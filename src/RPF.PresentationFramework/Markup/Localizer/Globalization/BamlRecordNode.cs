// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>A node for a record that the localization does not interpret, which is written back unchanged.</summary>
internal sealed class BamlRecordNode : BamlTreeNode
{
    /// <summary>Initializes a new instance of the <see cref="BamlRecordNode"/> class.</summary>
    /// <param name="record">The record.</param>
    internal BamlRecordNode(BamlRecord record)
        : base(BamlNodeType.Record) => Record = record;

    /// <summary>Gets the record.</summary>
    internal BamlRecord Record { get; }

    /// <inheritdoc/>
    internal override BamlTreeNode Copy() => new BamlRecordNode(Record);

    /// <inheritdoc/>
    internal override void Serialize(BamlTreeWriter writer) => writer.Emit(Record);
}

#nullable restore annotations

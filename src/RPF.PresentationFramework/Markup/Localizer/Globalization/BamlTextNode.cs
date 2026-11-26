// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlTreeNode.cs.
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>The node of a text.</summary>
internal sealed class BamlTextNode : BamlTreeNode
{
    /// <summary>The full name of the assembly of the type converter, or null.</summary>
    private readonly string _typeConverterAssemblyName;

    /// <summary>The full name of the type converter, or null.</summary>
    private readonly string _typeConverterName;

    /// <summary>Initializes a new instance of the <see cref="BamlTextNode"/> class.</summary>
    /// <param name="text">The text.</param>
    /// <param name="typeConverterAssemblyName">The full name of the assembly of the type converter, or null.</param>
    /// <param name="typeConverterName">The full name of the type converter, or null.</param>
    /// <param name="record">The record that holds the text, or null for a text that is created.</param>
    internal BamlTextNode(string text, string typeConverterAssemblyName = null, string typeConverterName = null, BamlRecord record = null)
        : base(BamlNodeType.Text)
    {
        Content = text;
        _typeConverterAssemblyName = typeConverterAssemblyName;
        _typeConverterName = typeConverterName;
        Record = record;
    }

    /// <summary>Gets the text.</summary>
    internal string Content { get; }

    /// <summary>Gets the record that holds the text.</summary>
    internal BamlRecord Record { get; }

    /// <inheritdoc/>
    internal override BamlTreeNode Copy() => new BamlTextNode(Content, _typeConverterAssemblyName, _typeConverterName, Record);

    /// <inheritdoc/>
    internal override void Serialize(BamlTreeWriter writer) =>
        writer.WriteText(Record, Content, _typeConverterAssemblyName, _typeConverterName);
}

#nullable restore annotations

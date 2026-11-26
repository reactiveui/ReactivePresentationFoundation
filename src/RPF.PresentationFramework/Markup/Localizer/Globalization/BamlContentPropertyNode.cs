// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlTreeNode.cs.
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>The node that names the content property of an element.</summary>
internal sealed class BamlContentPropertyNode : BamlTreeNode
{
    /// <summary>The full name of the assembly that defines the owner type.</summary>
    private readonly string _assemblyName;

    /// <summary>The full name of the type that owns the property.</summary>
    private readonly string _typeFullName;

    /// <summary>The name of the property.</summary>
    private readonly string _propertyName;

    /// <summary>The record that holds the property, or null for a node that is created.</summary>
    private readonly BamlRecord _record;

    /// <summary>Initializes a new instance of the <see cref="BamlContentPropertyNode"/> class.</summary>
    /// <param name="assemblyName">The full name of the assembly that defines the owner type.</param>
    /// <param name="typeFullName">The full name of the type that owns the property.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="record">The record that holds the property, or null for a node that is created.</param>
    internal BamlContentPropertyNode(string assemblyName, string typeFullName, string propertyName, BamlRecord record = null)
        : base(BamlNodeType.ContentProperty)
    {
        _assemblyName = assemblyName;
        _typeFullName = typeFullName;
        _propertyName = propertyName;
        _record = record;
    }

    /// <inheritdoc/>
    internal override BamlTreeNode Copy() => new BamlContentPropertyNode(_assemblyName, _typeFullName, _propertyName, _record);

    /// <inheritdoc/>
    internal override void Serialize(BamlTreeWriter writer) =>
        writer.WriteContentProperty(_record, _assemblyName, _typeFullName, _propertyName);
}

#nullable restore annotations

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlTreeNode.cs.
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>The node of a property with a string value, which can inherit localizability from the same property of its ancestors.</summary>
internal sealed class BamlPropertyNode : BamlStartComplexPropertyNode
{
    /// <summary>The usage of the property.</summary>
    private readonly BamlAttributeUsage _attributeUsage;

    /// <summary>The value that the record holds, which tells whether the value was changed.</summary>
    private string _originalValue;

    /// <summary>Initializes a new instance of the <see cref="BamlPropertyNode"/> class.</summary>
    /// <param name="assemblyName">The full name of the assembly that defines the owner type.</param>
    /// <param name="ownerTypeFullName">The full name of the type that owns the property.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="value">The value.</param>
    /// <param name="usage">The usage of the property.</param>
    /// <param name="record">The record that holds the value, or null for a property that is created.</param>
    internal BamlPropertyNode(
        string assemblyName,
        string ownerTypeFullName,
        string propertyName,
        string value,
        BamlAttributeUsage usage,
        BamlRecord record = null)
        : base(assemblyName, ownerTypeFullName, propertyName, record)
    {
        Value = value;
        _attributeUsage = usage;
        _originalValue = record is null ? null : value;
        NodeType = BamlNodeType.Property;
    }

    /// <summary>Gets or sets the value.</summary>
    internal string Value { get; set; }

    /// <summary>Gets or sets the number of the property among the properties of the same name of its element, or zero when it is the only one.</summary>
    internal int Index { get; set; }

    /// <inheritdoc/>
    internal override BamlTreeNode Copy() =>
        new BamlPropertyNode(AssemblyName, OwnerTypeFullName, PropertyName, Value, _attributeUsage, Record) { _originalValue = _originalValue };

    /// <summary>Writes the property, except for the localization comments and attributes, which the localization consumes.</summary>
    /// <param name="writer">The writer.</param>
    internal override void Serialize(BamlTreeWriter writer)
    {
        if (LocComments.IsLocCommentsProperty(OwnerTypeFullName, PropertyName) || LocComments.IsLocLocalizabilityProperty(OwnerTypeFullName, PropertyName))
        {
            return;
        }

        writer.WriteProperty(Record, AssemblyName, OwnerTypeFullName, PropertyName, Value, Value != _originalValue);
    }
}

#nullable restore annotations

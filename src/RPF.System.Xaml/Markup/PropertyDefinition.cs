// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Xaml;
using System.Xaml.Schema;

namespace System.Windows.Markup;

/// <summary>Describes a property declared by XAML markup.</summary>
#nullable disable annotations
public class PropertyDefinition : MemberDefinition
{
    /// <summary>Stores the lazily created mutable attribute collection.</summary>
    private IList<Attribute> _attributes;

    /// <summary>Stores the declared property name.</summary>
    private string _name;

    /// <summary>Stores the declared property type.</summary>
    private XamlType _type;

    /// <summary>Stores the declared access modifier.</summary>
    private string _modifier;

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without compiler-generated accessor attributes.")]
    public override string Name
    {
        get => _name;
        set => _name = value;
    }

    /// <summary>Gets or sets the property type.</summary>
    [TypeConverter(typeof(XamlTypeTypeConverter))]
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without compiler-generated accessor attributes.")]
    public XamlType Type
    {
        get => _type;
        set => _type = value;
    }

    /// <summary>Gets or sets the property access modifier.</summary>
    [DefaultValue(null)]
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without compiler-generated accessor attributes.")]
    public string Modifier
    {
        get => _modifier;
        set => _modifier = value;
    }

    /// <summary>Gets the mutable collection of attributes declared on the property.</summary>
    public IList<Attribute> Attributes => _attributes ??= [];
}
#nullable restore annotations

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable disable

namespace System.ComponentModel;

/// <summary>Describes a property available on an item in a collection.</summary>
public class ItemPropertyInfo
{
    /// <summary>The supplied property name.</summary>
    private readonly string _name;

    /// <summary>The supplied property type.</summary>
    private readonly Type _propertyType;

    /// <summary>The supplied property descriptor.</summary>
    private readonly object _descriptor;

    /// <summary>Initializes a new instance of the <see cref="ItemPropertyInfo"/> class.</summary>
    /// <param name="name">The name of the property.</param>
    /// <param name="type">The type of the property.</param>
    /// <param name="descriptor">The descriptor associated with the property.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Explicit constructor preserves canonical public metadata without synthesized member attributes.")]
    public ItemPropertyInfo(string name, Type type, object descriptor)
    {
        _name = name;
        _propertyType = type;
        _descriptor = descriptor;
    }

    /// <summary>Gets the name of the property.</summary>
    public string Name => _name;

    /// <summary>Gets the type of the property.</summary>
    public Type PropertyType => _propertyType;

    /// <summary>Gets the descriptor associated with the property.</summary>
    public object Descriptor => _descriptor;
}

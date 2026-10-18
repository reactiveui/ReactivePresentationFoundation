// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.ComponentModel;

namespace System.Windows.Markup.Primitives;

#nullable disable annotations

/// <summary>Describes a serializable property and its value.</summary>
public abstract class MarkupProperty
{
    /// <summary>Initializes a new instance of the <see cref="MarkupProperty"/> class.</summary>
    internal MarkupProperty()
    {
    }

    /// <summary>Gets the name used for diagnostics.</summary>
    public abstract string Name { get; }

    /// <summary>Gets the property type.</summary>
    public abstract Type PropertyType { get; }

    /// <summary>Gets the current property value.</summary>
    public abstract object Value { get; }

    /// <summary>Gets the serialized string value.</summary>
    public abstract string StringValue { get; }

    /// <summary>Gets the types referenced by the string value.</summary>
    public abstract IEnumerable<Type> TypeReferences { get; }

    /// <summary>Gets the objects making up the property value.</summary>
    public abstract IEnumerable<MarkupObject> Items { get; }

    /// <summary>Gets the attributes associated with the property.</summary>
    public abstract AttributeCollection Attributes { get; }

    /// <summary>Gets the associated CLR property descriptor.</summary>
    public virtual PropertyDescriptor PropertyDescriptor => null;

    /// <summary>Gets the associated dependency property.</summary>
    public virtual DependencyProperty DependencyProperty => null;

    /// <summary>Gets whether this is an attached property.</summary>
    public virtual bool IsAttached => false;

    /// <summary>Gets whether this represents a constructor argument.</summary>
    public virtual bool IsConstructorArgument => false;

    /// <summary>Gets whether this represents a value as text.</summary>
    public virtual bool IsValueAsString => false;

    /// <summary>Gets whether this represents collection content.</summary>
    public virtual bool IsContent => false;

    /// <summary>Gets whether this represents a dictionary key.</summary>
    public virtual bool IsKey => false;

    /// <summary>Gets whether this represents a composite value.</summary>
    public virtual bool IsComposite => false;

    /// <summary>Gets whether the property type is a list, dictionary, or array.</summary>
    internal bool IsCollectionProperty
    {
        get
        {
            var propertyType = PropertyType;
            return typeof(IList).IsAssignableFrom(propertyType) ||
                typeof(IDictionary).IsAssignableFrom(propertyType) ||
                propertyType.IsArray;
        }
    }

    /// <summary>Verifies that the contained objects have serializable public types.</summary>
    internal virtual void VerifyOnlySerializableTypes()
    {
    }
}

#nullable restore annotations

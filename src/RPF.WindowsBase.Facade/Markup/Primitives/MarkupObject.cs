// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;

namespace System.Windows.Markup.Primitives;

#nullable disable annotations

/// <summary>Describes an object and its serializable properties.</summary>
public abstract class MarkupObject
{
    /// <summary>Initializes a new instance of the <see cref="MarkupObject"/> class.</summary>
    internal MarkupObject()
    {
    }

    /// <summary>Gets the type represented by this markup object.</summary>
    public abstract Type ObjectType { get; }

    /// <summary>Gets the represented object instance.</summary>
    public abstract object Instance { get; }

    /// <summary>Gets the serializable properties, mapped to constructor arguments.</summary>
    public virtual IEnumerable<MarkupProperty> Properties => GetProperties(mapToConstructorArgs: true);

    /// <summary>Gets the attributes associated with the object.</summary>
    public abstract AttributeCollection Attributes { get; }

    /// <summary>Assigns the root context used by value serializers.</summary>
    /// <param name="context">The context used for serialization.</param>
    public abstract void AssignRootContext(IValueSerializerContext context);

    /// <summary>Gets properties with optional mapping to constructor arguments.</summary>
    /// <param name="mapToConstructorArgs">Whether to map constructor arguments.</param>
    /// <returns>The serializable properties.</returns>
    internal abstract IEnumerable<MarkupProperty> GetProperties(bool mapToConstructorArgs);
}

#nullable restore annotations

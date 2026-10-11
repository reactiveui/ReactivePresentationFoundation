// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Markup;

/// <summary>Supplies application services and serializer overrides for value conversion.</summary>
public interface IValueSerializerContext : ITypeDescriptorContext
{
    /// <summary>Gets the serializer selected by this context for a property.</summary>
    /// <param name="descriptor">The property being converted.</param>
    /// <returns>The selected serializer, or null to use ordinary discovery.</returns>
#nullable disable annotations
    ValueSerializer GetValueSerializerFor(PropertyDescriptor descriptor);

    /// <summary>Gets the serializer selected by this context for a type.</summary>
    /// <param name="type">The value type being converted.</param>
    /// <returns>The selected serializer, or null to use ordinary discovery.</returns>
    ValueSerializer GetValueSerializerFor(Type type);
#nullable restore annotations
}

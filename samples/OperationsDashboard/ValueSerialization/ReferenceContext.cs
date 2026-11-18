// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;

namespace SerializerContext;

/// <summary>Supplies a serializer for the actual reference type or property.</summary>
/// <param name="instance">The CLR object being serialized.</param>
/// <param name="prefix">The application-specific text prefix.</param>
public sealed class ReferenceContext(Envelope instance, string prefix) : IValueSerializerContext
{
    /// <summary>The serializer selected by this context.</summary>
    private readonly ReferenceSerializer _serializer = new(prefix);

    /// <inheritdoc/>
    public IContainer? Container => null;

    /// <inheritdoc/>
    public object Instance => instance;

    /// <inheritdoc/>
    public PropertyDescriptor? PropertyDescriptor => TypeDescriptor.GetProperties(typeof(Envelope))[nameof(Envelope.Value)];

    /// <inheritdoc/>
    public object? GetService(Type serviceType) => serviceType == typeof(IValueSerializerContext) ? this : null;

    /// <inheritdoc/>
    public bool OnComponentChanging() => true;

    /// <inheritdoc/>
    public void OnComponentChanged()
    {
    }

    /// <inheritdoc/>
    public ValueSerializer? GetValueSerializerFor(Type? type) => type == typeof(ReferenceValue) ? _serializer : null;

    /// <inheritdoc/>
    public ValueSerializer? GetValueSerializerFor(PropertyDescriptor? descriptor) => descriptor?.PropertyType == typeof(ReferenceValue) ? _serializer : null;
}

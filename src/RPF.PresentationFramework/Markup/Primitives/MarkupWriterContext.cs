// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/MarkupWriter.cs.
using System.ComponentModel;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Supplies the value serializers that write type names with the prefixes of one scope.</summary>
internal sealed class MarkupWriterContext : IValueSerializerContext
{
    /// <summary>The scope whose prefixes are used.</summary>
    private readonly MarkupScope _scope;

    /// <summary>Initializes a new instance of the <see cref="MarkupWriterContext"/> class.</summary>
    /// <param name="scope">The scope whose prefixes are used.</param>
    internal MarkupWriterContext(MarkupScope scope) => _scope = scope;

    /// <inheritdoc/>
    public IContainer Container => null;

    /// <inheritdoc/>
    public object Instance => null;

    /// <inheritdoc/>
    public PropertyDescriptor PropertyDescriptor => null;

    /// <inheritdoc/>
    public ValueSerializer GetValueSerializerFor(PropertyDescriptor descriptor) =>
        descriptor.PropertyType == typeof(Type) ? new TypeValueSerializer(_scope) : MarkupSerializers.GetSerializerFor(descriptor, null);

    /// <inheritdoc/>
    public ValueSerializer GetValueSerializerFor(Type type) =>
        type == typeof(Type) ? new TypeValueSerializer(_scope) : MarkupSerializers.GetSerializerFor(type, null);

    /// <inheritdoc/>
    public void OnComponentChanged()
    {
        // The writer never changes the objects it describes.
    }

    /// <inheritdoc/>
    public bool OnComponentChanging() => true;

    /// <inheritdoc/>
    public object GetService(Type serviceType) => null;
}

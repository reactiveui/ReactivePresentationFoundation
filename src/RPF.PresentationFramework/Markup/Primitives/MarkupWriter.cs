// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations
namespace System.Windows.Markup.Primitives;

/// <summary>Provides the markup object model that the XAML writer serializes.</summary>
public sealed class MarkupWriter : IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="MarkupWriter"/> class.</summary>
    internal MarkupWriter()
    {
    }

    /// <summary>Gets the markup object that describes an instance.</summary>
    /// <param name="instance">The object to describe.</param>
    /// <returns>The markup object.</returns>
    public static MarkupObject GetMarkupObjectFor(object instance) => GetMarkupObjectFor(instance, null);

    /// <summary>Gets the markup object that describes an instance.</summary>
    /// <param name="instance">The object to describe.</param>
    /// <param name="manager">The serialization manager, or null.</param>
    /// <returns>The markup object.</returns>
    public static MarkupObject GetMarkupObjectFor(object instance, XamlDesignerSerializationManager manager)
    {
        ArgumentNullException.ThrowIfNull(instance);
        return new ElementMarkupObject(instance);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        // The writer holds no resources.
    }
}

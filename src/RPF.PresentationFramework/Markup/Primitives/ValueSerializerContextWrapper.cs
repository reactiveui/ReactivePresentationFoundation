// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/ElementMarkupObject.cs.
using System.ComponentModel;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Forwards every query of a serializer context to a base context, which may be null.</summary>
internal class ValueSerializerContextWrapper : IValueSerializerContext
{
    /// <summary>The context to forward to.</summary>
    private readonly IValueSerializerContext _baseContext;

    /// <summary>Initializes a new instance of the <see cref="ValueSerializerContextWrapper"/> class.</summary>
    /// <param name="baseContext">The context to forward to, or null.</param>
    internal ValueSerializerContextWrapper(IValueSerializerContext baseContext) => _baseContext = baseContext;

    /// <inheritdoc/>
    public virtual IContainer Container => _baseContext?.Container;

    /// <inheritdoc/>
    public virtual object Instance => _baseContext?.Instance;

    /// <inheritdoc/>
    public virtual PropertyDescriptor PropertyDescriptor => _baseContext?.PropertyDescriptor;

    /// <inheritdoc/>
    public ValueSerializer GetValueSerializerFor(PropertyDescriptor descriptor) => _baseContext?.GetValueSerializerFor(descriptor);

    /// <inheritdoc/>
    public ValueSerializer GetValueSerializerFor(Type type) => _baseContext?.GetValueSerializerFor(type);

    /// <inheritdoc/>
    public void OnComponentChanged() => _baseContext?.OnComponentChanged();

    /// <inheritdoc/>
    public bool OnComponentChanging() => _baseContext?.OnComponentChanging() ?? true;

    /// <inheritdoc/>
    public object GetService(Type serviceType) => _baseContext?.GetService(serviceType);
}

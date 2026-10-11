// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;

namespace RPF.CommandConversion.Benchmarks;

/// <summary>Resolves every type name to one owner, the way the XAML type resolver does.</summary>
/// <param name="owner">The owner type.</param>
internal sealed class OwnerContext(Type owner) : ITypeDescriptorContext, IXamlTypeResolver
{
    /// <inheritdoc/>
    public IContainer? Container => null;

    /// <inheritdoc/>
    public object? Instance => null;

    /// <inheritdoc/>
    public PropertyDescriptor? PropertyDescriptor => null;

    /// <inheritdoc/>
    public object? GetService(Type serviceType) => serviceType == typeof(IXamlTypeResolver) ? this : null;

    /// <inheritdoc/>
    public Type Resolve(string qualifiedTypeName) => owner;

    /// <inheritdoc/>
    public void OnComponentChanged()
    {
        // The context publishes no changes.
    }

    /// <inheritdoc/>
    public bool OnComponentChanging() => false;
}

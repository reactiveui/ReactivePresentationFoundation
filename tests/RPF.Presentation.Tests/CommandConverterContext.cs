// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Supplies command conversion instance and XAML resolution services.</summary>
/// <param name="instance">The context instance.</param>
/// <param name="owner">The type returned by XAML resolution.</param>
internal sealed class CommandConverterContext(object? instance, Type? owner = null) : ITypeDescriptorContext, IXamlTypeResolver
{
    /// <inheritdoc/>
    public IContainer? Container => null;

    /// <inheritdoc/>
    public object? Instance => instance;

    /// <inheritdoc/>
    public PropertyDescriptor? PropertyDescriptor => null;

    /// <summary>Gets or sets the latest name passed to resolution.</summary>
    public string? ResolvedName { get; set; }

    /// <inheritdoc/>
    public object? GetService(Type serviceType) => serviceType == typeof(IXamlTypeResolver) ? this : null;

    /// <inheritdoc/>
    public Type Resolve(string qualifiedTypeName)
    {
        ResolvedName = qualifiedTypeName;
        return owner!;
    }

    /// <inheritdoc/>
    public void OnComponentChanged()
    {
        // This test context does not publish changes.
    }

    /// <inheritdoc/>
    public bool OnComponentChanging() => false;
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Xps.Serialization;

namespace RPF.Printing.Tests;

/// <summary>A type converter context that provides a serialization manager, as the serializer does for the XPS type converters.</summary>
/// <param name="manager">The manager to provide, or null to provide none.</param>
internal sealed class XpsConverterContext(XpsSerializationManager? manager) : ITypeDescriptorContext
{
    /// <inheritdoc/>
    public IContainer? Container => null;

    /// <inheritdoc/>
    public object? Instance => null;

    /// <inheritdoc/>
    public PropertyDescriptor? PropertyDescriptor => null;

    /// <inheritdoc/>
    public object? GetService(Type serviceType) => serviceType == typeof(XpsSerializationManager) ? manager : null;

    /// <inheritdoc/>
    public void OnComponentChanged()
    {
    }

    /// <inheritdoc/>
    public bool OnComponentChanging() => true;
}

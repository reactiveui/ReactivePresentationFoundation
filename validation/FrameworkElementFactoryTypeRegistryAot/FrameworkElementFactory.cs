// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides a minimal factory contract for source-linked generator verification.</summary>
/// <param name="type">The exact element type.</param>
public sealed class FrameworkElementFactory(Type type)
{
    /// <summary>Creates an instance using the production registration path.</summary>
    /// <returns>The new instance.</returns>
    public object? Create() => RPF.FrameworkElementFactoryTypeRegistry.Create(type);
}

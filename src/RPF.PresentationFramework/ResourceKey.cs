// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

#nullable disable annotations

/// <summary>Provides a base class for keys that identify resources.</summary>
[Markup.MarkupExtensionReturnType(typeof(ResourceKey))]
public abstract class ResourceKey : Markup.MarkupExtension
{
    /// <summary>Initializes a new instance of the <see cref="ResourceKey"/> class.</summary>
    protected ResourceKey() { }

    /// <summary>Gets the assembly that contains the resource.</summary>
    public abstract System.Reflection.Assembly Assembly { get; }

    /// <inheritdoc/>
    public override object ProvideValue(IServiceProvider serviceProvider) => this;
}

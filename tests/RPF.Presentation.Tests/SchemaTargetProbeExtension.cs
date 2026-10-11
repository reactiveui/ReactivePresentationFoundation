// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Returns the dependency-property identity supplied through the target-property service.</summary>
public sealed class SchemaTargetProbeExtension : MarkupExtension
{
    /// <summary>Returns the current target property service object.</summary>
    /// <param name="serviceProvider">The services available during markup extension evaluation.</param>
    /// <returns>The exact target property object.</returns>
    public override object? ProvideValue(IServiceProvider serviceProvider) =>
        ((IProvideValueTarget?)serviceProvider.GetService(typeof(IProvideValueTarget)))?.TargetProperty;
}

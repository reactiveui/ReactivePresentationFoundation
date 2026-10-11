// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace System.Windows.Markup;

/// <summary>Provides a null value for a markup extension expression.</summary>
[TypeForwardedFrom("PresentationFramework, Version=3.5.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35")]
[MarkupExtensionReturnType(typeof(object))]
public class NullExtension : MarkupExtension
{
    /// <summary>Returns null without requesting services.</summary>
    /// <param name="serviceProvider">The unused markup service provider.</param>
    /// <returns>A null reference.</returns>
#nullable disable annotations
    public override object ProvideValue(IServiceProvider serviceProvider) => null;
#nullable restore annotations
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace System.Windows.Markup;

/// <summary>Produces a value using services supplied by a markup consumer.</summary>
[TypeForwardedFrom("WindowsBase, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35")]
public abstract class MarkupExtension
{
    /// <summary>Initializes a new instance of the <see cref="MarkupExtension"/> class.</summary>
    protected MarkupExtension()
    {
    }

    /// <summary>Produces the value for the current markup target.</summary>
    /// <param name="serviceProvider">The target services, when available.</param>
    /// <returns>The supplied value or a definition retained for a later target.</returns>
#nullable disable annotations
    public abstract object ProvideValue(IServiceProvider serviceProvider);
#nullable restore annotations
}

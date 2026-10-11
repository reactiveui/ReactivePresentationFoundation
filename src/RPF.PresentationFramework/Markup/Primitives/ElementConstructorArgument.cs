// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/ElementMarkupObject.cs.
#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Describes an argument of the constructor of a markup extension.</summary>
internal sealed class ElementConstructorArgument : ElementPseudoPropertyBase
{
    /// <summary>Initializes a new instance of the <see cref="ElementConstructorArgument"/> class.</summary>
    /// <param name="value">The argument value.</param>
    /// <param name="type">The type of the parameter.</param>
    /// <param name="obj">The markup extension.</param>
    internal ElementConstructorArgument(object value, Type type, ElementMarkupObject obj)
        : base(value, type, obj)
    {
    }

    /// <inheritdoc/>
    public override string Name => "Argument";

    /// <inheritdoc/>
    public override bool IsConstructorArgument => true;
}

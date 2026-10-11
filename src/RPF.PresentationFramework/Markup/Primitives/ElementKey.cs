// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/ElementMarkupObject.cs.
#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Describes the key of an object in a dictionary.</summary>
internal sealed class ElementKey : ElementPseudoPropertyBase
{
    /// <summary>Initializes a new instance of the <see cref="ElementKey"/> class.</summary>
    /// <param name="value">The key.</param>
    /// <param name="type">The type of the keys of the dictionary.</param>
    /// <param name="obj">The object that is stored under the key.</param>
    internal ElementKey(object value, Type type, ElementMarkupObject obj)
        : base(value, type, obj)
    {
    }

    /// <inheritdoc/>
    public override string Name => "Key";

    /// <inheritdoc/>
    public override bool IsKey => true;
}

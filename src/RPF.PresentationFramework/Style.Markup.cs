// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf Style.cs and XamlSerializerUtil.cs at commit
// 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows;

/// <summary>Implements the markup child and namescope contracts for <see cref="Style"/>.</summary>
public partial class Style : Markup.INameScope, Markup.IAddChild
{
    /// <summary>The names registered directly on this style.</summary>
    private readonly NameScope _nameScope = new();

    /// <summary>Registers a name with this style's namescope.</summary>
    /// <param name="name">The XAML name to register.</param>
    /// <param name="scopedElement">The object associated with the name.</param>
    public void RegisterName(string name, object scopedElement)
    {
        VerifyAccess();
        _nameScope.RegisterName(name, scopedElement);
    }

    /// <summary>Removes a name from this style's namescope.</summary>
    /// <param name="name">The registered XAML name.</param>
    public void UnregisterName(string name)
    {
        VerifyAccess();
        _nameScope.UnregisterName(name);
    }

    /// <summary>Finds a name in this style's namescope for markup services.</summary>
    /// <param name="name">The XAML name to find.</param>
    /// <returns>The named object, or null when the name is not registered.</returns>
#nullable disable annotations
    object Markup.INameScope.FindName(string name)
#nullable restore annotations
    {
        VerifyAccess();
        return _nameScope.FindName(name);
    }

    /// <summary>Adds a setter child to this style.</summary>
    /// <param name="value">The setter child.</param>
#nullable disable annotations
    void Markup.IAddChild.AddChild(object value)
#nullable restore annotations
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(value);
        if (value is not SetterBase setter)
        {
            throw new ArgumentException(
                $"Parameter is unexpected type '{value.GetType()}'. Expected type is '{typeof(SetterBase)}'.",
                nameof(value));
        }

        Setters.Add(setter);
    }

    /// <summary>Rejects non-whitespace markup text.</summary>
    /// <param name="text">The text node supplied by the markup reader.</param>
#nullable disable annotations
    void Markup.IAddChild.AddText(string text)
#nullable restore annotations
    {
        VerifyAccess();
        if (text is null)
        {
            return;
        }

        foreach (var character in text)
        {
            if (!char.IsWhiteSpace(character))
            {
                throw new ArgumentException($"'{text}' text cannot be added because text is not valid in this element.");
            }
        }
    }
}

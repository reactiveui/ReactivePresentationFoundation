// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Receives child objects and text nodes while constructing an object from markup.</summary>
public interface IAddChild
{
    /// <summary>Adds a child object according to the receiving object's ownership contract.</summary>
    /// <param name="value">The child object to add.</param>
#nullable disable annotations
    void AddChild(object value);
#nullable restore annotations

    /// <summary>Adds a text node according to the receiving object's content contract.</summary>
    /// <param name="text">The text content to add.</param>
#nullable disable annotations
    void AddText(string text);
#nullable restore annotations
}

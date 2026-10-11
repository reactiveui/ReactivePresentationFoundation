// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

#nullable disable annotations

/// <summary>Provides a base for creating an object from stored XAML parser records.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2323", Justification = "WPF exposes an abstract class with a protected constructor, not an interface.")]
public abstract class XamlInstanceCreator
{
    /// <summary>Creates the object represented by this creator.</summary>
    /// <returns>The created object.</returns>
    public abstract object CreateObject();
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Queries whether a named property supplies ambient values in the current scope.</summary>
#nullable disable annotations
public interface IQueryAmbient
{
    /// <summary>Queries whether the named property supplies ambient values in the current scope.</summary>
    /// <param name="propertyName">The name of the property to query.</param>
    /// <returns>Whether that property is available as an ambient scope.</returns>
    bool IsAmbientPropertyAvailable(string propertyName);
}
#nullable restore annotations

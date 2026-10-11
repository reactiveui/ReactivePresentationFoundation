// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

/// <summary>Provides XAML names associated with objects during a markup operation.</summary>
public interface IXamlNameProvider
{
    /// <summary>Gets the XAML name associated with an object.</summary>
    /// <param name="value">The object whose name is requested.</param>
    /// <returns>The associated XAML name.</returns>
#nullable disable annotations
    string GetName(object value);
#nullable restore annotations
}

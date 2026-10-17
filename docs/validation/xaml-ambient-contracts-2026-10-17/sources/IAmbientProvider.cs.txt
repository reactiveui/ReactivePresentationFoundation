// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;

namespace System.Xaml;

/// <summary>Provides access to ambient values in a XAML object graph.</summary>
#nullable disable annotations
public interface IAmbientProvider
{
    /// <summary>Gets all ambient values that match the specified types and properties within the search scope.</summary>
    /// <param name="ceilingTypes">The types that limit the search through the ambient context.</param>
    /// <param name="searchLiveStackOnly">Whether to search only the active XAML processing stack.</param>
    /// <param name="types">The ambient types whose values are requested.</param>
    /// <param name="properties">The ambient properties whose values are requested.</param>
    /// <returns>The matching ambient properties and values.</returns>
    IEnumerable<AmbientPropertyValue> GetAllAmbientValues(
        IEnumerable<XamlType> ceilingTypes,
        bool searchLiveStackOnly,
        IEnumerable<XamlType> types,
        params XamlMember[] properties);

    /// <summary>Gets all values of the specified ambient properties within the search scope.</summary>
    /// <param name="ceilingTypes">The types that limit the search through the ambient context.</param>
    /// <param name="properties">The ambient properties whose values are requested.</param>
    /// <returns>The matching ambient properties and values.</returns>
    IEnumerable<AmbientPropertyValue> GetAllAmbientValues(IEnumerable<XamlType> ceilingTypes, params XamlMember[] properties);

    /// <summary>Gets all ambient values that match the specified types.</summary>
    /// <param name="types">The ambient types whose values are requested.</param>
    /// <returns>The matching ambient values.</returns>
    IEnumerable<object> GetAllAmbientValues(params XamlType[] types);

    /// <summary>Gets the first value of the specified ambient properties within the search scope.</summary>
    /// <param name="ceilingTypes">The types that limit the search through the ambient context.</param>
    /// <param name="properties">The ambient properties whose values are requested.</param>
    /// <returns>The first matching ambient property and value.</returns>
    AmbientPropertyValue GetFirstAmbientValue(IEnumerable<XamlType> ceilingTypes, params XamlMember[] properties);

    /// <summary>Gets the first ambient value that matches the specified types.</summary>
    /// <param name="types">The ambient types whose values are requested.</param>
    /// <returns>The first matching ambient value.</returns>
    object GetFirstAmbientValue(params XamlType[] types);
}
#nullable restore annotations

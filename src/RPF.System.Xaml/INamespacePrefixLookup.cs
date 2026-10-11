// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

/// <summary>Provides namespace prefixes to a markup service consumer.</summary>
public interface INamespacePrefixLookup
{
    /// <summary>Gets the recommended prefix for a namespace identifier.</summary>
    /// <param name="ns">The namespace identifier.</param>
    /// <returns>The recommended namespace prefix.</returns>
#nullable disable annotations
    string LookupPrefix(string ns);
#nullable restore annotations
}

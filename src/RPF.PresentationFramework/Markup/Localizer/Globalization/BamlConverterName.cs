// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Globalization;

/// <summary>The name of a type converter as the map table of a BAML stream names its type.</summary>
/// <param name="AssemblyName">The full name of the assembly of the converter, which is empty for a converter that the table of known types has.</param>
/// <param name="TypeFullName">The full name of the converter type, or null when there is no converter.</param>
internal readonly record struct BamlConverterName(string AssemblyName, string TypeFullName)
{
    /// <summary>Gets a value indicating whether there is a converter.</summary>
    internal bool IsEmpty => TypeFullName is null;
}

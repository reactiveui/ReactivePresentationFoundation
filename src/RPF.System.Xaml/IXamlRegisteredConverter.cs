// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Xaml;

/// <summary>Obtains a current converter through a schema's registered type contract.</summary>
internal interface IXamlRegisteredConverter
{
    /// <summary>Gets the current converter, including later provider changes.</summary>
    /// <returns>The converter for the schema type.</returns>
    TypeConverter GetRegisteredConverter();
}

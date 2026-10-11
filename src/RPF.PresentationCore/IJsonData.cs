// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Ole;

/// <summary>A value that was stored as JSON, whose type the consumer names when it reads the value.</summary>
internal interface IJsonData
{
    /// <summary>The assembly name that marks a record of the binary format as JSON data, so that apps without the type can still read the JSON.</summary>
    const string CustomAssemblyName = "System.Private.Windows.VirtualJson";

    /// <summary>Gets the JSON text, as UTF-8.</summary>
    byte[] JsonBytes { get; }

    /// <summary>Gets the assembly qualified name of the type that was serialized.</summary>
    string InnerTypeAssemblyQualifiedName { get; }

    /// <summary>Reads the value.</summary>
    /// <returns>The value, or a <see cref="NotSupportedException"/> that describes why it cannot be read.</returns>
    object Deserialize();
}

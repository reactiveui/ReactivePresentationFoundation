// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection.Metadata;

namespace System.Windows;

#nullable disable annotations

/// <summary>Provides data that can be read as a requested type, rather than only as an object.</summary>
public interface ITypedDataObject : IDataObject
{
    /// <summary>Tries to read the data as a type, using the type's full name as its format.</summary>
    /// <typeparam name="T">The type to read the data as.</typeparam>
    /// <param name="data">The data, when it can be read as the type.</param>
    /// <returns>Whether the data was read.</returns>
    bool TryGetData<T>(out T data);

    /// <summary>Tries to read the data in a format as a type.</summary>
    /// <typeparam name="T">The type to read the data as.</typeparam>
    /// <param name="format">The format of the data.</param>
    /// <param name="data">The data, when it can be read as the type.</param>
    /// <returns>Whether the data was read.</returns>
    bool TryGetData<T>(string format, out T data);

    /// <summary>Tries to read the data in a format as a type, optionally converting it to the format.</summary>
    /// <typeparam name="T">The type to read the data as.</typeparam>
    /// <param name="format">The format of the data.</param>
    /// <param name="autoConvert">Whether the data may be converted to the format.</param>
    /// <param name="data">The data, when it can be read as the type.</param>
    /// <returns>Whether the data was read.</returns>
    bool TryGetData<T>(string format, bool autoConvert, out T data);

    /// <summary>Tries to read the data in a format as a type, resolving the type that the format names.</summary>
    /// <typeparam name="T">The type to read the data as.</typeparam>
    /// <param name="format">The format of the data.</param>
    /// <param name="resolver">Resolves the type that the stored data names.</param>
    /// <param name="autoConvert">Whether the data may be converted to the format.</param>
    /// <param name="data">The data, when it can be read as the type.</param>
    /// <returns>Whether the data was read.</returns>
    bool TryGetData<T>(string format, Func<TypeName, Type> resolver, bool autoConvert, out T data);
}

#nullable restore annotations

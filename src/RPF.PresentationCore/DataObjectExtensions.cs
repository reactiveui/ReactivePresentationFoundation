// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection.Metadata;

namespace System.Windows;

#nullable disable annotations

/// <summary>Reads data from a data object as a requested type.</summary>
public static class DataObjectExtensions
{
    /// <summary>Provides the reads for a data object, which typed data objects answer directly.</summary>
    /// <param name="dataObject">The data object to read.</param>
    extension(IDataObject dataObject)
    {
        /// <summary>Tries to read the data as a type, using the type's full name as its format.</summary>
        /// <typeparam name="T">The type to read the data as.</typeparam>
        /// <param name="data">The data, when it can be read as the type.</param>
        /// <returns>Whether the data was read.</returns>
        public bool TryGetData<T>(out T data) => TryGetDataCore(dataObject, null, true, out data);

        /// <summary>Tries to read the data in a format as a type.</summary>
        /// <typeparam name="T">The type to read the data as.</typeparam>
        /// <param name="format">The format of the data.</param>
        /// <param name="data">The data, when it can be read as the type.</param>
        /// <returns>Whether the data was read.</returns>
        public bool TryGetData<T>(string format, out T data) => TryGetDataCore(dataObject, format, true, out data);

        /// <summary>Tries to read the data in a format as a type, optionally converting it to the format.</summary>
        /// <typeparam name="T">The type to read the data as.</typeparam>
        /// <param name="format">The format of the data.</param>
        /// <param name="autoConvert">Whether the data may be converted to the format.</param>
        /// <param name="data">The data, when it can be read as the type.</param>
        /// <returns>Whether the data was read.</returns>
        public bool TryGetData<T>(string format, bool autoConvert, out T data) =>
            TryGetDataCore(dataObject, format, autoConvert, out data);

        /// <summary>Tries to read the data in a format as a type, resolving the type that the format names.</summary>
        /// <typeparam name="T">The type to read the data as.</typeparam>
        /// <param name="format">The format of the data.</param>
        /// <param name="resolver">Resolves the type that the stored data names. Only typed data objects use it.</param>
        /// <param name="autoConvert">Whether the data may be converted to the format.</param>
        /// <param name="data">The data, when it can be read as the type.</param>
        /// <returns>Whether the data was read.</returns>
        public bool TryGetData<T>(string format, Func<TypeName, Type> resolver, bool autoConvert, out T data) =>
            dataObject is ITypedDataObject typed
                ? typed.TryGetData(format, resolver, autoConvert, out data)
                : TryGetDataCore(dataObject, format, autoConvert, out data);
    }

    /// <summary>Reads the data of a data object that is not typed, keeping the value only when it is of the requested type.</summary>
    /// <typeparam name="T">The type to read the data as.</typeparam>
    /// <param name="dataObject">The data object to read.</param>
    /// <param name="format">The format of the data, or null for the type's full name.</param>
    /// <param name="autoConvert">Whether the data may be converted to the format.</param>
    /// <param name="data">The data, when it can be read as the type.</param>
    /// <returns>Whether the data was read.</returns>
    private static bool TryGetDataCore<T>(IDataObject dataObject, string format, bool autoConvert, out T data)
    {
        ArgumentNullException.ThrowIfNull(dataObject);
        var resolvedFormat = format ?? DefaultFormat<T>();
        if (dataObject is ITypedDataObject typed)
        {
            return typed.TryGetData(resolvedFormat, autoConvert, out data);
        }

        if (dataObject.GetData(resolvedFormat, autoConvert) is T value)
        {
            data = value;
            return true;
        }

        data = default;
        return false;
    }

    /// <summary>Gets the format a type's data is stored under when no format is given. Text is stored as Unicode text, as the data object stores it.</summary>
    /// <typeparam name="T">The type.</typeparam>
    /// <returns>The format name.</returns>
    private static string DefaultFormat<T>() =>
        typeof(T) == typeof(string) ? DataFormats.UnicodeText : typeof(T).FullName ?? typeof(T).Name;
}

#nullable restore annotations

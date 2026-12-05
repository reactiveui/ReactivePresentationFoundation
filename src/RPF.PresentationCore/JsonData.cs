// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace System.Windows.Ole;

/// <summary>A value that was stored as JSON.</summary>
/// <typeparam name="T">The type that was serialized.</typeparam>
internal sealed class JsonData<T> : IJsonData
{
    /// <summary>Initializes a new instance of the <see cref="JsonData{T}"/> class.</summary>
    /// <param name="jsonBytes">The JSON text, as UTF-8.</param>
    private JsonData(byte[] jsonBytes) => JsonBytes = jsonBytes;

    /// <inheritdoc/>
    public byte[] JsonBytes { get; }

    /// <inheritdoc/>
    public string InnerTypeAssemblyQualifiedName => typeof(T).AssemblyQualifiedName ?? typeof(T).FullName ?? typeof(T).Name;

    /// <inheritdoc/>
    public object Deserialize()
    {
        object? result;
        try
        {
            result = JsonSerializer.Deserialize(JsonBytes, TypeInfo());
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException or InvalidOperationException or ArgumentException)
        {
            result = new NotSupportedException(exception.Message);
        }

        return result ?? throw new InvalidOperationException();
    }

    /// <summary>Serializes a value with the default options of the JSON serializer.</summary>
    /// <param name="data">The value.</param>
    /// <returns>The JSON data.</returns>
    internal static JsonData<T> Create(T data) => new(JsonSerializer.SerializeToUtf8Bytes(data, TypeInfo()));

    /// <summary>Gets the metadata of the type from the default options of the JSON serializer.</summary>
    /// <returns>The metadata.</returns>
#if NET11_0_OR_GREATER
    private static JsonTypeInfo<T> TypeInfo() => JsonSerializerOptions.Default.GetTypeInfo<T>();
#else
    private static JsonTypeInfo<T> TypeInfo() => (JsonTypeInfo<T>)JsonSerializerOptions.Default.GetTypeInfo(typeof(T));
#endif
}

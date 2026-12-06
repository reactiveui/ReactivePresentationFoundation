// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace RPF;

/// <summary>Supplies the JSON metadata that <c>DataObject.SetDataAsJson</c>, <c>DataObject.TryGetData</c> and the clipboard use without reflection.</summary>
/// <remarks>
/// Register the source-generated <see cref="JsonSerializerContext"/> of the application, which must cover every type that is stored as JSON.
/// Registered resolvers are consulted first. When none of them knows a type, applications that allow reflection-based serialization use the default
/// options of the JSON serializer, as WPF does; trimmed and Native AOT applications, which turn that off, get a <see cref="NotSupportedException"/>.
/// </remarks>
public static class DataObjectJsonResolverRegistry
{
    /// <summary>The options that ask the registered resolvers.</summary>
    private static readonly JsonSerializerOptions RegisteredOptions = new() { TypeInfoResolver = new RegisteredResolvers() };

    /// <summary>Serializes registration.</summary>
    private static readonly Lock Gate = new();

    /// <summary>The registered resolvers, in registration order; the array is replaced as a whole when a resolver is added.</summary>
    private static IJsonTypeInfoResolver[] _resolvers = [];

    /// <summary>Adds a resolver, normally a source-generated <see cref="JsonSerializerContext"/>, that supplies JSON metadata for stored types.</summary>
    /// <param name="resolver">The resolver.</param>
    public static void Register(IJsonTypeInfoResolver resolver)
    {
        ArgumentNullException.ThrowIfNull(resolver);
        lock (Gate)
        {
            Volatile.Write(ref _resolvers, [.. _resolvers, resolver]);
        }
    }

    /// <summary>Gets the JSON metadata of a type from the registered resolvers or, when reflection is allowed, from the default options.</summary>
    /// <param name="type">The type that is stored or read.</param>
    /// <returns>The metadata.</returns>
    /// <exception cref="NotSupportedException">No resolver knows the type and reflection-based serialization is off.</exception>
    internal static JsonTypeInfo GetTypeInfo(Type type)
    {
        if (RegisteredOptions.TryGetTypeInfo(type, out var registered))
        {
            return registered;
        }

        if (RuntimeTypeRegistry.ReflectionFallbackEnabled && RuntimeFeature.IsDynamicCodeSupported && JsonSerializer.IsReflectionEnabledByDefault)
        {
            return GetReflectionTypeInfo(type);
        }

        throw new NotSupportedException(
            $"No JSON metadata is registered for '{type}'. Register a source-generated context with RPF.DataObjectJsonResolverRegistry.Register.");
    }

    /// <summary>Gets the JSON metadata of a type.</summary>
    /// <typeparam name="T">The type that is stored or read.</typeparam>
    /// <returns>The metadata.</returns>
    internal static JsonTypeInfo<T> GetTypeInfo<T>() => (JsonTypeInfo<T>)GetTypeInfo(typeof(T));

    /// <summary>Gets the metadata from the default options of the JSON serializer.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The metadata.</returns>
    [RequiresUnreferencedCode("Serializing a type without registered metadata uses reflection over its members.")]
    [RequiresDynamicCode("Serializing a type without registered metadata can need run-time code generation.")]
    private static JsonTypeInfo GetReflectionTypeInfo(Type type) => JsonSerializerOptions.Default.GetTypeInfo(type);

    /// <summary>Asks the registered resolvers in order.</summary>
    private sealed class RegisteredResolvers : IJsonTypeInfoResolver
    {
        /// <inheritdoc/>
        public JsonTypeInfo? GetTypeInfo(Type type, JsonSerializerOptions options)
        {
            var resolvers = Volatile.Read(ref _resolvers);
            for (var i = 0; i < resolvers.Length; i++)
            {
                if (resolvers[i].GetTypeInfo(type, options) is { } info)
                {
                    return info;
                }
            }

            return null;
        }
    }
}

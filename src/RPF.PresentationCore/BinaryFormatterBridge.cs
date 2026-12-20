// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/winforms v11.0.0, src/System.Private.Windows.Core/src/System/Private/Windows/Ole/BinaryFormatUtilities.cs.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.Serialization;
using RPF;

namespace System.Windows.Ole;

/// <summary>
/// Hands an object to <c>BinaryFormatter</c> when both of its switches are set, as WPF does.
/// The runtime's own <c>BinaryFormatter</c> raises <see cref="PlatformNotSupportedException"/>; an app that references the
/// unsupported compatibility package gets a working one. The formatter is reached by name, so it only runs with reflection discovery on.
/// </summary>
internal static class BinaryFormatterBridge
{
    /// <summary>The message of the runtime when <c>BinaryFormatter</c> is not available.</summary>
    internal const string Removed = "BinaryFormatter serialization and deserialization have been removed. See https://aka.ms/binaryformatter for more information.";

    /// <summary>The name of the formatter type.</summary>
    private const string FormatterTypeName = "System.Runtime.Serialization.Formatters.Binary.BinaryFormatter, System.Runtime.Serialization.Formatters";

    /// <summary>The name of the type of the assembly format of the formatter.</summary>
    private const string AssemblyStyleTypeName = "System.Runtime.Serialization.Formatters.FormatterAssemblyStyle, System.Runtime.Serialization.Formatters";

    /// <summary>The members of the formatter that are set or called.</summary>
    private const BindingFlags PublicInstance = BindingFlags.Public | BindingFlags.Instance;

    /// <summary>Serializes an object with <c>BinaryFormatter</c>.</summary>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="value">The object.</param>
    /// <exception cref="PlatformNotSupportedException"><c>BinaryFormatter</c> is not available.</exception>
    internal static void Serialize(Stream stream, object value)
    {
        if (!RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            throw new PlatformNotSupportedException(Removed);
        }

        SerializeWithReflection(stream, value);
    }

    /// <summary>Deserializes an object with <c>BinaryFormatter</c>, ignoring the versions of assemblies.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="binder">The binder that limits the types.</param>
    /// <returns>The object.</returns>
    /// <exception cref="PlatformNotSupportedException"><c>BinaryFormatter</c> is not available.</exception>
    /// <exception cref="NotSupportedException">The binder does not allow a type of the object.</exception>
    internal static object? Deserialize(Stream stream, SerializationBinder binder)
    {
        if (!RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            throw new PlatformNotSupportedException(Removed);
        }

        try
        {
            return DeserializeWithReflection(stream, binder);
        }
        catch (SerializationException exception) when (exception.InnerException is NotSupportedException inner)
        {
            // The binder's refusal flows up as WPF raises it.
            throw inner;
        }
    }

    /// <summary>Serializes an object with the formatter found by name.</summary>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="value">The object.</param>
    [RequiresUnreferencedCode("BinaryFormatter is found by name and serializes the members of the object graph by reflection.")]
    private static void SerializeWithReflection(Stream stream, object value)
    {
        var type = Type.GetType(FormatterTypeName, throwOnError: true)!;
        var formatter = Activator.CreateInstance(type)!;
        _ = type.GetMethod(nameof(Serialize), PublicInstance, [typeof(Stream), typeof(object)])!
            .Invoke(formatter, BindingFlags.DoNotWrapExceptions, binder: null, [stream, value], culture: null);
    }

    /// <summary>Deserializes an object with the formatter found by name.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="binder">The binder that limits the types.</param>
    /// <returns>The object.</returns>
    [RequiresUnreferencedCode("BinaryFormatter is found by name and creates the types of the object graph by reflection.")]
    private static object? DeserializeWithReflection(Stream stream, SerializationBinder binder)
    {
        var type = Type.GetType(FormatterTypeName, throwOnError: true)!;
        var formatter = Activator.CreateInstance(type)!;
        type.GetProperty(nameof(Binder), PublicInstance)!.SetValue(formatter, binder);

        // FormatterAssemblyStyle.Simple, so that the versions of assemblies are not considered.
        var style = Type.GetType(AssemblyStyleTypeName, throwOnError: true)!;
        type.GetProperty("AssemblyFormat", PublicInstance)!.SetValue(formatter, Enum.ToObject(style, 0));
        return type.GetMethod(nameof(Deserialize), PublicInstance, [typeof(Stream)])!
            .Invoke(formatter, BindingFlags.DoNotWrapExceptions, binder: null, [stream], culture: null);
    }
}

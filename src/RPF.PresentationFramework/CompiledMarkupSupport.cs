// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Reports that compiled markup cannot be loaded at run time without reflection discovery.</summary>
internal static class CompiledMarkupSupport
{
    /// <summary>Creates the exception that reports a compiled markup loader that cannot be used while reflection discovery is disabled.</summary>
    /// <param name="operation">The operation that is not available, such as loading a component.</param>
    /// <returns>The exception to throw.</returns>
    internal static NotSupportedException ReflectionRequired(string operation) =>
        new($"{operation} needs RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled, because compiled markup names types, members and converters by string. Compile the markup into code instead.");
}

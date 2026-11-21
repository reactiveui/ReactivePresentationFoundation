// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.XamlArrayWriterAot.Tests;

/// <summary>Exposes linked array registration to the isolated Native AOT fixture.</summary>
public static class ArrayWriterProbe
{
    /// <summary>Registers the array element types used by the fixture.</summary>
    public static void RegisterKnownTypes()
    {
        XamlArrayRegistration<string>.Register();
        XamlArrayRegistration<int>.Register();
        XamlArrayRegistration<uint>.Register();
        XamlArrayRegistration<string[]>.Register();
    }

    /// <summary>Resolves a registered or dynamic vector type.</summary>
    /// <param name="type">The element type.</param>
    /// <returns>The vector type.</returns>
    public static Type GetArrayType(Type type) => XamlArrayRegistry.GetArrayType(type);
}

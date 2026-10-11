// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Nrbf;

/// <summary>The type of a member of a class in the .NET remoting binary format.</summary>
/// <param name="Type">The kind of type.</param>
/// <param name="Primitive">The primitive type, for a primitive or an array of primitives.</param>
/// <param name="ClassName">The name of the class, for a class of the core library.</param>
internal readonly record struct NrbfMemberType(NrbfBinaryType Type, NrbfPrimitiveType Primitive = NrbfPrimitiveType.None, string? ClassName = null)
{
    /// <summary>Gets the type of a primitive member.</summary>
    /// <param name="primitive">The primitive type.</param>
    /// <returns>The member type.</returns>
    internal static NrbfMemberType OfPrimitive(NrbfPrimitiveType primitive) => new(NrbfBinaryType.Primitive, primitive);

    /// <summary>Gets the type of a member that is an array of primitives.</summary>
    /// <param name="primitive">The primitive type of the elements.</param>
    /// <returns>The member type.</returns>
    internal static NrbfMemberType OfPrimitiveArray(NrbfPrimitiveType primitive) => new(NrbfBinaryType.PrimitiveArray, primitive);

    /// <summary>Gets the type of a member that is a class of the core library.</summary>
    /// <param name="className">The name of the class.</param>
    /// <returns>The member type.</returns>
    internal static NrbfMemberType OfSystemClass(string className) => new(NrbfBinaryType.SystemClass, NrbfPrimitiveType.None, className);

    /// <summary>Gets the type of a member that is a string.</summary>
    /// <returns>The member type.</returns>
    internal static NrbfMemberType OfString() => new(NrbfBinaryType.String);

    /// <summary>Gets the type of a member that is an array of strings.</summary>
    /// <returns>The member type.</returns>
    internal static NrbfMemberType OfStringArray() => new(NrbfBinaryType.StringArray);

    /// <summary>Gets the type of a member that is an array of objects.</summary>
    /// <returns>The member type.</returns>
    internal static NrbfMemberType OfObjectArray() => new(NrbfBinaryType.ObjectArray);
}

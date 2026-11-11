// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf Baml2006KeyRecord. Licensed under the MIT license.
namespace System.Windows.Baml2006;

/// <summary>Holds a static resource reference whose key is a type, a static member or a string.</summary>
internal sealed class Baml2006OptimizedStaticResource
{
    /// <summary>The flag set when the key is a type reference.</summary>
    private const byte TypeExtensionValueMask = 0x01;

    /// <summary>The flag set when the key is a static member reference.</summary>
    private const byte StaticExtensionValueMask = 0x02;

    /// <summary>Initializes a new instance of the <see cref="Baml2006OptimizedStaticResource"/> class.</summary>
    /// <param name="flags">The record flags.</param>
    /// <param name="keyId">The identifier of the key.</param>
    internal Baml2006OptimizedStaticResource(byte flags, short keyId)
    {
        IsKeyTypeExtension = (flags & TypeExtensionValueMask) != 0;
        IsKeyStaticExtension = (flags & StaticExtensionValueMask) != 0;
        KeyId = keyId;
    }

    /// <summary>Gets the identifier of the key.</summary>
    internal short KeyId { get; }

    /// <summary>Gets a value indicating whether the key is a static member reference.</summary>
    internal bool IsKeyStaticExtension { get; }

    /// <summary>Gets a value indicating whether the key is a type reference.</summary>
    internal bool IsKeyTypeExtension { get; }
}

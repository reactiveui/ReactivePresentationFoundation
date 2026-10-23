// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Supplies synthetic friend metadata and assembly identities to visibility tests.</summary>
internal sealed class VisibilityFriendAssembly : Assembly
{
    /// <summary>The synthetic assembly identity.</summary>
    private readonly AssemblyName _name;

    /// <summary>The synthetic friend metadata declarations.</summary>
    private readonly IList<CustomAttributeData> _attributes;

    /// <summary>Initializes a new instance of the <see cref="VisibilityFriendAssembly"/> class.</summary>
    /// <param name="name">The simple assembly name.</param>
    /// <param name="attributes">The friend metadata.</param>
    internal VisibilityFriendAssembly(string name, params CustomAttributeData[] attributes)
        : this(name, (byte[]?)null, attributes)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="VisibilityFriendAssembly"/> class.</summary>
    /// <param name="name">The simple assembly name.</param>
    /// <param name="publicKeyToken">The reader public key token as hexadecimal text.</param>
    /// <param name="attributes">The friend metadata.</param>
    internal VisibilityFriendAssembly(string name, string publicKeyToken, params CustomAttributeData[] attributes)
        : this(name, ParseToken(publicKeyToken), attributes)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="VisibilityFriendAssembly"/> class.</summary>
    /// <param name="name">The simple assembly name.</param>
    /// <param name="publicKeyToken">The reader public key token bytes.</param>
    /// <param name="attributes">The friend metadata.</param>
    internal VisibilityFriendAssembly(string name, byte[]? publicKeyToken, params CustomAttributeData[] attributes)
    {
        _name = new(name);
        if (publicKeyToken is not null)
        {
            _name.SetPublicKeyToken(publicKeyToken);
        }

        _attributes = Array.AsReadOnly(attributes);
    }

    /// <inheritdoc />
    public override string FullName => _name.FullName;

    /// <summary>Gets the number of times metadata was requested.</summary>
    internal int MetadataReadCount { get; private set; }

    /// <inheritdoc />
    public override AssemblyName GetName(bool copiedName) => _name;

    /// <inheritdoc />
    public override IList<CustomAttributeData> GetCustomAttributesData()
    {
        MetadataReadCount++;
        return _attributes;
    }

    /// <summary>Converts a token's hexadecimal representation to bytes.</summary>
    /// <param name="token">The hexadecimal token, or null when no token is present.</param>
    /// <returns>The token bytes.</returns>
    private static byte[]? ParseToken(string token) => token is null ? null : Convert.FromHexString(token);
}

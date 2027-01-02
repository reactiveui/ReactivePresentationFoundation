// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;

namespace System.Windows;

/// <summary>Provides one stable resource identity for a value of the system, which resource lookup resolves to the current value.</summary>
[TypeConverter(typeof(SystemKeyConverter))]
internal sealed class SystemValueResourceKey : ResourceKey, ISystemResourceKey, IStaticMemberKey
{
    /// <summary>The diagnostic identity.</summary>
    private readonly string _name;

    /// <summary>Reads the value the key stands for.</summary>
    private readonly Func<object> _read;

    /// <summary>Initializes a new instance of the <see cref="SystemValueResourceKey"/> class.</summary>
    /// <param name="ownerType">The type whose static property holds the key.</param>
    /// <param name="name">The name of the key property, with or without its "Key" ending.</param>
    /// <param name="read">Reads the value the key stands for.</param>
    internal SystemValueResourceKey(Type ownerType, string name, Func<object> read)
    {
        OwnerType = ownerType;
        _name = name;
        _read = read;
    }

    /// <inheritdoc/>
    public Type OwnerType { get; }

    /// <inheritdoc/>
    public object Resource => _read();

    /// <inheritdoc/>
    public override Assembly Assembly => typeof(SystemValueResourceKey).Assembly;

    /// <inheritdoc/>
    public override string ToString() => _name;
}

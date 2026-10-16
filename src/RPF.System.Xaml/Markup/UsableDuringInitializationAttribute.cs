// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Declares whether instances of a class can be used during initialization.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public sealed class UsableDuringInitializationAttribute : Attribute
{
    /// <summary>Stores the declared initialization capability.</summary>
    private readonly bool _usable;

    /// <summary>Initializes a new instance of the <see cref="UsableDuringInitializationAttribute"/> class.</summary>
    /// <param name="usable">Whether an instance can be used during initialization.</param>
    public UsableDuringInitializationAttribute(bool usable) => _usable = usable;

    /// <summary>Gets whether an instance can be used during initialization.</summary>
    public bool Usable => _usable;
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>Value type with an explicit parameterless constructor that registration runs for its default.</summary>
internal readonly record struct AotSampleConstructedStruct
{
    /// <summary>The value assigned by the parameterless constructor.</summary>
    public const int ConstructedValue = 42;

    /// <summary>Initializes a new instance of the <see cref="AotSampleConstructedStruct"/> struct with the constructed value.</summary>
    public AotSampleConstructedStruct()
    {
        Value = ConstructedValue;
    }

    /// <summary>Gets the value assigned by the parameterless constructor.</summary>
    public int Value { get; }
}

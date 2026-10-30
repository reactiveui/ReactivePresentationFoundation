// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>A visible custom value type returned by an elevated factory.</summary>
public readonly record struct XamlConstructionReentrancyParityTestsFactoryValueReturnStruct
{
    /// <summary>Initializes a new instance of the <see cref="XamlConstructionReentrancyParityTestsFactoryValueReturnStruct"/> struct.</summary>
    /// <param name="value">The stored value.</param>
    public XamlConstructionReentrancyParityTestsFactoryValueReturnStruct(int value) => Value = value;

    /// <summary>Gets the stored value.</summary>
    public int Value { get; }
}

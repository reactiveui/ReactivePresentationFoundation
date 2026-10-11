// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Provides an internal converter with a private constructor.</summary>
internal sealed class XamlConstructionReentrancyParityInternalPrivateConverter : XamlConstructionReentrancyParityTests.HiddenConverterBase
{
    /// <summary>Initializes a new instance of the <see cref="XamlConstructionReentrancyParityInternalPrivateConverter"/> class.</summary>
    private XamlConstructionReentrancyParityInternalPrivateConverter() => XamlConstructionReentrancyParityTests.RecordHiddenConverterConstructor();

    /// <summary>Preserves the private constructor for reflection.</summary>
    /// <returns>A converter instance.</returns>
    internal static XamlConstructionReentrancyParityInternalPrivateConverter Preserve() => new();
}

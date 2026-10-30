// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Provides an internal converter with a public constructor.</summary>
internal sealed class XamlConstructionReentrancyParityInternalPublicConverter : XamlConstructionReentrancyParityTests.HiddenConverterBase
{
    /// <summary>Initializes a new instance of the <see cref="XamlConstructionReentrancyParityInternalPublicConverter"/> class.</summary>
    public XamlConstructionReentrancyParityInternalPublicConverter() => XamlConstructionReentrancyParityTests.RecordHiddenConverterConstructor();

    /// <summary>Preserves the constructor for reflection.</summary>
    /// <returns>A converter instance.</returns>
    internal static XamlConstructionReentrancyParityInternalPublicConverter Preserve() => new();
}

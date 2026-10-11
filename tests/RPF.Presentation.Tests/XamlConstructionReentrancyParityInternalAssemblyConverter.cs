// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Provides an internal converter with an internal constructor.</summary>
internal sealed class XamlConstructionReentrancyParityInternalAssemblyConverter : XamlConstructionReentrancyParityTests.HiddenConverterBase
{
    /// <summary>Initializes a new instance of the <see cref="XamlConstructionReentrancyParityInternalAssemblyConverter"/> class.</summary>
    internal XamlConstructionReentrancyParityInternalAssemblyConverter() => XamlConstructionReentrancyParityTests.RecordHiddenConverterConstructor();

    /// <summary>Preserves the constructor for reflection.</summary>
    /// <returns>A converter instance.</returns>
    internal static XamlConstructionReentrancyParityInternalAssemblyConverter Preserve() => new();
}

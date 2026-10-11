// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Provides a separately qualified factory owner for source-derived construction checks.</summary>
public static class XamlConstructionReentrancyParityFactoryOwner
{
    /// <summary>Creates the declared construction fixture through a different schema owner.</summary>
    /// <returns>The compatible fixture returned by the qualified factory.</returns>
    public static XamlConstructionReentrancyParityTests.ConstructionRoot Create() => XamlConstructionReentrancyParityTests.ConstructionRoot.Create();
}

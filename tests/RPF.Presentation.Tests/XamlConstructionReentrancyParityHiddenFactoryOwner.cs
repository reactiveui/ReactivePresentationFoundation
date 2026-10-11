// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Supplies an existing factory owner that a writer without assembly access must reject.</summary>
internal static class XamlConstructionReentrancyParityHiddenFactoryOwner
{
    /// <summary>Creates a compatible fixture if owner visibility is incorrectly bypassed.</summary>
    /// <returns>The fixture exposing an unexpected invocation through its construction count.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2324",
        Justification = "WPF resolves public static factories while independently checking the internal owner's visibility; the method must remain public.")]
    public static XamlConstructionReentrancyParityTests.ConstructionRoot Create() => XamlConstructionReentrancyParityTests.ConstructionRoot.Create();
}

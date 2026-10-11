// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Provides qualified factories on a same-assembly internal owner.</summary>
internal static class XamlConstructionReentrancyParityInternalQualifiedFactoryOwner
{
    /// <summary>Creates a result through a public factory.</summary>
    /// <param name="state">The per-call observations.</param>
    /// <returns>The created result.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2324",
        Justification = "WPF resolves public static factories while independently checking the internal owner's visibility; this method must remain public.")]
    public static XamlConstructionReentrancyParityTests.HiddenFactoryResult CreatePublic(XamlConstructionReentrancyParityTests.HiddenFactoryState state)
    {
        state.Entries++;
        if (state.FailFirst && state.Entries == 1)
        {
            throw state.Failure;
        }

        state.Successes++;
        return state.Result = new(state);
    }

    /// <summary>Creates a result through an internal factory.</summary>
    /// <param name="state">The per-call observations.</param>
    /// <returns>The created result.</returns>
    internal static XamlConstructionReentrancyParityTests.HiddenFactoryResult CreateInternal(XamlConstructionReentrancyParityTests.HiddenFactoryState state) =>
        CreatePrivate(state);

    /// <summary>Preserves the internal and private factory methods for reflection.</summary>
    /// <returns>The retained factory delegates.</returns>
    internal static Delegate[] Preserve() =>
    [
        (Func<XamlConstructionReentrancyParityTests.HiddenFactoryState, XamlConstructionReentrancyParityTests.HiddenFactoryResult>)CreateInternal,
        (Func<XamlConstructionReentrancyParityTests.HiddenFactoryState, XamlConstructionReentrancyParityTests.HiddenFactoryResult>)CreatePrivate,
    ];

    /// <summary>Creates a result through a private factory.</summary>
    /// <param name="state">The per-call observations.</param>
    /// <returns>The created result.</returns>
    private static XamlConstructionReentrancyParityTests.HiddenFactoryResult CreatePrivate(XamlConstructionReentrancyParityTests.HiddenFactoryState state) =>
        CreatePublic(state);
}

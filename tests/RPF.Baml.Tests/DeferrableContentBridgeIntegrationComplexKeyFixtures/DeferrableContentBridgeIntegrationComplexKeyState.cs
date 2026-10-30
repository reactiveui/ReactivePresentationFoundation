// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Threading;

namespace DeferredFixture;

/// <summary>Retains per-test observations for SDK static resource keys.</summary>
internal sealed class DeferrableContentBridgeIntegrationComplexKeyState
{
    /// <summary>The asynchronous test-local state slot.</summary>
    private static readonly AsyncLocal<DeferrableContentBridgeIntegrationComplexKeyState?> Active = new();

    /// <summary>Gets or sets the current test-local state.</summary>
    internal static DeferrableContentBridgeIntegrationComplexKeyState? Current
    {
        get => Active.Value;
        set => Active.Value = value;
    }

    /// <summary>Gets the first identity key.</summary>
    internal object KeyA { get; } = new();

    /// <summary>Gets the second identity key.</summary>
    internal object KeyB { get; } = new();

    /// <summary>Gets ordered static key getter calls.</summary>
    internal List<string> Calls { get; } = [];

    /// <summary>Gets or sets a failure for the second key getter.</summary>
    internal Exception? FailureB { get; set; }

    /// <summary>Gets or sets the number of resource value constructions.</summary>
    internal int ValueConstructions { get; set; }

    /// <summary>Gets or sets the number of resource value setter calls.</summary>
    internal int ValueSetters { get; set; }

    /// <summary>Reads the first key and records the access.</summary>
    /// <returns>The first identity key.</returns>
    internal object ReadA()
    {
        Calls.Add("A");
        return KeyA;
    }

    /// <summary>Reads the second key and records the access.</summary>
    /// <returns>The second identity key.</returns>
    internal object ReadB()
    {
        Calls.Add("B");
        if (FailureB is null)
        {
            return KeyB;
        }

        throw FailureB;
    }
}

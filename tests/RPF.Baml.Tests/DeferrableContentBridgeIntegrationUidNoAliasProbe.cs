// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>Observes a UID directive on a type without a declared UID alias.</summary>
public sealed class DeferrableContentBridgeIntegrationUidNoAliasProbe
{
    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationUidNoAliasProbe"/> class.</summary>
    public DeferrableContentBridgeIntegrationUidNoAliasProbe()
    {
        var state = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        if (state is null)
        {
            return;
        }

        state.ValueConstructions++;
    }

    /// <summary>Gets or sets an ordinary property not declared as a directive alias.</summary>
    public string Uid { get; } = "initial";

    /// <summary>Gets or sets the SDK's ordinary label.</summary>
    public string? Label { get; set; }
}

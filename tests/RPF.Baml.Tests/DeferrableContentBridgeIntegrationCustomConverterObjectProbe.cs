// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>Observes a deferred raw string assigned to an object-valued member.</summary>
public sealed class DeferrableContentBridgeIntegrationCustomConverterObjectProbe
{
    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationCustomConverterObjectProbe"/> class.</summary>
    public DeferrableContentBridgeIntegrationCustomConverterObjectProbe()
    {
        var state = DeferrableContentBridgeIntegrationCustomConverterState.Current;
        if (state is null)
        {
            return;
        }

        state.ProbeConstructions++;
    }

    /// <summary>Gets or sets the raw value from the serialized SDK property.</summary>
    public object? Value
    {
        get => field;
        set
        {
            var state = DeferrableContentBridgeIntegrationCustomConverterState.Current;
            if (state is not null)
            {
                state.SetterCalls++;
            }

            field = value;
        }
    }
}

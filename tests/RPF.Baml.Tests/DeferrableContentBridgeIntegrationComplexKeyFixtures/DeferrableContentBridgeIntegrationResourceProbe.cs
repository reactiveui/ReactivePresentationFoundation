// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace DeferredFixture;

/// <summary>The lazily inflated resource value in the SDK key fixture.</summary>
public sealed class DeferrableContentBridgeIntegrationResourceProbe
{
    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationResourceProbe"/> class.</summary>
    public DeferrableContentBridgeIntegrationResourceProbe()
    {
        var state = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        if (state is null)
        {
            return;
        }

        state.ValueConstructions++;
    }

    /// <summary>Gets or sets the SDK value label.</summary>
    public string? Label
    {
        get => field;
        set
        {
            var state = DeferrableContentBridgeIntegrationComplexKeyState.Current;
            if (state is not null)
            {
                state.ValueSetters++;
            }

            field = value;
        }
    }
}

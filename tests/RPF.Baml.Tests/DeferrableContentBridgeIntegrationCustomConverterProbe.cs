// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace DeferredFixture;

/// <summary>The deferred resource whose member selects a custom converter.</summary>
public sealed class DeferrableContentBridgeIntegrationCustomConverterProbe
{
    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationCustomConverterProbe"/> class.</summary>
    public DeferrableContentBridgeIntegrationCustomConverterProbe()
    {
        var state = DeferrableContentBridgeIntegrationCustomConverterState.Current;
        if (state is null)
        {
            return;
        }

        state.ProbeConstructions++;
    }

    /// <summary>Gets or sets the value converted from the serialized SDK text.</summary>
    [TypeConverter(typeof(DeferrableContentBridgeIntegrationCustomValueConverter))]
    public DeferrableContentBridgeIntegrationCustomConverterValue? Value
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

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace DeferredFixture;

/// <summary>Observes a deferred x:Uid through its declared property alias.</summary>
[UidProperty(nameof(Uid))]
public sealed class DeferrableContentBridgeIntegrationUidProbe
{
    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationUidProbe"/> class.</summary>
    public DeferrableContentBridgeIntegrationUidProbe()
    {
        var state = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        if (state is null)
        {
            return;
        }

        state.ValueConstructions++;
    }

    /// <summary>Gets the UID setter count.</summary>
    public int UidSetterCalls { get; private set; }

    /// <summary>Gets the label setter count.</summary>
    public int LabelSetterCalls { get; private set; }

    /// <summary>Gets the UID observed when Label was assigned.</summary>
    public string? UidAtLabel { get; private set; }

    /// <summary>Gets or sets the UID directive's declared alias.</summary>
    public string Uid
    {
        get => field;
        set
        {
            UidSetterCalls++;
            field = value;
        }
    } = "initial";

    /// <summary>Gets or sets the ordinary SDK property.</summary>
    public string? Label
    {
        get => field;
        set
        {
            LabelSetterCalls++;
            UidAtLabel = Uid;
            field = value;
        }
    }
}

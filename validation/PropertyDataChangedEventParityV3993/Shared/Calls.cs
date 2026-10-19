// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Ink;

namespace PropertyDataChangedEventParityV3993.Caller;

#nullable disable annotations

/// <summary>Exercises every public member through ordinary strongly typed consumer calls.</summary>
[SuppressMessage("Style", "SST1449", Justification = "Console output is the contract of this executable evidence fixture.")]
[SuppressMessage("Style", "SST2228", Justification = "A typed delegate local proves that the public delegate is directly consumable.")]
public static class Calls
{
    /// <summary>Runs the deterministic caller observation.</summary>
    /// <returns>Zero when all public calls preserve their inputs.</returns>
    public static int Main()
    {
        string observation = Exercise();
        if (!string.Equals(observation, "01234567-89ab-cdef-0123-456789abcdef|True|True|True|True", StringComparison.Ordinal))
        {
            return 1;
        }

        Console.WriteLine(observation);
        return 0;
    }

    /// <summary>Constructs, reads, and dispatches the passive event data.</summary>
    /// <returns>A deterministic observation string.</returns>
    public static string Exercise()
    {
        Guid propertyGuid = Guid.ParseExact("0123456789abcdef0123456789abcdef", "N");
        var newValue = new object();
        var payload = new PropertyDataChangedEventArgs(propertyGuid, newValue, null);
        object sender = new();
        object observedSender = null;
        PropertyDataChangedEventArgs observedPayload = null;
        PropertyDataChangedEventHandler handler = (actualSender, actualPayload) =>
        {
            observedSender = actualSender;
            observedPayload = actualPayload;
        };

        handler(sender, payload);
        bool newValuePreserved = ReferenceEquals(payload.NewValue, newValue);
        bool previousValuePreserved = payload.PreviousValue is null;
        bool senderPreserved = ReferenceEquals(observedSender, sender);
        bool payloadPreserved = ReferenceEquals(observedPayload, payload);
        return FormattableString.Invariant(
            $"{payload.PropertyGuid}|{newValuePreserved}|{previousValuePreserved}|{senderPreserved}|{payloadPreserved}");
    }
}

#nullable restore annotations

using System.Windows.Ink;

namespace PropertyDataChangedEventParityV3993.GenuineCaller;

#nullable disable annotations

/// <summary>Exercises the complete public surface after compiling only against the official WPF reference owner.</summary>
public static class Caller
{
    /// <summary>Constructs, reads, and dispatches the event data.</summary>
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

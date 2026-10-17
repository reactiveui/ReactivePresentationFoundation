# Rendering event arguments

`System.Windows.Media.RenderingEventArgs` is a public, unsealed `EventArgs` subclass in PresentationCore. Its constructor, `RenderingEventArgs(TimeSpan renderingTime)`, is internal. Application code receives an existing argument instance; there is no public or parameterless constructor.

`RenderingTime` has a public getter and no setter. It describes the estimated time at which the next frame will render. The constructor retains any supplied `TimeSpan` unchanged, including zero, negative values, `TimeSpan.MinValue`, and `TimeSpan.MaxValue`. The getter returns the same ticks on repeated reads, without validation, clamping, normalization, or time calculation.

An `EventHandler` can inspect a received argument without constructing one or requiring a particular event owner:

```csharp
using System;
using System.Windows.Media;

EventHandler handler = (sender, args) =>
{
    if (args is RenderingEventArgs renderingArgs)
    {
        TimeSpan estimatedTime = renderingArgs.RenderingTime;
        Console.WriteLine(estimatedTime);
    }
};
```

This declares a consumer handler only; it does not subscribe to an event or produce a frame. The standalone argument class does not establish `CompositionTarget`, event production, frame scheduling, or native frame parity.

The implementation follows the [retained dotnet/wpf v10.0.0 source](../validation/RenderingEventArgsParityV1675/Guidance/RenderingEventArgs.cs.txt), with its [retained MIT license](../validation/RenderingEventArgsParityV1675/Guidance/LICENSE.TXT). The [validation fixture](../validation/RenderingEventArgsParityV1675/README.md) uses reflected construction solely to verify the internal constructor and stored payload. Reflection is a fixture technique, not a public consumer construction API.



The [joint acceptance dossier](validation/media-event-payloads-2026-10-17/README.md) records passing raw metadata comparison, genuine-reference callers and the first combined 17-case execution. Whole-source line coverage is 4/4 (100%); there are no conditional branches (0/0, percentage null). Accepted source SHA-256: `1CB6DE1B5A18A7A32E442892BEED9BB3EA9E412A36CD377D42F077C5B40E6BDC`. These checks cover standalone payload contracts and do not establish an event producer, owner integration or Windows-runtime replay.

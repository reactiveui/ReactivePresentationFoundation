# Download-progress event arguments

`System.Windows.Media.Imaging.DownloadProgressEventArgs` is a public, unsealed `EventArgs` subclass in PresentationCore. Its only constructor, `DownloadProgressEventArgs(int percentComplete)`, is internal. Application code receives these arguments through a handler; there is no public or parameterless constructor.

`Progress` is a read-only `int` property with a public getter and no setter. It retains the supplied integer unchanged, including values outside 0–100 and `int.MinValue`/`int.MaxValue`. The constructor performs no validation, clamping, normalization, or arithmetic. Repeated reads are stable, and separate instances retain independent payloads and ordinary reference identity.

```csharp
using System;
using System.Windows.Media.Imaging;

// A handler for arguments supplied by a producer.
EventHandler<DownloadProgressEventArgs> handler = (sender, args) =>
{
    int reportedProgress = args.Progress;
};
```

This example declares a standard `EventHandler<TEventArgs>` handler; it does not establish an event or a producer in this implementation. Consumers do not construct these arguments through a public API.

The implementation follows the [retained dotnet/wpf v10.0.0 source](../validation/DownloadProgressEventArgsParityV1676/Guidance/DownloadProgressEventArgs.cs.txt), with its [retained MIT license](../validation/DownloadProgressEventArgsParityV1676/Guidance/LICENSE.TXT). Although the official XML wording describes a percentage range, the retained implementation stores every integer unchanged.

The [validation fixture](../validation/DownloadProgressEventArgsParityV1676/README.md) uses reflected internal construction only as standalone fixture setup. Its genuine-reference caller reads supplied arguments through the public getter; reflection is not a consumer construction API. Accepted verification is recorded in the joint dossier below.

This scope covers the standalone event-data class only. It does not provide an actual download, bitmap loader, event producer, delivery behavior, or native/Windows runtime parity evidence.

The [joint acceptance dossier](validation/media-event-payloads-2026-10-17/README.md) records passing raw metadata comparison, genuine-reference callers and the first combined 17-case execution. Whole-source line coverage is 2/2 (100%); there are no conditional branches (0/0, percentage null). Accepted source SHA-256: `9CD61FEBCAC532D47A90EF9257A0F31315520D9C328FD76C2116ABD5EBC8C293`. These checks cover standalone payload contracts and do not establish an event producer, owner integration or Windows-runtime replay.

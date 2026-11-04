# XPS XML source reader oracle

The shared TUnit tests exercise RPF's unwired `XpsXmlSourceReader` and the actual
private `XpsSchemaValidator.XmlEncodingEnforcingTextReader` in WPF 10.0.13.
The genuine project pins both shared frameworks to 10.0.13 and disables runtime
roll-forward. Its factory sets the parser defaults used by the pinned loader:
DTD processing prohibited, normalization enabled, and external resolution disabled.

The implementation authority is
[FixedSchema.cs at WPF commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedSchema.cs).

The cases cover UTF-8 and both UTF-16 byte orders, BOMs, declarations, rejected
encoding aliases and UTF-32, DTD prohibition, XML normalization, initial source
buffering, and stream ownership on successful and failed reads. Construction
buffers bytes while retaining `ReadState.Initial`; closing the reader closes its
source. Encoding validation occurs on the first successful `Read`.

Run the genuine oracle on Windows:

```powershell
dotnet run --project validation/XpsXmlSourceReader/Genuine/Genuine.csproj -c Release -- --output Minimal
```

The same test file is included automatically by `RPF.Presentation.Tests` on all
portable targets. The reader remains an XML source foundation: it does not
perform compatibility preprocessing, schema/root/URI validation, package checks,
or object loading. Native AOT and macOS require their own verification; using
managed XML APIs alone does not establish support.

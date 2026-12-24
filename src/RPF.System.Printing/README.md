# RPF.System.Printing

This package is the `System.Printing` assembly: print servers, print queues and print jobs.

## When you need it

`ReactiveUI.RPF.Sdk` adds it to portable `UseWPF` projects.

## Find the default printer

```csharp
using System.Printing;

using var server = new LocalPrintServer();
string name = server.DefaultPrintQueue.FullName;
```

Windows uses the Windows print spooler. Linux and macOS use CUPS, the print service of those systems.

## Limits

- Printing is a preview feature. Test it with real printers.
- On Linux and macOS you have no printers when RPF finds no CUPS server.
- RPF sends pages to CUPS printers as PDF, not XPS.

## Documentation

- [Printing](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/documents/printing.md)

## License

MIT license. External libraries keep their own licenses.
Parts adapt source from [dotnet/wpf](https://github.com/dotnet/wpf) (MIT, .NET Foundation and Contributors).
The package holds the notices in `licenses/NOTICE.txt` and `licenses/DOTNET-WPF-LICENSE.txt`.

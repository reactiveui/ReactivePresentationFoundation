# RPF.ReachFramework

This package is the `ReachFramework` assembly: XPS documents, print tickets and print capabilities.

## When you need it

`ReactiveUI.RPF.Sdk` adds it to portable `UseWPF` projects.

## Set up a print ticket

```csharp
using System.Printing;

var ticket = new PrintTicket
{
    CopyCount = 2,
    PageOrientation = PageOrientation.Landscape,
};

using var stream = new MemoryStream();
ticket.SaveTo(stream);
```

## Limits

- Printing and XPS support are preview features. Test them with the printers and documents you support.

## Documentation

- [Fixed documents and XPS](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/documents/fixed-documents-and-xps.md)
- [Printing](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/documents/printing.md)

## License

MIT license. External libraries keep their own licenses.
Parts adapt source from [dotnet/wpf](https://github.com/dotnet/wpf) (MIT, .NET Foundation and Contributors).
The package holds the notices in `licenses/NOTICE.txt` and `licenses/DOTNET-WPF-LICENSE.txt`.

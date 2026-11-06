# Common-dialog resource Native AOT fixture

This fixture links the actual common-dialog resource reader and satellite resources into a strict Native AOT TUnit
executable. It checks neutral, translated and parent-culture lookup. It does not include the dialog implementation or
establish Native AOT support for the full folder-dialog path.

On Fedora Linux x64, a strict publish with .NET 10.0.14 Native AOT and the .NET 11 RC3 SDK passed all four fixture cases.
Native AOT localized lookup has not been tested on Windows or macOS.

For example, on Linux x64:

```sh
dotnet publish validation/CommonDialogResourcesAot/CommonDialogResourcesAot.csproj -c Release -r linux-x64 -o /tmp/rpf-dialog-resources-aot
/tmp/rpf-dialog-resources-aot/CommonDialogResourcesAot --treenode-filter '/*/*/LocalizedResourceTests/*'
```

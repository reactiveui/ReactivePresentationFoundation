# Filter event arguments

`System.Windows.Data.FilterEventArgs` is a public, unsealed `EventArgs` subclass in PresentationFramework. Its read-only `Item` property returns the supplied object reference unchanged, including null. Its read/write `Accepted` property starts as `true` and stores either Boolean value without changing `Item`. Each instance has its own acceptance flag.

The constructor is **internal** and takes one `object item` parameter; there is no public constructor. Application code can inspect and update an argument supplied to it:

```csharp
static void RejectNullItem(System.Windows.Data.FilterEventArgs args)
{
    if (args.Item is null)
        args.Accepted = false;
}
```

This is a standalone event-data contract. It does not establish a `CollectionViewSource` filtering pipeline or collection-view integration. The implementation is in [FilterEventArgs.cs](../src/RPF.PresentationFramework/Data/FilterEventArgs.cs) and follows the [dotnet/wpf v10.0.0 source](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Data/FilterEventArgs.cs).

Validation against Microsoft.WindowsDesktop.App.Ref 10.0.13 found matching raw and semantic declared public/protected metadata, including nullable encodings, and rejected 144 leaf mutation controls. That metadata scope excludes the internal constructor. A separate focused test checks its exact accessibility and parameter shape through reflection, invokes it, and uses an unchanged caller compiled against the genuine SDK to read `Item` and read/write `Accepted`. The test covers null and reference identity, default acceptance, repeated flag changes, unchanged payloads, and independent instances; the focused launcher reports one test passed with exit code zero.

The strict PresentationFramework build completed with zero warnings and errors; the associated six-module PDB/source check verified 1,061 source documents. Whole-class coverage passed with 7/7 executable lines; there are no executable branches (N/A). The [validation harness](../validation/FilterEventArgsParityV1377/README.md) describes the design, and the [data-contract evidence seal](validation/data-contracts-2026-10-17/README.md) retains the results. These results cover this event-data type only.

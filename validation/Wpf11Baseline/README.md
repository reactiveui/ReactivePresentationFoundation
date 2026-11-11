# WPF 11 baseline observations

The parity target is WPF 11.0.0. On 11 November 2026, a metadata-only comparison
of the four tracked reference assemblies found the same public top-level type
names in WPF 10.0.13 and 11.0.0: WindowsBase 133, System.Xaml 104,
PresentationCore 884 and PresentationFramework 779. A negative control removed
`System.Windows.FrameworkElement` from the 10.0.13 set and detected that one
missing name. The 10.0.13 desktop reference pack was resolved against the
installed .NET 10.0.14 core reference pack; the 11.0.0 desktop and core reference
packs came from the installed 11.0.0 SDK.

A separate comparison of declared public and protected member display
signatures on public top-level types found no differences between WPF 10.0.14
and 11.0.0 in these assemblies. This scan did not check nested types, forwards,
base types or interfaces, flags, attributes, defaults, nullability, enum values,
or behavior. It does not establish WPF 11 API parity. The inventory remains a
worklist whose existing totals originated with the 10.0.13 comparison.

WPF 11 reference assembly identities use version `11.0.0.0`; the current RPF
WPF identity props still specify `10.0.0.0`. Updating those binary identities
requires separate verification of .NET 10 compatibility, forwarding, consumers,
and the independently pinned `System.Windows.Extensions` runtime ownership.
The historical WPF 10 oracle observations in the inventory remain labeled with
the actual versions tested.

The type-set comparison used separate `MetadataLoadContext` instances and the
following reference paths. No Microsoft implementation assembly was executed.

| Input | Directory |
| --- | --- |
| WPF 10.0.13 | `%USERPROFILE%/.nuget/packages/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0` |
| .NET 10.0.14 | `C:/Program Files/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.14/ref/net10.0` |
| WPF 11.0.0 | `C:/Program Files/dotnet/packs/Microsoft.WindowsDesktop.App.Ref/11.0.0/ref/net11.0` |
| .NET 11.0.0 | `C:/Program Files/dotnet/packs/Microsoft.NETCore.App.Ref/11.0.0/ref/net11.0` |

To repeat a comparison, use the member mode of the inventory
tool. Its first directory is the candidate and its second is the WPF baseline,
so passing the 10.0.13 reference directory as the candidate reports every type
and member of 11.0.0 that 10.0.13 lacks:

```bash
dotnet run --project tools/MissingApiInventory -- --members <wpf-10.0.13-ref-dir> <wpf-11.0.0-ref-dir> <netcore-11.0.0-ref-dir>
```

The same mode with a directory of built RPF assemblies as the candidate lists
RPF's remaining type, base, interface and member differences from WPF 11.0.0.
The original type-set comparison was run on a Windows host with an equivalent
`MetadataLoadContext` script and a negative control that removed
`System.Windows.FrameworkElement` from the 10.0.13 set.

The WPF reference DLL SHA-256 values, 10.0.13 followed by 11.0.0, were:

| Assembly | 10.0.13 | 11.0.0 |
| --- | --- | --- |
| WindowsBase | `F1D0D54F72C01996D00C3B2705AF5A43640E011B109B058430995C44C58A732C` | `DBACE88304A8E5FDCB300743B01B498E7F59B66D1E6CD7E8DD21D3C2A5050191` |
| System.Xaml | `84ED34CA62F1121C29D608F5907648A06150F24037B054DB562F6B9EC013990F` | `0D395E00C4D2D89DDC79DFAC2EF4F28430D03957A7CBBF09989A48012B32B3B5` |
| PresentationCore | `BEA140C070282B1B9C42F8637218B88EC27B0ED1DE2DD72FB80F138612F8EFA5` | `6FCF36FDBCC885A70E982F698350D61A3930E722E36DA20CF794938AED18B2BD` |
| PresentationFramework | `BC08E2CDC2396A5BA481C77184C529C201E6D234DE4D7B5773241A61CF1A02A8` | `213097E52BB9074395715970CBB015CE8B4EDAAF4B757B89262A329CDE3DC879` |

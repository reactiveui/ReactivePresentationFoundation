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

To repeat the top-level type comparison on the same host, in PowerShell 7:

```powershell
Add-Type -Path "$env:LOCALAPPDATA/dotnetup/dotnet/sdk/10.0.403/System.Reflection.MetadataLoadContext.dll"
function Get-ReferenceTypes($desktop, $core, $name) {
    $paths = [string[]]@((Get-ChildItem $desktop -Filter *.dll).FullName + (Get-ChildItem $core -Filter *.dll).FullName)
    $context = [System.Reflection.MetadataLoadContext]::new([System.Reflection.PathAssemblyResolver]::new($paths))
    try {
        $assembly = $context.LoadFromAssemblyPath((Join-Path $desktop "$name.dll"))
        $names = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
        foreach ($type in $assembly.GetTypes()) {
            if ($type.IsPublic -and -not $type.IsNested) { [void]$names.Add($type.FullName) }
        }
        return ,$names
    } finally { $context.Dispose() }
}
$desktop10 = "$env:USERPROFILE/.nuget/packages/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0"
$core10 = 'C:/Program Files/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.14/ref/net10.0'
$desktop11 = 'C:/Program Files/dotnet/packs/Microsoft.WindowsDesktop.App.Ref/11.0.0/ref/net11.0'
$core11 = 'C:/Program Files/dotnet/packs/Microsoft.NETCore.App.Ref/11.0.0/ref/net11.0'
foreach ($name in @('WindowsBase', 'System.Xaml', 'PresentationCore', 'PresentationFramework')) {
    $old = Get-ReferenceTypes $desktop10 $core10 $name
    $new = Get-ReferenceTypes $desktop11 $core11 $name
    "${name}: $($old.Count) -> $($new.Count); added=$(@($new | Where-Object { -not $old.Contains($_) }).Count); removed=$(@($old | Where-Object { -not $new.Contains($_) }).Count)"
    if ($name -eq 'PresentationFramework') {
        if (-not $old.Remove('System.Windows.FrameworkElement')) { throw 'Negative control type was absent.' }
        $missing = @($new | Where-Object { -not $old.Contains($_) })
        if ($missing.Count -ne 1 -or $missing[0] -ne 'System.Windows.FrameworkElement') { throw 'Negative control failed.' }
    }
}
```

The WPF reference DLL SHA-256 values, 10.0.13 followed by 11.0.0, were:

| Assembly | 10.0.13 | 11.0.0 |
| --- | --- | --- |
| WindowsBase | `F1D0D54F72C01996D00C3B2705AF5A43640E011B109B058430995C44C58A732C` | `DBACE88304A8E5FDCB300743B01B498E7F59B66D1E6CD7E8DD21D3C2A5050191` |
| System.Xaml | `84ED34CA62F1121C29D608F5907648A06150F24037B054DB562F6B9EC013990F` | `0D395E00C4D2D89DDC79DFAC2EF4F28430D03957A7CBBF09989A48012B32B3B5` |
| PresentationCore | `BEA140C070282B1B9C42F8637218B88EC27B0ED1DE2DD72FB80F138612F8EFA5` | `6FCF36FDBCC885A70E982F698350D61A3930E722E36DA20CF794938AED18B2BD` |
| PresentationFramework | `BC08E2CDC2396A5BA481C77184C529C201E6D234DE4D7B5773241A61CF1A02A8` | `213097E52BB9074395715970CBB015CE8B4EDAAF4B757B89262A329CDE3DC879` |

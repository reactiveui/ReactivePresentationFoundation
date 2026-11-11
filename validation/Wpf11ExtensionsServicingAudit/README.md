# Original Extensions 11 servicing audit

This standalone TUnit audit retains original-package metadata and replays a
bounded public API matrix. It does **not** approve changing the RPF owner,
establish full Extensions API or behavior parity, or establish package,
deployment, trimming, AOT, UI or macOS acceptance. No product guard is changed.

The current owner provenance in
`third-party/System.Windows.Extensions/10.0.13/PROVENANCE.json` requires original
package/signature verification, full metadata/forwarder review, public behavior
replay, and closure/isolation validation for servicing. This audit supplies
only the explicitly described evidence below. The existing
`validation/SystemWindowsExtensionsActualV208` public product boundary harness
and `validation/XamlAmbientAccessActualV208` frozen replay remain necessary;
their original10 fixtures cannot silently be relabeled as reviewed11.

## Run

Use a fresh output directory for every run; receipt creation deliberately fails
if an identically named receipt already exists. Inputs are the extracted NuGet
cache packages; set `EXTENSIONS_AUDIT_PACKAGES` to override their parent path.

```powershell
dotnet build validation/Wpf11ExtensionsServicingAudit/Audit.csproj -c Release -m:1 --disable-build-servers
$env:EXTENSIONS_AUDIT_OUTPUT = 'C:/absolute/fresh/audit-output'
dotnet validation/Wpf11ExtensionsServicingAudit/bin/Release/net11.0/Audit.dll --results-directory "$env:EXTENSIONS_AUDIT_OUTPUT/tunit"
dotnet nuget verify "$env:USERPROFILE/.nuget/packages/system.windows.extensions/10.0.13/system.windows.extensions.10.0.13.nupkg" --all
dotnet nuget verify "$env:USERPROFILE/.nuget/packages/system.windows.extensions/11.0.0/system.windows.extensions.11.0.0.nupkg" --all
```

The project has its own SDK props/targets and no RPF project references. Its
build does not use or alter the shared production generator roots.

## Evidence and limits

- `metadata-*.json` retains exact original SHA256/identity/MVID, assembly and
  member attributes, TypeDefs including nested/nonpublic definitions, flags,
  base/interface handles, fields/constants, methods/parameters/defaults,
  properties/events/accessors, overrides, generic constraints, references, and
  exported-type forwarding metadata. It reads metadata only, never IL bodies.
  Signature blobs and tokens are assembly-local: these inventories are not a
  canonical signature equality proof. Full semantic metadata review remains.
- The forwarder test resolves the nested exported-type graph and verifies all
  seven Drawing destinations, original tokens/culture, and version10 versus
  version11 destinations. This establishes metadata shape; it does not execute
  Drawing.Common11 on any platform or establish its deployment closure.
- The replay invokes every declared public static XamlAccessLevel factory with
  15 combined valid/invalid inputs, retaining every public property or actual
  exception type/message/HResult/parameter/inner text. Original10 and original11
  observations must agree exactly. This is a bounded public replay, not the full
  frozen access-control/ambient writer behavior oracle.
- Each original owner is loaded directly into its own collectible ALC. Loaded
  path/MVID/context evidence and unchanged file hashes are retained. Calling
  `Unload` requests cleanup; this audit makes no garbage-collection or full RPF
  compatibility-host isolation claim.
- This test assembly alone produces an empty production coverage report. The
  Mtpunittestmcp coverage query accordingly finds no `Audit` project. No >=98%
  coverage or actual-product acceptance claim follows from this run.

## 11 November 2026 observations

Original11 `runtimes/win/lib/net11.0/System.Windows.Extensions.dll` has identity
`System.Windows.Extensions, Version=11.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51`
and SHA256 `F66A0BB1DDCBB0DA3DB411A64E1FCCB082277FCABB3A9B06F7DED82AE71DCF66`.
Both original packages passed `dotnet nuget verify --all` (Microsoft author and
NuGet repository signatures). These checks inspect the signed cached packages,
not a fresh network download. The original11 nuspec records dotnet/dotnet commit
`297acf930fb0f5c07fd4e51d78e521b4ad2e5d1f` and MIT licensing.

The inventories have 46 versus 43 TypeDefs and 179 methods each; the three removed
definitions are compiler inline-array helpers. There are seven exported types
each. The original11 assembly references core11 and Drawing.Common11. The
Windows original11 net10 asset is also different from original10 and is not a
substitute for preserving the net10 10.0.13 owner.

Final receipts are under untracked
`validation/local-results/extensions-servicing-20261111-2` and
`extensions-servicing-20261111-2-linux`: all three TUnit tests passed on each
host, with a clean Windows build (zero warnings or errors). Package signature
logs and provenance/hash receipts are in `extensions-servicing-20261111-1`.
Fedora's stable net11 launch initially failed because only
11.0.0-rc.3.26522.148 is installed. A subsequent explicit `dotnet exec
--fx-version 11.0.0-rc.3.26522.148` run passed the same three tests; that is preview
runtime evidence, not stable .NET 11 Linux acceptance. No macOS host was used.

The production target `RPFVerifyOfficialExtensionsInput` retains its 10.0.13
archive and DLL hash checks. The two owner projects now restore that reviewed
private build input through central package management; other projects retain
the central 11.0.0 version. This is not an Extensions 11 migration. A coordinated
switch remains incomplete until the remaining servicing and genuine product
and package closure evidence is produced.

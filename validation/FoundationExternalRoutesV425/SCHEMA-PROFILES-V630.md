# Closed pins schema contract V630

Current root validation: the [2026-10-17 evidence capsule](../../docs/validation/foundation-carrier-closure-2026-10-17/README.md) preserves real-engine schema acceptance for closed three/five/eight, 18 schema rejections, 53 package controls and the measured 222-failure closure HOLD. The source-repair history below describes the earlier preparation scope; its statements about unexecuted validation apply to that repair, not to the retained later root receipts.

Status: **HOLD for runtime, exact dependency closure, actual-carrier closure and migration claims.** This change reconciles `pins.schema.json` with current `Probe/Probe25.cs` and `Probe/ReviewedPackagesV522.cs`, including the separately implemented V632 repair enforcing trusted catalogue digests for legacy three. This two-file repair does not edit the C# gate or authorize a new profile. It does not execute or validate any input. Root validation and the separate V551 actual-carrier/runtime tools remain independent work.

Only this document and `pins.schema.json` are changed by this repair. No build, test, runtime probe, Git operation, network access or Python execution was performed. Node was used solely to construct the JSON source edit from the existing reviewed C# constants.

## Closed source catalogue

Package order is immaterial. Exactly one of these sets is accepted; each ID occurs exactly once:

| Profile | Required package IDs |
|---|---|
| Legacy three | System.IO.Packaging; System.Security.Permissions; System.Windows.Extensions |
| Reviewed five | Legacy three plus System.Drawing.Common; Microsoft.Win32.SystemEvents |
| Reviewed eight | Reviewed five plus System.Collections.Immutable; System.Formats.Nrbf; System.Reflection.Metadata |

Packaging and Permissions are package version `10.0.0`. All six remaining IDs are package version `10.0.13`. Each URL is exactly `https://api.nuget.org/v3-flatcontainer/{lowercase-id}/{version}/{lowercase-id}.{version}.nupkg`. Removing only the old three-item maximum would have admitted unsupported combinations: the schema instead encodes all three complete sets and their exact source-declared versions and URLs.

For all three profiles, every archive and nuspec SHA256 is a fixed constant copied from `ReviewedPackages`. The schema applies that trusted catalogue to every package of each complete profile. V632 separately removed the prior legacy-three fixed-digest exception in C# and added legacy-three archive/nuspec mutation controls. Physical bytes still require executable hashing. Legacy runtime paths still do not run `ValidateFivePackageAssets`, so legacy three does not acquire the five/eight archive-entry and nuspec-XML validation path merely by requiring the same trusted digest constants.

There is no caller-supplied profile name, trust digest, authorization switch or extensible package list. A fourth, sixth, seventh or ninth item, any unknown ID, any duplicate ID, or any other combination is rejected. Future profile support requires independently reviewed source/catalogue and gate changes; a self-authored manifest or renamed package cannot authorize itself.

## Complete physical selections

Every target retains its complete `Compiler` and `Runtime` image arrays. They have a lower bound, not an upper bound: selected BCL images and transitive dependencies remain explicit full image pins. Neither this repair nor the existing gate reduces the graph to the three route owners. Each pin requires `Path`, SHA256, full `Identity` (Name, four-part Version, Culture, Token), package ID/version and exact archive entry. Nonempty path declarations alone do not prove an absolute physical path or an existing file; `ReadPinned` enforces that at execution.

Every role requires exactly one Packaging, Permissions, Extensions and ObjectModel image. Five/eight additionally require every selected package's assets in both roles. Drawing.Common owns three images: System.Drawing.Common, System.Private.Windows.Core and System.Private.Windows.GdiPlus. Thus five selects seven package images, and eight selects ten, before the selected BCL images. The schema has no extra constraint that would eliminate additional dependency pins.

For net8/net9/net10, `PackageAssetTfm` equals the target TFM. Net11 explicitly reuses net10 assets. Every selected package image uses `lib/{asset-tfm}/{assembly-name}.dll`, except Extensions uses `runtimes/win/lib/{asset-tfm}/System.Windows.Extensions.dll`. Drawing's private images declare PackageId `System.Drawing.Common`. These rules apply to both roles; no new role-dependent version/entry catalogue has been invented.

In five/eight, the source's final image-declaration check allows only a known reviewed package ID with its corresponding assembly name (including Drawing's two private owners), or an empty package ID with empty package version and entry. The schema mirrors this check. For the required assets it also enforces the selected package version and entry. It does not strengthen that source check into a new arbitrary BCL allowlist or new profile-selection rule.

The executable five/eight path must still read the physical archive and standalone nuspec pins, locate exactly one `{PackageId}.nuspec` archive entry, check its digest and XML ID/version, and locate exactly one required DLL entry. It hashes the entry against the extracted image pin and opens the physical pinned image to compare measured full assembly identity. A schema validator cannot open an archive, prove the standalone bytes match a declared digest, measure an assembly, detect a duplicate physical owner, or resolve an AssemblyRef. `Open`, `AddExternalNode`, definition-owner validation and the complete selected-image dependency audit remain necessary. Schema success is declaration compatibility only.

## Concrete JSON examples

This package object is a concrete declaration accepted within any of the three complete package sets. The example paths are illustrative absolute paths, not evidence that files are present:

```json
{
  "Id": "System.IO.Packaging",
  "Version": "10.0.0",
  "SourceUrl": "https://api.nuget.org/v3-flatcontainer/system.io.packaging/10.0.0/system.io.packaging.10.0.0.nupkg",
  "Archive": {
    "Path": "/reviewed/system.io.packaging.10.0.0.nupkg",
    "Sha256": "3260910d35576dbcabd56a8b05f1938d4759f919a2b5e1b22c2e98bfef66b3e8"
  },
  "Nuspec": {
    "Path": "/reviewed/System.IO.Packaging.nuspec",
    "Sha256": "08edcc6542e3ec44e9ea81e39aa6c145e4de8f6057a2cb34e5951e6707af9315"
  }
}
```

These are exact ID projections of the only supported `Packages` arrays. They are explanatory projections, not replacement string-array manifest values; each actual array element must be a full package object as above:

```json
{
  "legacyThreeIds": ["System.IO.Packaging", "System.Security.Permissions", "System.Windows.Extensions"],
  "reviewedFiveIds": ["System.IO.Packaging", "System.Security.Permissions", "System.Windows.Extensions", "System.Drawing.Common", "Microsoft.Win32.SystemEvents"],
  "reviewedEightIds": ["System.IO.Packaging", "System.Security.Permissions", "System.Windows.Extensions", "System.Drawing.Common", "Microsoft.Win32.SystemEvents", "System.Collections.Immutable", "System.Formats.Nrbf", "System.Reflection.Metadata"]
}
```

A net11 private Drawing image declaration has this shape in **each** selected role. The all-zero SHA256 and identity below illustrate declaration fields only: they are deliberately not authenticated asset evidence and cannot support a physical PASS. The digest and full identity must be replaced by measured values from the reviewed entry and extracted file:

```json
{
  "Path": "/reviewed/net11/runtime/System.Private.Windows.Core.dll",
  "Sha256": "0000000000000000000000000000000000000000000000000000000000000000",
  "Identity": {
    "Name": "System.Private.Windows.Core",
    "Version": "10.0.0.0",
    "Culture": "",
    "Token": "b03f5f7f11d50a3a"
  },
  "PackageId": "System.Drawing.Common",
  "PackageVersion": "10.0.13",
  "Entry": "lib/net10.0/System.Private.Windows.Core.dll"
}
```

For that target, `Tfm` is `net11.0` and `PackageAssetTfm` is `net10.0`; Extensions' entry is `runtimes/win/lib/net10.0/System.Windows.Extensions.dll`. Compiler and Runtime remain separate arrays of full pins; copying this one object is not a complete target or a reviewed fixture.

## Negative cases for root validation

These are source-derived expected outcomes, not controls executed by this repair:

| Mutation of an otherwise complete declaration | Expected boundary |
|---|---|
| Append a ninth reviewed-looking package, or an unknown package | Schema rejects; source profile gate rejects before any count-based bypass |
| Duplicate Packaging while omitting another required ID | Schema and source reject the set |
| Any profile: change archive or nuspec digest to another syntactically valid SHA256 | Schema rejects fixed-catalogue mismatch; current source including V632 rejects reviewed digest mismatch |
| Change official URL, package version, or URL casing | Schema and source provenance checks reject |
| Drop Nrbf from eight, yielding seven | Schema and source reject; no seven-package profile |
| Drop a required image from only Runtime, or duplicate its Name there | Schema and source reject that role |
| Declare a private Drawing image under PackageId System.Private.Windows.Core | Five/eight schema and source reject incorrect package ownership |
| Use net11 archive entries or declare net11 PackageAssetTfm | Schema and source reject; current reviewed selection explicitly reuses net10 |
| Swap Extensions to a `lib/` entry | Schema and source reject the wrong entry |
| Keep declared hashes but alter archive, nuspec or extracted physical bytes | Schema cannot inspect bytes; executable digest/provenance checks reject |
| Keep declaration valid but alter measured full assembly identity | Schema cannot inspect bytes; `Open` rejects pin/physical identity mismatch |
| Add two physical assemblies with one simple name, or duplicate accessible definitions | Structural image declarations may pass schema; executable graph/definition-owner invariants reject |
| Omit a transitive BCL image or retain a same-name wrong-version owner | Declaration may pass schema; full selected dependency audit must fail exact closure |
| Add a self-authorizing profile field | Schema rejects additional top-level properties; no source profile authorization is created |

## Claims remain separate

V617 records 222 exact dependency failures in frozen V548 evidence: 176 AssemblyRef failures and 46 exported-route failures. A declaration repair cannot remove those failures. Net8/net9 runtime version conflicts and net11 net10-asset/native-v11 conflicts remain HOLD. All selected physical dependency images stay in scope; reachability, loader observations, roll-forward and the three direct-owner bindings cannot substitute for exact full-identity closure.

Actual-carrier PE checks and native runtime evidence belong to the separate V551 tools and receipts. This document does not rerun, modify, promote or replace them. It provides no runtime recursive-binding proof, no aggregate closure PASS and no migration receipt. The Stage B atomic 22-package migration and 54 owner diffs remain pending.

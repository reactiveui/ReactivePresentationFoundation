> Archived oracle receipt: paths below refer to the frozen `/dev/shm/rpf-namespace-oracle-feasibility` workspace. Reusable source is `validation/XamlNamespaces/Oracle`; Microsoft package/runtime bytes are excluded.

# NamespaceDeclaration public managed oracle result

The bounded oracle succeeded. Microsoft `System.Xaml` 10.0.13 accepts all nine pairs of namespace/prefix inputs drawn from `null`, empty string and ordinary string, and its public getters retain each supplied value. Neither null input throws, including `(null, null)`. Two separately constructed instances with identical values compare unequal; self equality succeeds, null/wrong-type equality fails, and repeated hash calls are stable. No fixed hash value or uniqueness is inferred.

This observes the official WindowsDesktop **managed** assembly on Linux CoreCLR 10.0.12, with ReadyToRun explicitly disabled. It does not certify native Windows execution, broader System.Xaml behavior, the namespace resolver's provider policy or TypeExtension semantics. No Microsoft implementation source, method bodies or private fields were inspected.

## Acquisition and isolation

Official package: `Microsoft.WindowsDesktop.App.Runtime.win-x64` 10.0.13, obtained over HTTPS from NuGet.org's exact flat-container catalog/package URLs. The package SHA256 is `af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2`. `dotnet nuget verify --all` returned actual 0 and Successfully verified package, with valid Microsoft author and NuGet repository/time signatures. Its eight NU3018/NU3028 warnings report unreachable CRLs and unknown revocation status. No verification flags were disabled; revocation verification is **not** claimed. Complete transport/signature output remains in `acquisition/`.

Only `runtimes/win-x64/lib/net10.0/System.Xaml.dll` was extracted. The immutable asset is 1,394,512 bytes, SHA256 `1c226a7f8139a5f1fd3160de173244e54d881a7bf41227060605ca27214a1908`, identity `System.Xaml, Version=10.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089`. PE headers report Amd64, ILLibrary/StrongNameSigned and a 196-byte managed-native header; assembly metadata has no ReferenceAssemblyAttribute. Extraction checks only ZIP/assembly metadata and headers, never implementation bodies. Package and extracted asset are read-only.

The independently built BCL-only probe has no RPF/System.Xaml compile references. Root reviewed source004 before the first official class execution. It permits the exact manifest asset in a dedicated nondefault AssemblyLoadContext and the installed core runtime/probe in the default context, rejecting RPF and unpinned desktop dependencies. All ten child reports validate official ownership, all observed loaded assembly paths/hashes/contexts and unchanged assets. No additional desktop assembly or native compatibility shim was needed.

## Reproduction

Working directory is this result's parent. Use the source004/build004 guard before running. The public API child command is:

```sh
timeout 10s env -u CORE_ROOT DOTNET_ReadyToRun=0 COMPlus_ReadyToRun=0 \
  dotnet exec --fx-version 10.0.12 \
  probe/bin/Release/net10.0/NamespaceOracle.dll probe \
  acquisition/managed-manifest.json CASE NS_KIND PREFIX_KIND NEW_REPORT
```

`NS_KIND` and `PREFIX_KIND` are `null`, `empty` or `value`; ordinary values are `urn:sample` and `sample`. Healthy uses case `healthy` with `value value`, then each of the nine combinations is a new process. Reports use CreateNew to prevent accidental evidence replacement. Retain each numeric exit/stdout/stderr. All ten exits are 0; every matrix case reaches `completed`, has no failure and returns the original values.

`observations.sha256` pins all 40 raw report/exit/output files. `records/matrix-summary.json` is a convenience projection; original per-case JSON remains authoritative. `probe-source004.sha256` pins source, project, three executable actor files and final strict build output/exit. `managed-extract001.sha256` pins the manifest/asset/extraction receipts. `final-files.sha256` binds the acquisition, guards and this result. Build001/002's CS8602 own-probe diagnostics and preimages remain preserved; build003 and final build004 both passed, with final build004 actual 0, zero warnings/errors in 2.21 seconds.

## Bounded follow-up proposal

The observed null policy removes the previously recorded constructor-admission blocker for an open immutable `NamespaceDeclaration` with canonical `(string ns, string prefix)` constructor/getters and no equality overrides or validation. A subsequent separately admitted section can freeze the genuine-reference/actual SDK missing-type fixture, implement that exact class plus its prerequisite-dependent `IXamlNamespaceResolver` interface, and replay these same public cases against RPF. Provider lookup/enumeration semantics belong to real user providers; adding the contract must not imply a framework parser/schema implementation. Product authoring has not started in this oracle section.

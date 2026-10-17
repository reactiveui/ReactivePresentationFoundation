# Closed reviewed package profiles

The probe accepts exactly legacy three (System.IO.Packaging, System.Security.Permissions, System.Windows.Extensions), reviewed five (those three plus System.Drawing.Common and Microsoft.Win32.SystemEvents), or reviewed eight (five plus System.Collections.Immutable, System.Formats.Nrbf and System.Reflection.Metadata). Packaging and Permissions use package version 10.0.0; the remaining packages use 10.0.13. Unknown, partial, duplicate and additional package declarations fail closed.

All three profiles require the fixed reviewed archive/nuspec SHA256 catalogue and official flat-container URLs. Legacy three retains its narrower validation path: catalogue digests do not confer the five/eight archive-entry and nuspec-XML checks. Five/eight authenticate nuspec identity/version and ZIP-owned DLL bytes for every required package image in all eight compiler/runtime roles before walking routes. Drawing.Common owns System.Private.Windows.Core and System.Private.Windows.GdiPlus. Net11 explicitly uses net10 assets; Extensions retains its reviewed Windows runtime asset.

Root has executed the current tools. The [2026-10-17 evidence capsule](../../../docs/validation/foundation-carrier-closure-2026-10-17/README.md) preserves the 53 package rejection controls, real-engine schema acceptance for all three profiles, 18 schema mutation rejections and V649 probe receipt. The 25 canonical routes pass, while all selected-image exact dependency checks retain 222 failures. Aggregate closure remains HOLD. The separate actual-carrier audit also retains 222 failures; neither receipt proves recursive runtime binding, migration or shipping readiness.

The canonical inventory remains exactly 25 routes. Dependencies add no routes. The V325 engine requires exact identities, owner uniqueness and exact dependency edges, without fallback or owner exceptions. Full compiler/runtime selections remain in scope. See the [schema contract](../SCHEMA-PROFILES-V630.md) for declaration rules and their physical-validation limits.

Root commands run from the parent V425 directory using fresh output paths. Keep analyzers and warnings enabled and retain logs, exit codes and receipts:

```bash
probe_dotnet=/workspace/toolchains/dotnet/dotnet
"$probe_dotnet" build Probe/Probe.csproj -c Release -warnaserror -bl:/tmp/foundation-profile-build.binlog
"$probe_dotnet" Probe/bin/Release/net10.0/RPF.Validation.FoundationExternalRoutesV425.dll controls /tmp/foundation-profile-controls.json
"$probe_dotnet" Probe/bin/Release/net10.0/RPF.Validation.FoundationExternalRoutesV425.dll package-controls /tmp/foundation-manifest-v514-inputs/reviewed-pins.json /tmp/foundation-profile-package-controls.json
"$probe_dotnet" Probe/bin/Release/net10.0/RPF.Validation.FoundationExternalRoutesV425.dll probe /tmp/foundation-manifest-v514-inputs/reviewed-pins.json /tmp/foundation-profile-routes.json
```

The example input path is a historical root-prepared five-package fixture, not a portable dependency supplied by this README. Use an authenticated complete fixture for the intended closed profile. A probe HOLD is expected while exact dependency failures remain; do not reinterpret route PASS as aggregate PASS.

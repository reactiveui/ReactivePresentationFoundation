# Source-only V473 manifest helper

The strict build previously stopped at the CA5350 diagnostic on the ECMA-335
SHA-1 public-key-token derivation in `Program.cs`. A single-expression pragma
now documents that protocol-mandated use. Rebuild and refresh the build evidence
before treating this source revision as compiled; no rebuild has been performed
for this update.

No build or execution was performed by the preparing worker. Root reviews
`framework-selection.json` before executing. Its exact directories come from the
V425 plan; directory contents are never bulk-added to a role. Only ObjectModel,
the three approved package entries and their transitive AssemblyRefs are selected.
The WindowsBase framework compatibility stub is explicitly excluded. Missing refs
and exact identity mismatches remain blockers in `observations.json`; selected
physical identities are never relabeled. In particular the v10 package edges under
net11 are expected to expose v10/v11 mismatches. Root's strict probe decides routes
and closure independently. No PASS or product compiler selection is claimed here.

From `/workspace/ReactivePresentationFoundation`, root can run:

```bash
/workspace/toolchains/dotnet/dotnet build validation/FoundationExternalRoutesV425/ManifestSourceV473/Manifest.csproj -c Release -o /tmp/foundation-manifest-v473-bin -bl:/tmp/foundation-manifest-v473-build.binlog
/workspace/toolchains/dotnet/dotnet /tmp/foundation-manifest-v473-bin/Manifest.dll /workspace/ReactivePresentationFoundation /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/WindowsBase.dll /workspace/ReactivePresentationFoundation/validation/FoundationStageBReadinessV403/remaining-25.tsv /tmp/foundation-manifest-v473-inputs /workspace/ReactivePresentationFoundation/validation/FoundationExternalRoutesV425/ManifestSourceV473/framework-selection.json
/workspace/toolchains/dotnet/dotnet /tmp/foundation-routes-v457-fixed/probe/RPF.Validation.FoundationExternalRoutesV425.dll probe /tmp/foundation-manifest-v473-inputs/reviewed-pins.json /tmp/foundation-routes-v473.json
```

The probe executable filename above follows V425 `Probe.csproj`; root verifies the
existing V457 output path before invocation. `probe` takes exactly manifest then
new report path; `inspect` takes new report path then explicit DLL paths. Manifest
generation requires a nonexistent output directory; failed partial directories
remain evidence and a retry needs a new directory. Archive/nuspec hashes and the
canonical/inventory hashes are checked before graph selection. The generated
per-TFM selection records freeze actual references and clearly label oracle mode.
`observations.json` retains paths, identities, SHA256, MVID and all AssemblyRefs.
Framework images have empty package fields because no actual framework archive
was independently authenticated; their exact reviewed pack/runtime directory
versions and physical identity are retained. These are toolchain inputs, not claims
of package archive provenance. Runtime loading and product acceptance remain out
of scope.

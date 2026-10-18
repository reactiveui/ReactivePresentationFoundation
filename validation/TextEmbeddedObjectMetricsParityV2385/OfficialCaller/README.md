# TextEmbeddedObjectMetrics official SDK caller

This preserves the unchanged v2362 source, genuine reference policy, host protocol, physical closure guard and controls driver used in final v2385/v2386 validation. Root compiled GenuineCaller against byte-pinned genuine WindowsDesktop 10.0.13 SDK references, froze TextEmbeddedObjectMetricsOfficialCallerV2362.dll, then dispatched that same DLL against the actual candidate cohort. The recorded dispatch passed exactly 38 checks; all 15 negative closure controls passed. Frozen outputs, manifests, receipts and binaries are retained separately. This publication performs no execution.

Contracts.cs contains exactly 38 explicit numbered Check calls; CallerHost independently pins literal ExpectedChecks = 38. Checks cover distinct finite getters, negative dimensions/baseline, default null reference, signed zeros, independent signed infinities, signed quiet NaN payloads, subnormals, finite extremes, baseline outside height, reference assignment/inherited object equality, derivation with finite/exceptional coordinates and bounded public class/constructor/parameter/property/getter shape. Constructor names are width, height and baseline. Equal coordinates retain reference equality. Full raw metadata comparison remains a separate root gate. The caller establishes no genuine Windows runtime behavior, formatter/layout/shaping integration or full platform parity.

Root-only reproduction requires the exact SDK in global.json and runtime 10.0.13. Set OFFICIAL_REFERENCE_DIR to the absolute genuine ref/net10.0 directory; OfficialReferences.props checks four byte-pinned WPF references and their resolved paths. Set ACTOR_MANIFEST to the absolute root-sealed eight-entry manifest and CANDIDATE_DIR to its coherent physical cohort. Use new private output locations. From this directory:

```bash
"$DOTNET" build GenuineCaller/GenuineCaller.csproj -c Release -p:OfficialReferenceDirectory="$OFFICIAL_REFERENCE_DIR"
# Freeze this DLL before candidate dispatch and retain its independent SHA256.
cp GenuineCaller/bin/Release/net10.0/TextEmbeddedObjectMetricsOfficialCallerV2362.dll "$FROZEN_CALLER_DLL"
sha256sum "$FROZEN_CALLER_DLL"
"$DOTNET" build CallerHost/CallerHost.csproj -c Release -p:ExpectedActorManifest="$ACTOR_MANIFEST"
"$DOTNET" CallerHost/bin/Release/net10.0/CallerHost.dll "$FROZEN_CALLER_DLL" "$CANDIDATE_DIR" "$OUTPUT_DIR/dispatch.json"
./run-closure-controls.sh "$DOTNET" "$PWD/CallerHost/bin/Release/net10.0/CallerHost.dll" "$CANDIDATE_DIR" "$OUTPUT_DIR/controls"
```

ExpectedActorManifest overrides the deliberately failing ROOT_WILL_SET_NEW_ACTOR placeholder. The host checks candidate manifest bytes against those external pins before isolated loading, verifies all eight disk/loaded assemblies, caller hash stability, contextual reflection dispatch and the returned count. Guard-only invocation is `CallerHost.dll --guard-only CANDIDATE_RUNTIME_DIRECTORY NEW_JSON`. The controls driver requires a nonexistent output directory, first validates the closure, then rejects eight missing-assembly cases and seven manifest/hash/path/truncation cases. Keep candidate, frozen caller and output paths separate, using restored uninstrumented assemblies.

The parent SOURCE-SHA256SUMS covers these files. Parent evidence retains compact canonical text, genuine metadata, MIT license and provenance once; redundant private Guidance is omitted. See ../evidence/PROVENANCE.txt and the repository LICENSE for attribution and licensing.

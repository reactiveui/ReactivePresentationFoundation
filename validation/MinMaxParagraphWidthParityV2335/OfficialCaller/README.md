# MinMaxParagraphWidth official SDK caller

This is the unchanged v2324 source, reference policy, host protocol, physical closure guard and controls driver used in final v2335 validation. The root workflow compiled GenuineCaller against byte-pinned genuine WindowsDesktop 10.0.13 reference assemblies, froze its DLL, then dispatched that same DLL against the actual candidate cohort. The recorded final dispatch passed exactly 32 checks, and all 15 negative closure controls passed. Frozen outputs, manifests, receipts and binaries are retained separately.

Contracts.cs has exactly 32 explicit numbered Check calls; CallerHost independently pins literal ExpectedChecks = 32. Public consumers use only default/implicit zero initialization because the canonical struct has no public constructor. Typed Equals uses the named parameter value; object Equals uses obj. Checks cover positive-zero getters, typed/IEquatable/object equality, null and wrong types, boxing/unboxing, operators, literal zero hashes, generic equality, dictionary replacement, set deduplication, array defaults and bounded public shape. Nondefault widths, signed-zero arrangements, NaN, infinities and unequal operands belong to the separate 24-case actual-candidate fixture using reflection to invoke the real internal constructor. These caller checks establish no genuine Windows runtime behavior, text formatter/layout/shaping integration or full platform parity; external raw metadata comparison is separate.

To reproduce, supply the exact SDK from global.json and runtime 10.0.13. Set OFFICIAL_REFERENCE_DIR to the absolute genuine ref/net10.0 directory. OfficialReferences.props verifies four byte-pinned WPF assemblies and their resolved paths. Set ACTOR_MANIFEST to the absolute root-sealed eight-entry manifest and CANDIDATE_DIR to the corresponding coherent physical cohort. Use new private output locations. From this directory:

```bash
"$DOTNET" build GenuineCaller/GenuineCaller.csproj -c Release -p:OfficialReferenceDirectory="$OFFICIAL_REFERENCE_DIR"
# Freeze this DLL before candidate dispatch and retain its independent SHA256.
cp GenuineCaller/bin/Release/net10.0/MinMaxParagraphWidthOfficialCallerV2324.dll "$FROZEN_CALLER_DLL"
sha256sum "$FROZEN_CALLER_DLL"
"$DOTNET" build CallerHost/CallerHost.csproj -c Release -p:ExpectedActorManifest="$ACTOR_MANIFEST"
"$DOTNET" CallerHost/bin/Release/net10.0/CallerHost.dll "$FROZEN_CALLER_DLL" "$CANDIDATE_DIR" "$OUTPUT_DIR/dispatch.json"
./run-closure-controls.sh "$DOTNET" "$PWD/CallerHost/bin/Release/net10.0/CallerHost.dll" "$CANDIDATE_DIR" "$OUTPUT_DIR/controls"
```

ExpectedActorManifest overrides the deliberately failing ROOT_WILL_SET_NEW_ACTOR placeholder. The host checks candidate manifest bytes against those embedded external pins before loading the isolated cohort. It verifies all eight disk and loaded assemblies, caller hash stability, contextual reflection dispatch and the returned count. Guard-only invocation is `CallerHost.dll --guard-only CANDIDATE_RUNTIME_DIRECTORY NEW_JSON`. The controls driver requires a nonexistent output directory, first checks a valid closure, then rejects eight missing-assembly cases and seven manifest/hash/path/truncation cases. Keep candidate, frozen caller and output locations separate; use restored uninstrumented assemblies.

The parent SOURCE-SHA256SUMS covers these files. The parent evidence directory retains canonical text, genuine runtime metadata, MIT licenses and provenance once; redundant private caller Guidance is omitted. See evidence/PROVENANCE.txt in the parent directory and the repository LICENSE for RPF source licensing.

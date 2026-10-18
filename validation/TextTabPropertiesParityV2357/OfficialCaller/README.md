# TextTabProperties official SDK caller

This is the unchanged source/configuration/protocol used by the root-executed official caller gate. GenuineCaller/Contracts.cs has exactly 40 explicit numbered Check calls; CallerHost independently pins ExpectedChecks to literal 40. GenuineCaller compiles against four byte-pinned genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 assemblies via OfficialReferences.props, without an RPF compile dependency. CallerHost independently checks the eight physical actor pins and dispatches the frozen caller in an isolated load context.

The recorded root caller returned 40/40 and all 15 copied negative closure controls passed. The frozen TextTabPropertiesOfficialCallerV2345.dll SHA256 was `04e428419e2d2f6a02fbef9e0b7a0d7082e47b4667e75edb664f3e54cfee9508`. The binary is excluded. See [../results/caller-result.json](../results/caller-result.json), [../results/caller](../results/caller/), [../results/closure-controls](../results/closure-controls/) and [../results/text-tab-v2359-closure-controls.log](../results/text-tab-v2359-closure-controls.log). Negative-control process aborts are the expected guard rejections; the driver records success after all 15 rejections and a positive guard run.

Checks cover all named alignments and getters, undefined enum values, signed integer extremes and values outside Unicode scalar ranges, signed zeros, subnormals, finite extremes, infinities and quiet NaN payload bits, absence of constructor validation, reference assignment/inherited object equality, and bounded class/constructor/parameter/getter/existing enum shape. Exact raw metadata comparison for both types is a separate root gate. These checks execute the candidate implementation; they do not execute genuine Windows runtime behavior.

For a new reproduction, supply the pinned SDK/runtime and genuine reference directory. From this directory:

```bash
"$DOTNET" build GenuineCaller/GenuineCaller.csproj -c Release -p:OfficialReferenceDirectory="$OFFICIAL_REFERENCE_DIR"
# Freeze the resulting caller outside its build tree; independently record its hash before dispatch.
"$DOTNET" build CallerHost/CallerHost.csproj -c Release -p:ExpectedActorManifest="$CANDIDATE_DIR/CANDIDATE-SHA256SUMS"
"$DOTNET" CallerHost/bin/Release/net10.0/CallerHost.dll "$FROZEN_CALLER_DLL" "$CANDIDATE_DIR" "$OUTPUT_DIR/caller.json"
bash run-closure-controls.sh "$DOTNET" "$PWD/CallerHost/bin/Release/net10.0/CallerHost.dll" "$CANDIDATE_DIR" "$OUTPUT_DIR/new-controls"
```

The candidate must be the restored uninstrumented coherent actor, with identities, dependencies, satellites and original hashes retained privately. Output paths must be new. The placeholder `ROOT_WILL_SET_NEW_ACTOR` requires an explicit external actor manifest at build time. The copied driver mutates private control copies only. Canonical source, licenses and both genuine metadata oracles are centralized under [../evidence](../evidence/); redundant private Guidance copies are omitted. No build, dispatch or driver execution occurred during publication.

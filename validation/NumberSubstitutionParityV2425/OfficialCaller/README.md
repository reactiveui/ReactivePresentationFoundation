# NumberSubstitution genuine SDK caller v2382

These source-only projects preserve the genuine caller and isolated host used for the root-selected v2425 cohort. Root's actual v2433 receipt records exactly 128 passing public checks and 15 passing negative closure controls. Frozen caller SHA256: `adea68263b4e4a7a033466685e6a382d0593139b0ac766f6e6c0e1a215e1ced5`. The frozen DLL, actor manifest and full runtime evidence belong to the separate archive. Publication performed no build or execution.

GenuineCaller/Contracts.cs contains exactly 128 explicit numbered Check calls; CallerHost independently pins ExpectedChecks to literal 128. These cover default/named construction, enum values and validation asymmetry, culture acceptance and virtual dispatch, equality/hash arithmetic, attached defaults/storage/null guards, actual public SetValue/ClearValue, attribute construction/equality/hash, typed getter metadata and bounded public/protected shape, oblivious nullability and assembly owners. The caller confirms public TargetType resolution against actual candidate DependencyObject. No internal constructor, cache, browsability algorithm or base UnionResults execution occurs here; the separate actual-DLL fixture covers those paths. Full raw metadata comparison and product coverage remain separate gates. No Microsoft runtime execution, Windows behavior, rendering, shaping or full parity claim follows from this caller.

OfficialReferences.props pins four genuine WindowsDesktop 10.0.13 SDK reference hashes. GenuineCaller has no RPF compile dependency. The isolated host verifies eight physical actors against a separately supplied root-sealed manifest, uses contextual reflection and independently checks the caller hash before/after dispatch. ClosureGuard.cs and run-closure-controls.sh retain the original protocol unchanged. ExpectedActorManifest defaults to ROOT_WILL_SET_NEW_ACTOR and must be explicitly supplied. Canonical excerpts, genuine metadata, licensing and provenance are centralized in [../evidence](../evidence/PROVENANCE.txt), outside compilation.

Root-only consumer reproduction, from this OfficialCaller directory in a private copy, with DOTNET selecting the pinned SDK executable and actual runtime 10.0.13:

```bash
"$DOTNET" build GenuineCaller/GenuineCaller.csproj -c Release -p:OfficialReferenceDirectory="$OFFICIAL_REFERENCE_DIR"
# Freeze NumberSubstitutionOfficialCallerV2382.dll in a new private location;
# independently record and verify its hash before dispatch.
"$DOTNET" build CallerHost/CallerHost.csproj -c Release -p:ExpectedActorManifest="$ACTOR_MANIFEST"
"$DOTNET" CallerHost/bin/Release/net10.0/CallerHost.dll "$FROZEN_CALLER_DLL" "$CANDIDATE_RUNTIME_DIR" "$NEW_JSON"
bash run-closure-controls.sh "$DOTNET" "$PWD/CallerHost/bin/Release/net10.0/CallerHost.dll" "$CANDIDATE_RUNTIME_DIR" "$NEW_CONTROLS_DIR"
```

OFFICIAL_REFERENCE_DIR must be an absolute genuine ref/net10.0 directory matching all pinned reference hashes. ACTOR_MANIFEST is the absolute root-sealed eight-entry manifest for the restored uninstrumented candidate runtime directory. NEW_JSON and NEW_CONTROLS_DIR must be new private paths. The standalone actor graph requires the canonical WindowsBase facade owning both attributes alongside RPF.WindowsBase; see the [parent README](../README.md). Preserve identities, hashes, loaded paths, dependency/satellite inventories and receipts separately. Recompiling source does not establish the archived frozen caller's hash or repeat metadata, coverage, product analyzer, package or Windows SDK consumer gates. Root recorded the genuine caller's final build at zero warnings/errors in 3.14 seconds; the v2428 host build reported zero warnings/errors in 2.30 seconds.

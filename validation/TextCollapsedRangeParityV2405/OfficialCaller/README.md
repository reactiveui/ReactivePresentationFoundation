# TextCollapsedRange genuine SDK caller v2370

These source-only projects preserve the genuine caller and isolated host used for the root-selected v2408 cohort. Root recorded exactly 12 passing public-shape/null-helper checks and 15 passing negative closure controls. Frozen caller SHA256: `e1123b21f9a9098246141e2de574ce0b1e4916645b20881f59f4894f87dbd1c6`. The frozen DLL, outputs, full runtime evidence and actor manifests belong to the separate archive, not this packet. Publication itself performed no build or execution.

GenuineCaller/Contracts.cs contains exactly 12 explicit numbered Check calls; CallerHost independently pins ExpectedChecks to literal 12. Eleven checks bound public type identity and flags, object base, attributes/interfaces, absence of public constructors, the exact three getter-only properties and types, modifiers/index shape, getter flags/signatures, return metadata/nullability, and absence of public fields/events/nested types. Full raw metadata comparison remains a separate root gate.

The remaining check passes a default nullable reference through an independently typed helper. Its non-null path compiles calls to all three genuine public getters with explicit int/int/double result types; only its null path executes. This supplies getter signature compilation evidence, not populated SDK getter dispatch. The sealed class exposes no public constructor or accessible public producer. The genuine caller uses no nonpublic reflection, uninitialized allocation or invented public API. The separate actual-DLL fixture invokes the internal constructor by reflection and tests populated getters and inherited identity behavior. No Windows runtime behavior, line collapsing/layout/shaping integration or full parity claim follows from this caller.

OfficialReferences.props pins four genuine WindowsDesktop 10.0.13 WPF SDK reference hashes. GenuineCaller has no RPF compile dependency. The host verifies eight actual physical actors against an externally supplied root-sealed manifest before dispatch, uses isolated loading and EnterContextualReflection, and verifies the caller hash before/after dispatch. ClosureGuard.cs and run-closure-controls.sh are unchanged source copies from v2370. Canonical excerpt, complete genuine public/protected metadata, licensing and provenance are centralized in [../evidence](../evidence/PROVENANCE.txt); they are not compile inputs. The internal constructor is pinned-source evidence rather than public/protected metadata evidence.

Root-only reproduction, from this OfficialCaller directory in a private copy of the packet, with the pinned SDK executable DOTNET and actual runtime 10.0.13:

```bash
"$DOTNET" build GenuineCaller/GenuineCaller.csproj -c Release -p:OfficialReferenceDirectory="$OFFICIAL_REFERENCE_DIR"
# Freeze the resulting TextCollapsedRangeOfficialCallerV2370.dll in a new private location;
# independently record and verify its hash before dispatch.
"$DOTNET" build CallerHost/CallerHost.csproj -c Release -p:ExpectedActorManifest="$ACTOR_MANIFEST"
"$DOTNET" CallerHost/bin/Release/net10.0/CallerHost.dll "$FROZEN_CALLER_DLL" "$CANDIDATE_RUNTIME_DIR" "$NEW_JSON"
bash run-closure-controls.sh "$DOTNET" "$PWD/CallerHost/bin/Release/net10.0/CallerHost.dll" "$CANDIDATE_RUNTIME_DIR" "$NEW_CONTROLS_DIR"
```

OFFICIAL_REFERENCE_DIR must contain the exact genuine ref/net10.0 reference files; ACTOR_MANIFEST is the absolute root-sealed eight-entry manifest for the restored uninstrumented candidate runtime directory. NEW_JSON and NEW_CONTROLS_DIR must be new private paths. Preserve hashes, identities, loaded paths, dependency/satellite inventories and receipts separately. Recompiling the preserved source does not itself establish the archived frozen caller's identity or repeat the separate metadata, coverage and product analyzer gates. Root recorded genuine/host build times of 2.37/2.45 seconds, respectively, with zero warnings/errors.

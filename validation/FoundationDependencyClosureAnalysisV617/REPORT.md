# Foundation external routes: dependency closure analysis V617

This is read-only analysis of existing source and retained JSON evidence, plus this new document. No existing file was edited; no build, test, runtime probe, Git operation, network access, or Python execution was performed. Root reports that all eight actual carrier builds, all 25 PE routes in each role, and all eight native-runtime consumer runs with 23 public routes and three exact selected direct-owner bindings pass. Those results are accepted as supplied context, not independently rerun here.

**The frozen graph still fails exact dependency closure. Four roles have zero recorded failures; four do not. There is no legitimate pruning or identity-normalization fix for the remaining graph.** A new proof implementation can report those facts against actual carriers, but cannot manufacture compatible dependency bytes.

## Evidence and scope

- `/tmp/foundation-routes-v548.json`: SHA256 `739e0357c4789fb4e1485bf4a4f82c7516e2dd8ae7d1d57411e952b4fdcb39c5`; `Routes25Pass=true`, `ExactDependencyClosurePass=false`, `Pass=false`, `MigrationReceipt=false`, no route failures, 222 dependency failures.
- `/tmp/foundation-manifest-v546-inputs/reviewed-pins.json` and `validation/FoundationRealCarrierV551/reviewed-pins.input.json` have identical SHA256 `2992231a012e050b420c185062dd334375c3f19f0ab27a52d1332e14d110888f`.
- `FoundationExternalRoutesV425/Probe/Probe25.cs` checks every selected dependency image's AssemblyRefs and every exported route. Its observed source is the canonical oracle in these pins; it does not check every AssemblyRef of an actual V551 carrier. Consequently zero recorded failures means the selected dependency graph closes under this metadata check, not that a new actual-carrier closure receipt has already been produced.
- `FoundationRealCarrierV551/Reader/Program.cs` and `Consumer/RuntimeProbe.cs` still explicitly emit `ExactDependencyClosurePass=false`. The reader's declared-route PASS and consumer's `ExactSelectedTargetBindingPass` are independent, narrower facts.

The old V551 prose citing 176 failures accounts for the AssemblyRef failures only. V548 contains **176 AssemblyRef failures plus 46 exported-route failures = 222**. Its full total must not be reported as 176.

## Exact role results

Counts below are recomputed from V548's retained `FrameworkRoles[].Dependencies` and `DependencyFailures`, not from a new probe run.

| Role | Selected images | AssemblyRef edges | Failed AssemblyRefs | Failed exported routes | Total failures |
|---|---:|---:|---:|---:|---:|
| net8.0/compiler | 53 | 207 | 0 | 0 | 0 |
| net8.0/runtime | 75 | 446 | 2 | 0 | 2 |
| net9.0/compiler | 54 | 207 | 0 | 0 | 0 |
| net9.0/runtime | 75 | 456 | 2 | 0 | 2 |
| net10.0/compiler | 54 | 207 | 0 | 0 | 0 |
| net10.0/runtime | 75 | 460 | 0 | 0 | 0 |
| net11.0/compiler | 55 | 210 | 85 | 23 | 108 |
| net11.0/runtime | 75 | 458 | 87 | 23 | 110 |
| Total | | | 176 | 46 | 222 |

### net8 and net9 runtime: conflicting requirements for the same physical owner

The native `System.Reflection.Emit`, version 8.0.0.0 or 9.0.0.0 respectively, requests `System.Reflection.Metadata` and `System.Collections.Immutable` at that same framework version, token `b03f5f7f11d50a3a`, neutral culture. The selected NuGet assets for both names have identity version 10.0.0.0. Thus these are present-name/wrong-identity failures, not absent package names.

The selected `System.Private.Windows.Core` and `System.Formats.Nrbf` request Metadata and Immutable at 10.0.0.0; Metadata itself also requests Immutable 10.0.0.0. Simply choosing the native 8/9 images instead moves the failures to those package edges. Adding both versions conflicts with the existing unique-simple-name and unique-accessible-definition invariants and does not establish a single default-ALC binding for both exact identities.

`System.Reflection.Emit` is required by the actual selected dependency graph. One exact chain in net8 runtime is:

`System.IO.Packaging 10 -> System.Xml.ReaderWriter 8 -> System.Private.Xml 8 -> System.Reflection.Emit 8 -> Metadata/Immutable 8 [missing exact images]`.

`System.Linq.Expressions` also references Emit. Compiler reference images do not expose the runtime Emit edges, explaining the clean compiler roles without excusing runtime failures. A hypothetical newer Emit image is not a demonstrated fix: its own identity must first satisfy existing incoming Emit 8/9 references, then every outgoing edge must close. No matching replacement has been authenticated in this task.

### net11: net10-targeted packages against the native v11 framework

All ten selected package-owned images use net10 assets; these produce 85 references to missing exact v10 BCL identities in each role. Runtime adds the two reverse-direction conflicts from `System.Reflection.Emit 11` to Metadata/Immutable 11, while the selected package owners are version 10.

| Source image | Failed v10 BCL AssemblyRefs per net11 role |
|---|---:|
| Microsoft.Win32.SystemEvents | 3 |
| System.Collections.Immutable | 6 |
| System.Drawing.Common | 15 |
| System.Formats.Nrbf | 7 |
| System.IO.Packaging | 7 |
| System.Private.Windows.Core | 15 |
| System.Private.Windows.GdiPlus | 4 |
| System.Reflection.Metadata | 8 |
| System.Security.Permissions | 11 |
| System.Windows.Extensions | 9 |
| Total | 85 |

These 85 edges request 29 distinct v10 BCL identities: Microsoft.Win32.Primitives; System.Collections, Collections.Concurrent, Collections.NonGeneric, Collections.Specialized; System.ComponentModel, ComponentModel.Annotations, ComponentModel.EventBasedAsync, ComponentModel.Primitives, ComponentModel.TypeConverter; System.Data.Common; System.Drawing.Primitives; System.IO.Compression, IO.MemoryMappedFiles; System.Linq; System.Memory; System.Net.Requests; System.Numerics.Vectors; System.ObjectModel; System.Runtime, Runtime.InteropServices; System.Security.AccessControl, Security.Cryptography; System.Text.Encoding.Extensions, Text.Json, Text.RegularExpressions; System.Threading, Threading.Thread; System.Xml.ReaderWriter. The exact culture/token tuples remain in V548.

The additional 23 exported-route failures in each net11 role are ten Drawing routes to `System.Drawing.Primitives 10`, eleven security routes to `System.Runtime 10`, and two security routes to `System.Security.AccessControl 10`. These are distinct route checks, not 23 additional missing assemblies. Replacing the v11 BCL with v10 images would change the native net11 selection and violate the reviewed framework constraint; adding both does not solve physical owner ambiguity.

## Reachability and legitimate proof roots

Using the three direct canonical owners (Packaging, Permissions, Extensions) as roots, a fixed-point traversal of V548's recorded AssemblyRef names reaches **every selected image in every role**. This name traversal diagnoses selection ancestry only; it is not exact closure evidence. The generator did not glob all BCL files: `DependencyClosureV499/Program.cs:BuildRole` seeds the three route owners, every explicitly selected supplemental image, and ObjectModel, then follows references within the reviewed framework directory.

A separate fixed-point traversal restricted to `ExactImagePresent=true`, matching the complete identity objects, reaches all 53/75 net8, 54/75 net9, and 54/75 net10 selected images from the same three roots. Therefore the net8/net9 Emit conflicts survive even the narrower exact reachable graph. None is an unused BCL input that may safely be removed.

For net11, exact-only traversal reaches 13 compiler and 16 runtime selected images and still encounters all 85 package-to-v10 failures. The remaining 42 compiler / 59 runtime selections are behind broken identity boundaries. Calling them irrelevant would confuse a failed dependency resolution with an unused input. The runtime Emit pair is downstream of those broken boundaries; it is still part of the declared selected graph and must remain in the all-selected audit.

The current strict V425 claim covers **all pinned dependency images**, so every selected BCL and package image is in its proof scope, effectively an audit root. Preserve that scope. A separately named carrier-root reachability report may help diagnosis but cannot silently redefine the existing gate. Do not shrink the proof to three direct owners, the types exercised by reflection, the loader's observed subset, public exports only, or only package-owned edges. AssemblyRef cycles use a visited set; exported-type cycles remain errors.

## Concrete next source implementation

The next safe source patch is an actual-carrier closure reader plus a reviewed profile mechanism. It should produce useful role-specific evidence immediately while leaving incompatible profiles HOLD. This is a proposal only; none of the changes below was applied here.

1. Add typed dependency evidence to the V551 reader's metadata layer. Reuse the existing raw AssemblyRef capture in `Reader/Image.cs`, preserving row, flags, key/token bytes and hash evidence. Read the actual carrier and every selected role image from verified physical bytes; bind path, SHA256, MVID and full identity. Validate pin identity as well as hash for every dependency, not just the three route owners. Include the carrier's own AssemblyRefs in the new proof.
2. Build a unique physical-owner graph without changing `AddExternalNode`'s uniqueness rules. Audit every selected image and the actual carrier; resolve each complete AssemblyRef identity and every exported route recursively. Record source and destination pins, failure kind, originating root and a witness path; retain explicit per-role totals, reachability, and mismatched selected identities. Finish by rehashing all inputs. Missing, mismatched, ambiguous, malformed, cyclic-export or changed-input evidence must fail closed. Do not initialize unprocessed roles to PASS.
3. Emit separate gates for declared 25 routes, exact selected dependency metadata, actual-carrier-plus-dependency metadata, archive provenance, runtime reflection and three direct-owner binding observations. Runtime recursive binding remains unproved unless its own required physical-edge evidence exists. Join carrier build, reader and consumer receipts by framework, carrier build role, carrier SHA256/MVID and reviewed-pin digest; Compiler and Runtime carrier builds both execute against the TFM's Runtime set. An observed BCL roll-forward never changes declared exact identity evidence.
4. Replace package-count control flow with an explicit, versioned, reviewed profile catalogue. `ReviewedPackagesV522.cs` accepts only exactly 3/5/8 packages; `Probe25.cs` calls archive/asset validation only for 5 or 8; `ReviewedPackageControlsV522.cs` also keys behavior to those counts. A ninth package must never bypass provenance validation. Keep legacy profiles reproducible, and validate every package of every new profile unconditionally. A profile must have an independently reviewed catalogue digest or fixed trusted source entry; a caller's self-authored manifest is not its own authorization.
5. Represent exact asset selections per package, framework and Compiler/Runtime role, including package ID/version, official URL, archive/nuspec digests, exact archive entry, extracted digest and measured identity. Preserve multi-assembly Drawing ownership. Permit explicitly reviewed differing versions/entries by role through catalogue keys; do not infer one common `lib/{tfm}` path for arbitrary packages. Any change to net11's present net10 asset reuse requires a newly reviewed profile. Candidate packages stay outside the selected graph until authenticated and deliberately selected.
6. Update the new profile schema, checks and negative controls together. The current `pins.schema.json` still permits only exactly three packages and only the original IDs, so it is already stale for the successful eight-package provenance path. A future schema must describe the actual supported profiles and per-role selections; removing only `maxItems` is insufficient. Preserve unknown-package, duplicate-owner, wrong-byte, wrong-entry, wrong-role, missing-transitive-dependency and exact-version-conflict rejection. Add controls showing that an extra reviewed package cannot skip archive validation or convert a conflict to PASS.

The manifest builder's simple-name-first package precedence currently records mismatches correctly, but its next iteration should report conflicting incoming full-identity requirements before choosing a candidate. Distinguish available candidates from selected owners. The solver or explicit selector must produce one physical selection satisfying all incoming exact identities, or an explicit unsatisfied constraint set. Do not add a name-only fallback or admit a second version to suppress a failure.

## What can actually change the graph

Package-profile extensibility is necessary infrastructure, not evidence that nine or more packages close the graph. With these frozen package bytes, native runtime bytes and unique physical owners, the net8/net9 runtime and net11 exact requirements are inconsistent. More verifier code cannot reconcile those identities.

For net8/net9, a legitimate candidate review must find authenticated assets whose package dependency edges agree with the native Metadata/Immutable identity requirements, while retaining the three canonical destination identities and required type definitions. That can require coordinated revisions of Drawing.Common's private Windows assemblies, Nrbf, Metadata and Immutable rather than merely adding a package. Every changed candidate must be re-walked through its complete transitive graph. The existence of such compatible official assets has not been established.

For net11, packages/assets must request the actual v11 BCL identities throughout while retaining the canonical v10 destination identities for Packaging, Permissions and Extensions. A package labelled version 11 may change those destination assembly identities and thus break the original 25-route contract; a package labelled version 10 can still contain different TFM builds. Only measured metadata decides. A signed package cannot be locally rewritten or rebuilt and still be called the same reviewed official asset. No matching net11 profile is established here. Keep HOLD if upstream-compatible bytes cannot be obtained.

After a candidate profile exists, root can run its strict builds, provenance controls, all eight role walks, actual-carrier PE checks and native default-ALC consumers, retaining every failure and the original V548 evidence. Four presently clean metadata roles can be reported as such; they do not permit an eight-role aggregate PASS.

## Product boundary

The actual WindowsBase Stage B atomic 22-package migration remains pending, as do the 54 owner diffs. This analysis does not move source, change shipping ownership, promote the oracle or standalone carrier, complete package restore/publish closure, or assert a migration receipt. The unique Extensions ownership migration, portable Permissions dependency, Drawing/SystemEvents/transitive assets, exact package manifests and payloads must be handled together in the authorized product patch. Even a future passing diagnostic closure is prerequisite evidence, not proof that that product migration has shipped.

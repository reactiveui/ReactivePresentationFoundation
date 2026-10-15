# WPF extensibility declaration audit

This BCL-only tool reads public and protected PE declarations. It compares existing RPF class names with a pinned Microsoft Windows Desktop reference set. It never reads method bodies, loads an inspected assembly for execution, or establishes runtime behavior. AssemblyName.GetAssemblyName reads assembly identity metadata only.

The initial audit used main `b85db399b36ab25a2e4d3c572b6d93bcbcd8663b`, fourteen pinned RPF producer assemblies, and all fifty signed Microsoft.WindowsDesktop.App.Ref 10.0.13 assemblies. The six core/facade families came from the previously coherent final-005 closure; additional producer assemblies were pinned existing own-project outputs, not a new full rebuild. Products and tracked source were frozen before changes. Assembly lists, file hashes, public key tokens, versions, and paths are recorded. A public key token is an identity observation, not a signature or package-trust verification.

## Run

Use the repository's SDK from global.json on Windows or Linux. Activate the environment's existing SDK setup where needed; this cloud workspace uses `/workspace/setup/activate.sh`. Supply one assembly path per line in each input list. Select physical own-project outputs once per assembly, rather than their many copy-local duplicates; include the WindowsBase facade. Keep published input hashes and the corresponding source/producer receipts alongside the lists.

```sh
dotnet build tools/WpfExtensibilityAudit/WpfExtensibilityAudit.csproj -c Release --disable-build-servers -m:1 -p:UseSharedCompilation=false -warnaserror
dotnet run --no-build -c Release --project tools/WpfExtensibilityAudit/WpfExtensibilityAudit.csproj -- candidate-paths.txt reference-paths.txt NEW-report-directory
```

The output directory must not exist. Local empty Directory.Build.props/targets isolate this metadata utility; product build and analyzer policy are unchanged. The tool requires reference inputs to carry public keys. Use the actual official reference package and verify its pinned hashes; it does not download references or authenticate a package on your behalf.

## Reports and scope

`candidate-classes.jsonl` and `reference-intersection-classes.jsonl` retain class flags, visibility, physical owner, base type, declared interfaces, type generic constraints, and accessible constructors/methods. Method records retain calling convention, return/parameter types including byref and custom modifiers, virtual/final/newslot/abstract/static/accessibility, parameter names/attributes/default-constant blobs, and generic parameter flags/constraints. Accessor methods are included. Interface implementations marked virtual+final+newslot are explicitly non-overridable; a Virtual bit alone is not evidence of an overridable hook.

`restrictive-sealing.json` lists RPF sealed classes with an unsealed WPF counterpart, including an accidentally static RPF counterpart. It records accessible constructor lists so an unsealed class with no public/protected constructor is not falsely described as externally constructible. Static WPF classes, structs, enums, delegates, and interfaces are not ordinary subclass candidates. Externally accessible nested classes are included; inaccessible nested classes are excluded. Making a class unsealed does not repair its constructors, base type, abstractness, virtual slots, or behavior.

`matched-classes.jsonl` reports structure differences. `member-contract-mismatches.jsonl` compares matching declared signatures. `missing-declarations.jsonl` and its protected-hook subset distinguish absent declarations from methods available through a resolved RPF base. An inherited equivalent member is informational and does not produce a missing-member finding. Generic bases and bases outside the supplied RPF declarations are explicitly unresolved, rather than asserted missing; these uncertainties are separately fingerprinted gate debt. Declared interface lists are compared as declaration shape, not as a computed transitive interface implementation closure. Interface method bodies and general MethodImpl mappings are outside this gate. A narrow public IDisposable explicit mapping projection records only interface declarations and implementation method headers, without reading IL; it is informational.

`rpf-only-classes.jsonl` separates class names absent from the reference set. `candidate-only-member-declarations.jsonl` separately retains additional candidate declarations, without assuming they are extensions when a reference base may supply them. Candidate and reference forwarder reports retain facade exports, destination assemblies, physical definitions selected by full name, and ambiguities. Normalization joins by full type name rather than incorrectly requiring RPF's assembly facade spelling to equal Microsoft's physical assembly spelling. Owner differences remain visible; this is not proof of binary owner parity. Definitions outside the audited class kind (for example forwarded structs) are labelled outside the class audit.

This is an extensibility gate, not a complete API inventory. Field/property/event custom attributes, nullable annotations, complete type-kind migrations, private/protected-private members, interface definitions and explicit private implementations, generic-base substitution, and behavior are outside it. Parameters' in/out/optional flags, names, constant blobs, and generic constraints **are** compared. Method and type signatures preserve relevant custom modifiers. Missing APIs are reported for every newly matched class, not silently skipped because it was absent from an older baseline.

## Regression gate

After reviewing fixes, retain the final report's `gate-baseline.json` as the exact remaining declaration debt. Do not substitute the initial defective baseline. Run the same command with that baseline as a fourth argument:

```sh
dotnet run --no-build -c Release --project tools/WpfExtensibilityAudit/WpfExtensibilityAudit.csproj -- candidate-paths.txt reference-paths.txt NEW-gate-directory final-gate-baseline.json
```

Exit 0 requires zero restrictive sealing, no new or changed contract findings, no loss of a previously matched class, and the same reference hashes. Every debt identity includes a SHA256 fingerprint of the candidate/reference contract detail; changing an already-wrong slot does not reuse an accepted name-only identifier. Fixes may remove debt. A newly matched class is fully compared, so introducing a class while omitting its accessible reference hooks creates new findings. Missing declared overrides that are actually inherited do not count as missing hooks.

The gate cannot accept erroneous sealing even when a supplied baseline contains that exact finding. Validate the gate with separately authored candidate fixtures against the unchanged actual Microsoft reference assemblies:

```sh
dotnet run -c Release --project tools/WpfExtensibilityAudit/tests/Harness.csproj -- tools/WpfExtensibilityAudit/bin/Release/net11.0/WpfExtensibilityAudit.dll reference-paths.txt NEW-gate-tests-directory
```

Run from the repository root, or provide the fixture-source directory as the optional fourth argument. The C# harness compiles only independent tiny candidate assemblies. It uses argument lists without a shell, caps child managed heaps at 512 MiB, and bounds builds at 120 seconds and audit calls at 20 seconds, with process-tree termination and bounded reap/stream collection. It verifies unchanged known debt passes; baselined sealed and static restrictions fail; a changed known-wrong OnGettingValue contract fails; removing a matched type fails; introducing a matched Control while omitting its hooks fails; and ref/out attribute changes fail. An equivalent hook inherited from an available candidate base is verified not to create a missing-hook finding. No Microsoft or RPF product bytes are edited.

# ColorConverter genuine-reference caller

The recorded root build compiles 49 literal checks against exactly four byte-pinned Microsoft.WindowsDesktop.App.Ref 10.0.13 assemblies, with no RPF compilation references. The frozen consumer SHA-256 is f15941abea049cc80bcf81b9f6f47ad7d63d1252aae49ae47b1f6c868d4ab0b1. Replay against the final /tmp/recovery-v2263-actor passes all 49 checks; all 15 copied closure controls reject their intended faults. The dated converter dossier retains the actual v2266 receipts. This relocated source-only layout has not itself been compiled or executed.

Checks cover canonical named parameters, concrete and base overload dispatch, static-null versus instance-null behavior, fixed culture-dependent strings, FromArgb descriptors and byte reconstruction, TypeDescriptor discovery, and invariant conversion through the existing ValueSerializer adapter. No public ColorValueSerializer type is introduced. This is official-reference compilation followed by RPF execution, not Microsoft Windows WPF execution.

## Reproduction

Use the parent fixture's pinned SDK and runtime. Supply absolute paths to genuine WindowsDesktop reference assemblies and a fresh sealed candidate. Compile GenuineCaller first with OfficialReferenceDirectory set to the genuine ref/net10.0 directory. Retain the resolved-reference list and strict build log, then freeze and hash ColorConverterOfficialCallerV2243.dll before candidate execution.

Build CallerHost with ExpectedActorManifest set to the new actor's CANDIDATE-SHA256SUMS. Its host requires all eight physical assemblies and byte-identical manifest pins. Invoke the host with three arguments: frozen consumer path, candidate directory, and a new JSON output path. Retain bounded receipts, actor/caller hashes and the full replay result.

CallerHost enters context.EnterContextualReflection() around reflected consumer invocation. This lets TypeDescriptor resolve assembly-qualified converter names inside the isolated actor. Omitting that scope caused the retained v2257 host failure; the corrected host passes the same unchanged 49-check consumer with every serializer assertion enabled.

Run run-closure-controls.sh with the exact dotnet host, built host DLL, candidate directory and a new private output directory. Require each rejection's intended reason; a nonzero exit alone is insufficient. The separate CompilerNegatives directory supplies the three genuine compiler-negative consumers, with observed CS1739/CS0176 results. Scope remains ordinary-color conversion; ICC, rendering and whole Color/WPF parity are not established.

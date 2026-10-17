READY FOR ROOT BUILD AND EXECUTION; HOLD ACCEPTANCE UNTIL ACTUAL EVIDENCE PASSES.

Root owns actual product/focused builds, actual metadata acceptance, execution, analyzer checks and coverage. This repair changes only ReadyV197 and this handoff. The promoted product source is src/RPF.System.Xaml/XamlDuplicateMemberException.cs. Original Oracle/EvidenceTool sources, frozen V196 DLL/PDB and the genuine 45-case corpus remain unchanged. Prior canonical-reference focused builds are preparation evidence only. Gate metadata/compare/controls remain reflection preflight, not the required raw three-section strong metadata gate; root's separate strong engine governs final metadata acceptance.

The normative public/protected surface is the Windows Desktop 10.0.13 reference contract: public unsealed XamlDuplicateMemberException : XamlException, four public constructors (), (string message), (string message, Exception innerException), (XamlMember member, XamlType type), protected (SerializationInfo info, StreamingContext context), public read/write DuplicateMember and ParentType, and public override GetObjectData. The reference governs Serializable, Obsolete, nullable and accessor attribute metadata; genuine runtime differences retained in V196 are historical evidence, not product exemptions. Serialization tests use SerializationInfo/StreamingContext, never BinaryFormatter or payload deserialization.

Frozen canonical caller: XamlDuplicateMemberParity.CanonicalV196.dll SHA256 702572e2560fa8865dd3e08892955221af6c4d30853974a5634a4db15ef76a94, MVID a3cb0d99-ba4c-4f65-b607-2f5be982f2cf; PDB SHA256 74d1cf0f03c310541ea439c7da4152cffb17ac891a7c92491f485c77d1d43f7f. genuine.json SHA256 058687be657b2db5b4561941c549ef1fc77e7d855c497ae15eb328e91e73f3ec. Original frozen-caller-identity.json SHA256 75947b9a7c5e3ddd994b58b7ce5a6800bd5a5f62622168a0ddacf846d5f2e576. ReadyV197 verifies every original source/build pin from that identity. The frozen caller is never rebuilt.

FocusedTests requires explicit CandidateDir and FixtureDir. All recursive actor DLLs and the unchanged caller are private references; Gate verifies every actor DLL/caller runtime asset in FocusedV197.deps.json. MSBuild copies the complete actor tree and frozen fixture files into the independent focused build output. Copy actor into the fresh runner first, then copy the complete focused build output; do not overwrite actor DLLs after build to manufacture runtime binding.

The single [NotInParallel] test invokes the authored fixture's nonpublic static Collect(string) once. Collect retains the unchanged typed public XAML calls for all 45 cases; its private visibility is a fixture implementation detail. Genuine-only Microsoft hash checks are isolated in Genuine, which is not invoked. The harness requires 45 unique unchanged IDs and every complete Row, Schema, invariant Culture and NativeBlocks value to match genuine.json exactly.

Gate launch takes ACTOR RUNNER CALLER HARNESS PRODUCT PREFIX. The first three directories must be mutually independent, nonnested trees and independent of HARNESS. HARNESS is ReadyV197; PRODUCT is the repository root. PREFIX and results must be external to all guarded trees. Results must be a fresh absolute directory; coverage output must be a plain filename there. Only --coverage, --coverage-output-format cobertura, --coverage-output FILENAME and --results-directory ABSOLUTE are accepted. Filter/settings/list/exclusion/custom output arguments are rejected, including plain runs; supply an external results directory for every run.

Before launch, Gate pairs actual System.Xaml, frozen caller and focused executable DLL/PDB CodeView GUID/stamp/age and SHA256 PDB source documents. Separate source-proof receipts identify actual XamlDuplicateMemberException.cs, unchanged caller Cases.cs/Program.cs and current focused Contracts.cs/Guard.cs. Gate compares complete immutable actor/fixture/focused-copy bytes, SHA256 and managed MVID before collection. The manifest inventories every recursive actor/runner/fixture file, the complete immutable focused build output, every ReadyV197 source/build file, actual exception source/project, original frozen source/build pins and applicable repository build inputs. Additions and removals are rejected as well as changed bytes.

During collection, the harness compares immutable source/build inventories and SHA256, immutable manifest SHA256 and loaded runner path/MVID. It never hashes instrumented runner DLL/PDB bytes. After collector restoration, the independent launcher requires complete recursive inventories, manifest, source files, source/copy bytes, SHA256 and MVID to match. The launcher enforces a 180-second bound, kills the full process tree on timeout, and retains stdout/stderr in receipts. Success additionally requires exact all-45 observations and a matching-manifest loaded binding proof; process exit alone is insufficient.

Root commands below run from /workspace/ReactivePresentationFoundation after the root-owned strict actual product build and independent full actor snapshot. RPF_DUP_ACTOR must be an absolute path to that snapshot. Use fresh runner/record paths, preserve the complete actor tree, and retain the strict product build log/binlog separately. These commands are instructions for root, not evidence of execution by this worker.

```bash
export DOTNET_PROCESSOR_COUNT=2
export RPF_DUP_BASE=/workspace/ReactivePresentationFoundation/validation/XamlDuplicateMemberParity
export RPF_DUP_HARNESS=$RPF_DUP_BASE/ReadyV197
export RPF_DUP_PRODUCT=/workspace/ReactivePresentationFoundation
export RPF_DUP_GATE=$RPF_DUP_HARNESS/Gate/bin/Release/net10.0/XamlDuplicateMemberParity.GateV197.dll
export RPF_DUP_CALLER=$RPF_DUP_BASE/records/frozen-caller
export RPF_DUP_RECORD=$RPF_DUP_PRODUCT/artifacts/xaml-duplicate-root-v200
export RPF_DUP_RUN=$RPF_DUP_PRODUCT/artifacts/xaml-duplicate-root-v200-runner
# Export RPF_DUP_ACTOR as the root-owned independent actual product closure.
mkdir -p "$RPF_DUP_RECORD" "$RPF_DUP_RUN"
/workspace/toolchains/dotnet/dotnet "$RPF_DUP_BASE/EvidenceTool/bin/Release/net10.0/XamlDuplicateMemberParity.EvidenceV196.dll" freeze-check "$RPF_DUP_BASE/records/frozen-caller-identity.json" "$RPF_DUP_RECORD/original-freeze-check.json"
/workspace/toolchains/dotnet/dotnet build "$RPF_DUP_HARNESS/Gate/Gate.csproj" -c Release -m:1 --disable-build-servers
# Metadata commands below are reflection preflight only; run root's separate raw strong gate as well.
/workspace/toolchains/dotnet/dotnet "$RPF_DUP_GATE" metadata /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/System.Xaml.dll "$RPF_DUP_RECORD/reference-preflight.json"
/workspace/toolchains/dotnet/dotnet "$RPF_DUP_GATE" metadata "$RPF_DUP_ACTOR/System.Xaml.dll" "$RPF_DUP_RECORD/actual-preflight.json"
/workspace/toolchains/dotnet/dotnet "$RPF_DUP_GATE" compare "$RPF_DUP_RECORD/reference-preflight.json" "$RPF_DUP_RECORD/actual-preflight.json" metadata "$RPF_DUP_RECORD/preflight-comparison.json"
/workspace/toolchains/dotnet/dotnet "$RPF_DUP_GATE" controls "$RPF_DUP_RECORD/reference-preflight.json" "$RPF_DUP_BASE/records/genuine.json" "$RPF_DUP_RECORD/mutation-controls.json"
cp -a "$RPF_DUP_ACTOR/." "$RPF_DUP_RUN/"
/workspace/toolchains/dotnet/dotnet build "$RPF_DUP_HARNESS/FocusedTests/FocusedTests.csproj" -t:Rebuild -c Release -m:1 --disable-build-servers -p:CandidateDir="$RPF_DUP_ACTOR" -p:FixtureDir="$RPF_DUP_CALLER"
cp -a "$RPF_DUP_HARNESS/FocusedTests/bin/Release/net10.0/." "$RPF_DUP_RUN/"
/workspace/toolchains/dotnet/dotnet "$RPF_DUP_GATE" launch "$RPF_DUP_ACTOR" "$RPF_DUP_RUN" "$RPF_DUP_CALLER" "$RPF_DUP_HARNESS" "$RPF_DUP_PRODUCT" "$RPF_DUP_RECORD/coverage" --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$RPF_DUP_RECORD/results"
/workspace/toolchains/dotnet/dotnet "$RPF_DUP_GATE" compare "$RPF_DUP_BASE/records/genuine.json" "$RPF_DUP_RECORD/coverage-actual.json" observations "$RPF_DUP_RECORD/observations-comparison.json"
/workspace/toolchains/dotnet/dotnet run --project "$RPF_DUP_PRODUCT/validation/ChangedCodeCoverage/ChangedCodeCoverage.csproj" -c Release -- --report "$RPF_DUP_RECORD/results/coverage.cobertura.xml" --receipt "$RPF_DUP_RECORD/whole-file-coverage.json" --source-root "$RPF_DUP_PRODUCT" --file src/RPF.System.Xaml/XamlDuplicateMemberException.cs
```

HOLD until root has strict actual build/analyzer success, final raw strong metadata PASS with repeated canonical equality and negative controls, every source proof PASS, all 45 observations PASS, coverage-loaded.json BindingPass/CasesPassed=45, and coverage-restoration.json Restored/SourcesUnchanged/ImmutableFilesUnchanged/ManifestUnchanged/BindingsRestored/AllObservations/BindingPass true with TimedOut false and ExitCode zero. Require at least 98% executable lines AND branches over the entire new product file from one complete unfiltered Cobertura report. No assembly/file/attribute exclusions, line ranges, helper build, source-only inspection, synthetic coverage or filtered reports establish acceptance.

Existing ProductDraft/Guidance retains MIT-licensed dotnet/wpf XamlException and Strings resources as base/message guidance. No Microsoft private implementation IL was inspected for this repair.

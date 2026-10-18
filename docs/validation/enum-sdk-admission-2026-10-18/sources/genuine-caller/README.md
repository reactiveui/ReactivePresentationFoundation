# Four-owner genuine-reference enum caller v3364

Private source preparation for root review and execution. No build, managed execution, syntax check, test, Git operation, verification seal, or live product write was performed by this author. There is no passing result in this directory. The example input contains intentionally invalid caller/candidate/source hash placeholders.

The caller names the actual 46 types in `/workspace/scratch/four-enum-owner-metadata-v3314/types.tsv`: UIAutomationClient 3, UIAutomationProvider 1, ReachFramework 28 and System.Printing 14. It contains 46 public typed fields, 46 typed Identity overloads and 46 typeof expressions. Every enum's named values pass through its genuine-compiled method and field signatures, Enum.Parse, and reflection's raw literal. It retains unfiltered runtime type/field flags and custom attribute observations.

Compile the caller once against the four genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 DLLs, using the full version-10 fusion identities, SpecificVersion=true, Private=false and the four independent MSBuild SHA256 guards. Retain that caller DLL unchanged when replaying against candidates. Candidate declarations, projects and DLLs are never compilation references. The host has only BCL references. It reads genuine reference PE metadata without loading or executing a genuine Windows owner.

The host checks all four actual caller AssemblyRefs and all 46 field/return/parameter symbolic signatures. It compares reference/candidate literal names, constant types/bytes, backing signatures and field flags. Each candidate must physically own exactly its expected enum TypeDefs and have no forwarders or methods. Each must match its genuine reference's full public key and exact version-10 identity. Full selected raw reference and candidate snapshots preserve type flags, base, layout, field signatures, constant bytes and all custom attribute constructor signatures/value blobs. Raw comparison differences remain explicit failures of exact reference parity; attributes are never removed to produce a match.

This host evaluates API typed binding and literals. It explicitly reports `apiTypedBindingPassed` and `runtimeMetadataParityEvaluated=false`; it never emits a full runtime metadata pass. Its runtime attribute output is an observation, not a parity assertion. Genuine REF omissions must not cause runtime/source COM attributes to be stripped. Root's retained 3314 evidence separately records four raw REF COM differences and fourteen System.Printing genuine-runtime BeforeFieldInit mismatches. This author did not rerun or replace that audit. A typed-binding pass cannot normalize, relabel or override those runtime metadata failures. Use independently root-pinned 3314 evidence for any broader audit claim.

All four candidate DLLs must be colocated in a directory containing exactly those four files. The retained caller must be in a separate directory containing only FourOwnerGenuineCaller.dll. The guarded ALC owns exactly those five assemblies. Unknown managed dependencies are rejected unless their exact requested identity exists in the active runtime directory; accepted BCL assemblies are delegated to Default and checked for physical path, identity, hash, MVID and context. Native requests reject. Input hashes and physical identities are checked before and after replay, duplicate owners reject, and runtime must be exactly 10.0.13 with COMPlus_ReadyToRun=0. Root must keep input directories private and immutable during execution; pre/post hashes do not remove concurrent replacement races.

## Root-only recipe, not executed results

1. Review the five compiled files. Build caller and host separately with the pinned SDK, external fresh obj/bin directories, root's bounded launcher and retained command/compiler/reference-resolution receipts. Confirm all four references resolved to the pinned genuine REF files and retain the caller unchanged.
2. Copy only the four final candidate DLLs to a fresh isolated directory, and only the final caller to another. Pin the actual binaries and the exact five compiled source/project files. Complete root-inputs.example.json and independently hash the completed JSON. Independently pin host/runtime/compiler inputs in root's process receipt.
3. In a fresh bounded process run `/tmp/recovery-v1201-runtime13/dotnet exec --fx-version 10.0.13 HOST_DLL ROOT_INPUTS_JSON ROOT_INPUTS_SHA256 NEW_OUTPUT_DIRECTORY` with COMPlus_ReadyToRun=0. The output directory must not exist. Preserve unfiltered stdout/stderr and the process-tree receipt.
4. Typed-binding acceptance requires exit 0, no launcher timeout/failure, empty stderr, report.json with apiTypedBindingPassed=true, runtimeMetadataParityEvaluated=false, enumCount=46, ownerCount=4, nativeDenied=0, all literal gates true, exactly five guarded assemblies, and unchanged pins. Retain all eight raw owner snapshots, raw-reference-comparison.json, caller.assemblyref-signatures.json and runtime.observations.json. Do not describe raw reference mismatches or independent raw runtime failures as metadata passes.
5. Rejection controls should include wrong owner identity/full key/hash, modified literal, removed enum, wrong physical owner, extra isolated file, missing genuine AssemblyRef, wrong typed signature and unknown/native dependency. These are requested root checks, not authored evidence.

Executable fixture coverage is separate from zero-method product enums. No measured coverage is asserted here. Root owns required product PDB/sequence/branch audits and the >=98% line/branch requirement; zero denominators are N/A.

## Provenance and licensing

Fixture implementation adapts the private accepted 25-enum source shape at `/workspace/scratch/uia-25-caller-source-v3267`. No upstream product enum declarations, constant tables or genuine DLLs are copied into this proposal. The actual type list comes from the retained 3314 types.tsv above. LICENSE carries the repository MIT grant, and DOTNET-WPF-LICENSE.txt carries the complete .NET Foundation MIT notice.

WPF source authority: commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, archive SHA256 `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac`. The retained .NET Foundation license is copied byte-for-byte from `/workspace/scratch/reach-enum-owner-v3219/DOTNET-WPF-LICENSE.txt`. Product public signing represents compatibility identity, not a Microsoft signature or provenance.

Reference DLLs under `/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0`:

- UIAutomationClient.dll: `18bb42604c7079106ce88bf3a39ddc79ab6e70d5ccb8aab7b71bc0088570da3b`
- UIAutomationProvider.dll: `cc0b214735435898e5da44dc994f32ce87b081cefc309542dbb20a717011be9c`
- ReachFramework.dll: `e0778034b9a4f63dd36c01c0be81bd30eed44587094a63798d0283242e46e482`
- System.Printing.dll: `900ccf8ed04f6b0e492a1317b7917a9c59506509e23b80aa45e711b5502696fa`

These reference pins were read from the existing authority files and are enforced both at caller build and host replay. Root independently records source, binary and execution pins; this source proposal deliberately contains no fabricated SHA256SUMS seal or success artifact.


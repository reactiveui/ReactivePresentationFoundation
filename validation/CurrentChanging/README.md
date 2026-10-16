# Current-changing compatibility probes

Genuine and SourceSdk compile the same physical Shared/Calls.cs. The frozen genuine caller was compiled before product implementation against public WPF 10.0.13 reference declarations. Do not regenerate its binary when replaying the before/after evidence. Control, Defaults, Cancelable, NonCancelableTrue, NonCancelableFalseProbe and DelegateContract are the six entry methods on CurrentChangingCalls. The false probe reports the explicit native-unverified RPF policy; no Microsoft runtime is executed.

For an actual SDK build, pass a coherent directory of 18 product files, the repository root and the full compiler DLL path:

```sh
dotnet build validation/CurrentChanging/SourceSdk/SourceSdk.csproj -c Release -f net10.0 \
  /p:RpfRepositoryRoot=/absolute/repository \
  /p:RpfRuntimeDirectory=/absolute/products \
  /p:CandidateRuntimeDirectory=/absolute/products \
  /p:RPFCompilerPath=/absolute/repository/src/RPF.Xaml.Compiler/bin/Release/net10.0/RPF.Xaml.Compiler.dll
```

The project imports the actual RPF SDK, supplies the six explicit assembly references and records resolved references. Diagnostic projects keep nullable warnings as errors, with analyzers/documentation disabled separately from the unchanged strict product/test configurations. The SDK's portable UseWPF inputs select the ordinary .NET 10 compiler target.

Use the repository's optional-owner compatibility host with required owner RPF.WindowsBase. The original genuine callers also load the private WindowsBase facade; actual SDK callers may reference RPF.WindowsBase directly. Require actual loaded owners, paths and SHA values rather than force-loading unrelated PF families. Pure event methods need no PresentationFramework load.

Metadata reads declared public reference contracts only, including canonical flags, attributes, names, return defaults and recursive nullability. It does not read Microsoft implementation bodies. BodyAudit accepts two own RPF.WindowsBase implementations, compares every old type/member/field/symbolic body without exclusions or symbol mappings, and requires only the two new types. Build transport, MVID/PDB and raw PE token renumbering are outside that symbolic comparison.

Measure must be compiled once against the genuine public reference before candidate compilation. Replay its unchanged Retained entry before/after, then Current after. A private two-bool control is a comparable actor control, not a reconstructed Microsoft implementation. Every iteration is checked and escaping object/array positives are included. Real framework calls require the private compatibility host; placing a Private=false diagnostic DLL beside framework files is not itself a dependency-resolution claim.

Evidence is the original before-only admission checker. Product/normal-test and final closure evidence are separate records. No ICollectionView implementation, native Windows/macOS runtime or concurrent unsynchronized mutation guarantee is established by these fixtures.

# FrameworkElement name-contract C# fixture

`Shared/Calls.cs` is byte-identical to the original historical caller (SHA256 `fc956517d3ebce854bab0bf3c37a4fbc6ce896a7126bf5c19d3af9f5d6de79cb`). It uses real NameScope registration plus all three FrameworkElement APIs and inherited Button.FindName. It contains no null-forgiving adaptations or warning suppression. Runtime null validation is independent of its nullable-forwarding compile contract.

From repository root, with the public 10.0.13 reference pack and a coherent local RPF 18-product directory:

```sh
dotnet build validation/FrameworkElementNameContracts/Genuine/Genuine.csproj -c Release
dotnet build validation/FrameworkElementNameContracts/SourceSdk/SourceSdk.csproj -c Release -p:CandidateRuntimeDirectory=/absolute/products
```

The SDK project imports the real repository SDK; its default compiler path is normalized relative to repository root and can be overridden with RPFCompilerPath. Each explicit product reference is Private=false. Both projects compile the same physical Shared/Calls.cs with Nullable=enable and compiler warnings as errors. These are diagnostic caller projects; repository product/tests retain normal analyzers. Actual recorded worker builds used the original physical shared caller outside this portable tree, with identical source bytes; newly located output DLL hashes can differ and are not represented as the frozen original actor.

Build `RuntimeProof/RuntimeProof.csproj` and invoke its DLL with PRIVATE_RUNTIME, CALLER_DLL and EXPECTED_PF_SHA. The C# probe executes the unchanged caller in a private context and reports real namescope results, before/after validation, bounded physical foreign-thread rejection and each observed owner path/hash. Genuine WPF compilation is metadata-only; the runtime probe executes RPF only. A compiler reference unused by a caller need not be runtime-loaded; actual genuine callers observe 6 owners, the actual SDK caller observes 5.

Build `BodyAudit/BodyAudit.csproj` with `-p:CecilLibraryPath=/absolute/Mono.Cecil.dll` from an installed 0.11.6 package. Run with OWN_BEFORE_PF OWN_AFTER_PF PINNED_PUBLIC_REFERENCE_PF. It compares all own executable bodies/locals/exception regions and full own type/member/field/property/event metadata, normalizing only three selected nullable encodings and FindName's compiler return-carrier row. Effective NRT is checked separately in the recorded metadata receipt. No Microsoft method bodies are read. The `suite WB_TRX PF_TRX SKIA_TRX` mode checks every XML result outcome and counters for the recorded 2,233-case composition.

No RPF product code or runtime dependency is supplied by these diagnostics. Candidate products, current source/analyzer/config inputs and exact commands must be guarded separately. No Python, native rebuild, Browser or package-version changes are needed.

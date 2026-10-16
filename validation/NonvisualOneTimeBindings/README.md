# Nonvisual explicit-source OneTime binding validation

The unchanged `Shared` sources compile against genuine WPF references and the actual RPF SDK. `Genuine/Genuine.csproj` uses WPF; `SourceSdk/SourceSdk.csproj` imports this repository's SDK and requires all four explicit pinned inputs:

```sh
dotnet build validation/NonvisualOneTimeBindings/SourceSdk/SourceSdk.csproj -c Release \
  -p:RpfRepositoryRoot="$PWD" -p:RpfReferenceDirectory="/absolute/normal-refs" \
  -p:CandidateRuntimeDirectory="/absolute/complete-private-runtime" \
  -p:RPFCompilerPath="/absolute/RPF.Xaml.Compiler.dll" \
  -p:UseSharedCompilation=false -m:1 -nr:false
```

Supply matching normal reference assemblies, including the WindowsBase facade, and a complete private managed runtime. The final SDK build used published Resources compiler `25dc2ef…`; the earlier 499 epoch used cleanup compiler `7631421…` and remains historical. Caller source is unchanged between genuine and SDK builds. Use the real `WpfCompatibilityHost` portable observer with fixture path, entry type, method and a new output directory; its optional required owner defaults to PresentationFramework. Pure caller assemblies must live beside the candidate runtime. Genuine runtime execution here means a genuine-reference-built caller executed on RPF, not execution of Microsoft's implementation.

Positive entries are `ExplicitSourceBindingFixture.Probe.OneTime` and `ExplicitSourceBindingFixture.OneTimeCalls.{Ordinary,Content}`. The four other `Probe` entries preserve the broader unsupported-mode/Freezable boundaries. The older immutable caller is exercised through its immutable OriginalAdapter, separately from these sources. Never rebuild frozen original actors to obtain a passing result.

The original `Cost` source is copied verbatim: its eight modes are selected by `RPF_BINDING_COST_MODE`, with a new output path in `RPF_BINDING_COST_OUTPUT`. Warm up and retain the actor's 512 samples; preserve the escaped positive allocation control. Measure in separate before/after private runtimes on the same corelib. These observations do not establish CPU or native WPF performance parity.

`Metadata` reads public WPF reference metadata and selected RPF metadata without reading Microsoft method bodies. Its CLI is `PUBLIC_DESKTOP_REF CORE_REF CANDIDATE_DIRECTORY NEW_JSON`. `MetadataProof` takes two resulting JSON files and a new output; it compares six existing contract surfaces (FrameworkElement is selected DataContext/event controls plus public fields), 79 recursive public/protected nullable views, and 701 selected private-inclusive nullable positions. This is not all-assembly private nullable parity or a runtime GetInterfaceMap test. The exact raw carrier list is retained separately; raw attributes are intentionally unequal.

`BodyAudit` compares only two OWN implementation assemblies and a new JSON path. It rejects Microsoft reference inputs. The approved exact observer closure/callee mappings, 13 WB and 20 PF source-owned changed-body names and field/signature changes are explicit. `bodyContinuityPassed` asserts no unexpected existing symbolic body change; `passed=false` honestly retains raw nullable/compiler metadata differences. It does not claim all raw metadata equality. The full old/new observer family comparison includes one explicitly qualified lambda carrier, separate from the selected 65-record nullable list.

`Evidence` verifies persisted numeric exits, caller hashes and actual loaded private assembly path/hash/context for the final 19-host matrix. It does not force an unused facade to load: genuine and older callers load six framework owners; SDK callers load five, totaling 107 observed private owners. Seven supported entries pass marker 31; twelve deferred entries must throw NotSupportedException. Its CLI is `RUNS RUNTIME NEW_OUTPUT`.

The compact frozen results, exact raw differences and qualifications are under [docs/validation/nonvisual-one-time-bindings](../../docs/validation/nonvisual-one-time-bindings/README.md). The end-user scope is [nonvisual-one-time-bindings.md](../../docs/nonvisual-one-time-bindings.md). Product and existing test builds used the repository's normal strict analyzers; standalone diagnostic project policy is defined explicitly by this directory's props and is not a claim about repository analyzer coverage.

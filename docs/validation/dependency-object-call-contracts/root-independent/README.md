# Independent composed-root named-argument review

This review covers the source correction integrated over commit `6707c87`, after NameScope, resource hooks/getter, shared binding transfer, dispatcher lifetime protection and the nullable foundation corrections. Its actual baseline is the root nullable product closure, including RPF.WindowsBase `24d5e0ae8989c5b9e3529eb8fc7eec7d12d49dcedb7c119f118cffdaeee7a105`. Historical isolated-worker results over 627 methods remain separate.

The corrected root products are guarded in `root-products-before.sha256`. They include RPF.WindowsBase `6107378f2808bd971c01937dd8e5e15a1af9a02f68943a220f4e1c92fc34ca35` and PresentationFramework `415df3ffa38dca55c0cd3386e8bc8595d83bbf882aa88f722cb34bd55ea61034`. The other four families retain the exact root nullable products. Each closure contains eighteen DLL/PDB/XML files; AngleSharp 1.8.5 remains in the complete runtime.

## Independent source and declaration checks

All eleven edited product/test files were extracted from the actual baseline Git commit and passed through the frozen Roslyn parameter-symbol renamer. The nineteen selected parameter declarations, their bound identifier references and matching XML parameter documentation produce files byte-identical to the integrated source. This preserves existing nullable declarations, visibility, virtual slots and algorithms. Six files contain product changes; five contain existing test override renames. The source reconstruction and observer hashes are recorded here; reconstructed full source copies remain in ignored artifacts.

A fresh public-reference metadata scan of the actual corrected six-family runtime confirms the eight existing DependencyObject overloads' method names, return/parameter types, parameter sequence/names/flags and absence of parameter defaults. The canonical and candidate parameter projections are byte-identical, SHA-256 `4a6c082f8d02be52326d46c737682629cb10689ecc61d49d9f4a56dd064cc9b4`. This selected contract check does not certify the whole DependencyObject API or its existing additional RPF virtual slots. A separate replay of the previously selected seventeen nullable declaration rows still reports zero differences.

The own-WindowsBase IL check compares **661 actual composed-root methods**, with exactly six `dependencyProperty` → `dp` CallerArgumentExpression string changes, no other decoded instruction differences and matching supporting token-header tables. It accepts only assemblies named RPF.WindowsBase; Microsoft implementation bodies are never inputs. The same-baseline negative control correctly exits **1**, with zero required corrections. The positive comparison exits **0**.

This is a narrow own-code instruction check, not universal IL equivalence. Parameter metadata, assembly attributes and PDB bytes are outside it. The PF override cascade also changes five `ThrowIfNull` argument-name strings through the approved source rename; no PF IL comparison is asserted. All eleven exact source transformations and the actual caller checks remain the corresponding evidence.

## Genuine and freshly built SDK callers

The original physically unchanged primary and derived callers have SHA-256 `993672e5c23640482afb4cb160f62752c688c4835c8135696e4e058628f6003a` and `5ee22ef07a5a89e78f651fe8e16230225c627f09eb61d0d696518f089495b372`. The genuine binaries were frozen before the relevant implementation edits. The root orchestrator freshly compiled both SDK projects after integration; this reviewer executed those actual new binaries independently.

| Caller binary | SHA-256 | Marker | Null-parameter checks | Exit |
| --- | --- | ---: | --- | ---: |
| Genuine | `151cf8a697af03c4e453d1fa9bd9a521afc502ba6d59d2c1b480acef93afe5ed` | 31 | Eight pass | 0 |
| DerivedGenuine | `b701a2b16ef75f51be4a39c0b802a279bbdea00bad990adc84c6bde5fb38b556` | 31 | Eight pass | 0 |
| SourceSdk | `3c0856a2c3579aebf08ce379903962f5f1075f25062939588565b48634995435` | 31 | Eight pass | 0 |
| DerivedSourceSdk | `7cd94b359dca3a7675873becd96e645a4047ca75cdea668a3aefc29265cbda9a` | 31 | Eight pass | 0 |

The genuine binaries also worked before the parameter rename in the historical paired comparison; named arguments are resolved by source compilation rather than the CLR call signature. The frozen compatibility runner checks six property-null exceptions report `dp` and two authorization-key exceptions report `key`. Its context is unnamed, so JSON `privateContext` is null; its selection explicitly excludes the default load context and requires the supplied private WindowsBase path. Separate private-owner probes for each binary also return 31 and record the actual FrameworkElement → DependencyObject inheritance owner and loaded WB/PF DLL hashes. Caller and runner bytes pass before/after guards. SDK reference receipts select the exact six root product DLLs; complete reference lists remain in ignored artifacts.

## Paired allocation and owner-thread observations

The frozen `OrdinaryProperty.Measurements.dll`, SHA-256 `0e909cadb13cf27f5d5a076273190e0a468698a771f14a8e307318b9a2fa6ba3`, ran unchanged in six fresh processes over the actual nullable baseline and corrected root closures:

| Case | Baseline | Corrected root |
| --- | ---: | ---: |
| DependencyObject construction | 120 B/op | 120 B/op |
| Warmed property read | 0 B/op | 0 B/op |
| Eight foreign-thread read/mutation attempts | All reject; state preserved | All reject; state preserved |

Allocation cases use 128 warmups and 4,096 measured operations on owner thread 1, with zero collections. Foreign-thread observations use bounded completion and distinct owner/worker IDs. All coherence checks pass and all processes exit zero. Elapsed ticks remain diagnostic; no CPU ranking or native WPF comparison is inferred.

## Guards and scope

After execution, all **18** root products, **516** frozen producer inputs, **61** genuine-caller runtime files and **63** SDK-caller runtime files pass their guards. The two measurement runtimes additionally pass **128** file checks in total. The root orchestrator owns fresh compilation/execution of the edited test modules, strict source SDK builds and full Skia regression results; those cases are not recounted here.

The metadata inspection uses pinned public WPF 10.0.13 reference declarations without Microsoft implementation execution. Validation is local Linux managed execution, not Windows/macOS certification or complete WPF API/behavior coverage. No browser source, Rust source or runtime algorithm is changed by this slice. No GitHub Actions credits were used.

See the [fixtures and C# audit tools](../../../../validation/DependencyObjectCallContracts/README.md) for reproduction. Full runtimes and metadata dumps remain in ignored `artifacts/dependency-object-calls-independent`; original paths in receipts identify those inputs. `files.sha256` hashes every curated payload here except itself.

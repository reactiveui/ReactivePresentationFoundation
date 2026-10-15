# Content alignment validation

This increment independently implements the public Control content alignment contract and UserControl Stretch metadata defaults. Public references and scope are in [content alignment](../../content-alignment.md). No Microsoft implementation source is used.

The isolated source base is `c712187e519cff20ce48bfb41cf167a37bc38f3a`, with frozen Header source prerequisite manifest `ac40acf64508b2dbe0b8c384c56d5831da8468a57b8376b14ce43ff83dd29ed7` and coordinated CharacterCasing compiler additions. The final Casing literal parser prerequisite is `352ccdf07539392721e8ba8dbbfb720d0c281625e4e796a1ef0333d05973375c`, plus Header's `HasHeader` literal addition. These are historical prerequisite inputs, not a claim that the complete current main checkout was tested. Feature admission must merge the narrow alignment delta onto the current equivalents without replacing those prerequisites or Menu's independent HeaderedItemsControl accessor/inline changes.

All final builds use .NET SDK `11.0.100-rc.2.26504.105`, explicit `net10.0`, warnings as errors, analyzers enabled, single-node MSBuild, disabled shared compilation and build servers. Final builds select `RuntimeIdentifier=linux-x64` and `AppendRuntimeIdentifierToOutputPath=false`; no foreign RID payload is required. Build outputs retain public signing. No analyzer severity or suppression changes were made.

| Final gate | Actual result | Raw receipt |
| --- | --- | --- |
| Presentation strict build | 0 warnings, 0 errors | `presentation-build-window-adapter.log` |
| Full Presentation suite | 982 passed, 0 failed/skipped; 27 new cases | `presentation-tests-final.log` |
| Skia strict build | 0 warnings, 0 errors | `skia-build-final.log` |
| Full raster suite | 150 passed, 0 failed/skipped | `skia-tests-final.log` |
| SDK test strict build | 0 warnings, 0 errors | `sdk-build.log` |
| Focused alignment compiler test | 1 passed, 0 failed/skipped | `sdk-tests-focused.log` |
| Generated unchanged sample fixture | Strict 0 warnings/errors; six observation groups passed | `generated-fixture-build-skia.log`, `generated-fixture-observed.json` |
| Bounded public-layout observer | Strict 0 warnings/errors; three fresh-process runs | `measurement-build-final.log`, `measurement-run-{1,2,3}.json` |

The semantic cases include sixteen independently stated owner/child alignment combinations, enum validation, None metadata flags, default-only arrangement invalidation, UserControl replacement content, local/style precedence, default Button theme alignment, indicator gutters, composed header hosts, independent template validity, live template bindings, reentrant content factories, detachment and owner-thread access. The raster case checks actual red/white pixels and corresponding hit targets before and after moving content. The existing tooltip hover regression also passes after preserving Window's full default client slot without changing its public property defaults.

The standalone fixture compiles the unchanged `samples/ContentAlignmentCard/AlignmentView.xaml` and code-behind with the actual current compiler, registers genuine Skia text measurement, runs two generated routed-click handlers and checks resulting default/template geometry. `generated-view.g.cs.txt` preserves actual emitted C#. The sample is a reusable library; this direct-project fixture does not establish packaged SDK or Microsoft WPF execution.

Three fresh processes each measured 4096 warmed unchanged layouts and 4096 warmed two-axis alignment changes. All recorded 0 unchanged bytes and 196608 changing bytes, or 48 bytes per changing operation. This is consistent with the two ordinary enum CLR setters boxing their values. Final child geometry was `(80,80,20,20)` in every process. Median elapsed totals were 0.599233 ms unchanged and 17.924086 ms changing. Timings are diagnostic: Header GUI/sample work and a small inspector were allowed during the coordinated short interval. These are current-build observations, not a baseline speedup, FPS or Microsoft WPF comparison. Static setup and serialization are outside the measured loops.

`source-inputs-admission.json` records 866 final source inputs. `final-guards.json` verifies product/test source stability after the final suites, 147 unchanged semantic/raster runtime inputs, 141 consumer runtime inputs and all three observer geometry/allocation receipts. The only subsequent source repairs were standalone fixture/measurement harness files, which received their own final strict builds and executions. Earlier source snapshots and runtime receipts remain separate.

Failed preparation receipts are retained. Initial strict product/test builds stopped on analyzer, fixture API or formatting errors. The first raster run passed 149/150: Window's zero-sized default content prevented tooltip hover. A guessed Window theme build was cancelled during contract review; its cancellation warning is not a passing strict result. The final Window fix is an internal adapter policy with unchanged public defaults. The first generated harness build had analyzer errors; its next run lacked text measurement registration and aborted. The final harness uses real Skia measurement. The first observer build required moving its record into its own source file. None of these failed or cancelled attempts is counted as final validation success.

Native window/physical input, packaged SDK execution, Microsoft WPF runtime comparison, Windows/macOS execution and .NET 8/9/11 validation of this increment remain unperformed. Existing wider project evidence is not promoted by these results.

Reproduce after activating `/workspace/setup/activate.sh` in the isolated source checkout:

```sh
dotnet build tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj -c Release -f net10.0 -p:TargetFrameworks=net10.0 -p:RuntimeIdentifier=linux-x64 -p:AppendRuntimeIdentifierToOutputPath=false -p:TreatWarningsAsErrors=true -p:RunAnalyzers=true -p:EnableNETAnalyzers=true -p:UseSharedCompilation=false --disable-build-servers -m:1 -nodeReuse:false
dotnet tests/RPF.Presentation.Tests/bin/Release/net10.0/RPF.Presentation.Tests.dll
dotnet tests/RPF.Wpf.Skia.Tests/bin/Release/net10.0/RPF.Wpf.Skia.Tests.dll
dotnet tests/RPF.Sdk.Tests/bin/Release/net10.0/RPF.Sdk.Tests.dll --treenode-filter '/*/*/ContentAlignmentCompilerTests/*'
dotnet build validation/ContentAlignmentFixture/ContentAlignmentFixture.csproj -c Release -f net10.0 -p:TargetFrameworks=net10.0 -p:RuntimeIdentifier=linux-x64 -p:AppendRuntimeIdentifierToOutputPath=false -p:TreatWarningsAsErrors=true -p:RunAnalyzers=true -p:EnableNETAnalyzers=true -p:UseSharedCompilation=false --disable-build-servers -m:1 -nodeReuse:false
dotnet validation/ContentAlignmentFixture/bin/Release/net10.0/ContentAlignmentFixture.dll
dotnet benchmarks/RPF.ContentAlignment.Measurements/bin/Release/net10.0/RPF.ContentAlignment.Measurements.dll
```

Build the Skia test, SDK test and observer projects with the same strict/RID flags before their executable commands. The fixture writes `observed.json` beside its DLL; the observer writes `measurement.json`. Capture each observer process's file before starting the next. Source/build/test logs and filters refer to actual portable project outputs; Browser/Servo runtime or packaging paths were not executed by this worker.

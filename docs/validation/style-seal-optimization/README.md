# Style first-seal allocation evidence

The current controlled comparison uses actual pulled main471b24752ae00ac63e714ac750667c9ce27661e5. WindowsBase/Core/System.Xaml source directories matched the completed Style prerequisite exactly;282 captured source/build/schema/generator hashes matched at initial bootstrap. PresentationCore was then rebuilt for471b's assembly ownership moves, followed by unmodified PresentationFramework, current facade and compatibility loader. The unoptimized control is retained separately from the candidate. Earlier fresh e170 source/build/observer receipts are historical controls, including an actual824 byte first-seal observation, and are not relabeled as471b.

Candidate product SHA256: `30cfb25fe9a1ed29b2f2dbe838af4ff41f4d9058c560e4e41c66fc4ac8afb27a`. The only changed product source is internal StyleSealContext. Its public/internal entry signatures are unchanged; no new Style/Setter/FrameworkElement instance fields or public declarations were introduced.

| Gate | Actual result | Receipt |
| --- | --- | --- |
| Current control PresentationCore/Framework | Strict0 warnings or errors |raw/013*,014*|
| New behavior tests against unoptimized control | Strict0 warnings or errors;15 passed |raw/018*,019*|
| Current facade/compatibility control | Strict0 warnings or errors |raw/020*|
| Candidate Framework/test assembly | Strict0 warnings or errors |raw/025*,031*|
| Complete candidate Presentation suite |1,157 passed,0 failed,0 skipped |raw/033*, archived candidate-full reports|
| Selected public/protected Style metadata |All9selected type declaration records byte-identical, including method flags/parameter names |raw/024*,030*|
| Unchanged genuine fixture plus previously SDK-compiled Page |Fixture267992… unchanged, marker43; actual width42→84→42,sealed graph |raw/022*,029*|
| Two fresh alternating allocation pairs |One-setter seal824→328 B; first Border+apply4912.408→4416.408B; constructors64/72/264 unchanged,warm0 B |raw/027*,028*,032*|
| Runtime/source guards |Passed after execution |raw/025 source,026paired closures,033 full closure|

The graph probe's compiled DLL is identical between variants, and every file in its paired runtime other than PresentationFramework.dll was cmp-verified. Each probe constructs and warms graphs outside the measured current-thread seal loop. It reports lazy versus already materialized trigger collections separately. Both pairs agree on every lazy-trigger row:0/1/5/6/32/128setter graphs and inheritance depths8/9/32/128. The materialized-depth32 control includes a small varying runtime allocation contribution; raw rows preserve it. Raw timings are retained without CPU ranking. Runtime observations used a256 MiB managed heap cap on .NET 10.0.12 x64; compiler caps were512 MiB. All compiler commands were sequential under a named lease and passed CopyLocalRuntimeTargetAssets=false. No native payload was copied for these gates.

The original compiled StyleSetterEvidence observer and genuine fixture/SDK-host binaries were reused byte-for-byte with pinned current managed products. Their source had already been compiled in the earlier functional Style section; this section did not rebuild the SDK compiler or either sample backend, or execute native Windows. The source-SDK harness retains its earlier validation wiring. No new public API, native behavior, signature-only stub, or broader parity claim is involved.

The source still performs the original validation pass after complete graph preparation and finishes guarded definitions in reverse preparation order. The small visited membership scan is valid because all seven PrepareSeal implementations install their guard and immediately Track before descending or invoking any user callback. Separate active ancestors distinguish true cycles from sharing. Fallback sets use ReferenceEqualityComparer. Normal managed callback validation failures retain original exception identity and structural retryability; Freezable freezing side effects can survive failure as before. No stronger rollback guarantee for allocation failure is asserted: original Track allocation could already interrupt bookkeeping.

Failures remain visible:005was the new observer's nullable-constructor compile error, corrected006before candidate work;015/017were strict fixture analyzer failures, corrected018before the15-case control pass;023was candidate strict syntax/capacity-style failure, corrected025without changing capacity or reference identity.003-incomplete-sparse-guard is an unsuccessful broad tracked-file manifest attempt against a sparse checkout;003-before-present-source is the successful explicitly present-input source guard. No failed gate is counted as a pass.

Independent source/final-built review files are copied byte-identical under reviews. They establish their stated selected scope only. Root owns independent replay, review and unsigned publication. Existing EventSetter/per-target expression/unfreezable-value/nested Binding gaps remain in the functional guide. A separate pre-existing application CollectValues default-equality gap is excluded from the Seal identity tests and is documented for later work.

Large original JSON/TRX/HTML reports are losslessly gzip/base64 archived as `.gz.b64.txt`; archives.json pins original and encoded SHA256/lengths. The raw originals remain at /dev/shm/style-seal-optimization-evidence. Restore using the already published BCL-only helper:

```sh
ImportDirectoryBuildProps=false ImportDirectoryBuildTargets=false dotnet run --file docs/wpf-supporting-api-inventory/RestoreInventory.cs -- docs/validation/style-seal-optimization /absolute/new-output-directory
```

The same previously compiled helper successfully restored and verified this section's archives (raw/034). This uses no Python. The source/build/runtime paths in historical driver/log receipts are the exact paths that were run; reproduction should use a fresh isolated clone and explicit current dependencies, rather than overwrite any frozen evidence directory.

Root independently replayed all 15 targeted cases and the unchanged genuine/previously SDK-compiled host after the candidate freeze. Its before/after guards cover 2 changed source inputs, 51 test-runtime files and 160 paired-runtime files; all passed. The original root receipt, exact commands, patch/status, logs, observed values and targeted TRX are retained under root-verification, without relabeling the full 1,157-case worker gate as a root rerun.

Archived report restoration was verified before preparation. The published restore helper is reused with the same source/runtime hashes in034; no extra helper build or compiler lease was used in this section.

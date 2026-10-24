# Deferred physical publication and native local projection, increment 291

This receipt records the WindowsBase/Core portion of the coordinated Run physical-edit increment. It does **not** establish complete WPF parity. The document integration and broader platform gates are recorded by the parent increment receipt.

## Implemented boundary

- `CaptureDeferredCurrentValue` captures an ordinary accepted cache/default or an unresolved live reference without invoking owner fallback/default factories. `PublishAcceptedDeferredMutation` installs a fresh exact current request and publishes independently retained native old/new references. It does not repeat acceptance callbacks. Publicly constructed change arguments remain ordinary identity snapshots; equality/hash do not invoke deferred projections.
- `PublishPhysicalCurrentValue` accepts real custom metadata over the caller-owned physical mutation. A trusted unchanged Run base callback uses the already accepted path. Custom identity coercion retains a deferred reference whose **actual effective read** can accept a cache; reading event arguments alone does not cache it. A distinct coercion result has a composed `CoercedCurrentValue`, an independent physical base reference, and an ordinary typed effective result. The internal current/coerced inspections derive from actual accepted modifier ownership. No public `DependencyPropertyHelper.GetValueSource` API is added.
- Matching Rx subscribers demand typed materialization; unrelated subscriptions do not. Core receives only ordinary typed values, with exact property identity and synchronized subscription inspection. Silent effective caching does not produce a second transition.
- A lexical previous-read frame preserves genuine old deferred reads during ordinary replacement coercion. Actual getter reads snapshot the old argument, while unread previous references remain live. A failing replacement restores the earlier live or cached accepted entry under exact authority; the original exception remains first. A new physical continuation accepts a new request after coercion reentry rather than reviving an obsolete generic publication phase.
- Public `ReadLocalValue` and local enumeration project a genuine accepted current value over default/style/expression bases. Raw source dictionaries and expression ownership remain separate. A distinct ordinary coercion result exposes the original local/expression source; a physical local coercion preserves the physical base projection. Current-only enumeration keys are snapshots, not fabricated raw local assignments. Serialization and clone selection follow the native current projection. An equal unmodified metadata-default SetCurrentValue is a no-op.
- Freeze ownership selects effective current/coerced children rather than freezing hidden raw/requested children. Raw source inspection remains separately available to the source-ownership regression controls.

The caller owns accepted Freezable child/inheritance-context handling for the already accepted deferred operation; Run.Text is string valued. This helper intentionally avoids the generic completion path that would call GetValue merely to synchronize children and eagerly cache an unread provider.

## Native evidence

The independent authored native sources and exact outputs in this directory are copied from the parent's Windows WPF probes. They are controls, not imported upstream implementation.

- `rpf-current-local-source291`: STA default/style/expression × identity/transformed coercion, including local enumeration, source flags, serialization and effective values. This corrected earlier increment-290 assumptions that public local projection must expose the original raw expression or UnsetValue under a current modifier.
- `rpf-physical-coercion-retained291`: retained argument matrix, including the distinction between custom identity-coerced reference cache acceptance and independently live base accepted references.
- `rpf-physical-coercion-throw291`: ordinary SetValue/SetCurrentValue coercion failures retain unread live state or an actual getter cache.
- `rpf-freeze-current291` and `rpf-freeze-masked291`: native current/coerced clone and freeze ownership, including equal-default no-op.
- `rpf-onproperty-dispatch291`: the separate native protected-dispatch protocol that remains an immediate follow-up below.

`windows-before-native-test-correction.txt` preserves the complete initial 25-failure full WindowsBase run after correcting production public projection but before correcting the old native assumptions in tests. Corrections retain actual raw-source checks through the separate internal source capture; they do not redefine public local projection as raw storage.

## Windows verification

Final Debug product builds for Core/WindowsBase and WindowsBase tests on net10.0 and net11.0 completed with zero warnings/errors. Build the product with:

```text
dotnet build src/RPF.WindowsBase/RPF.WindowsBase.csproj -c Debug -f <tfm> -p:RPFPlatformTargetFrameworks=<tfm> -m:1 -nr:false --no-restore
```

The final test-project builds used the freshly built products with `-p:BuildProjectReferences=false`, because the coordinated document worker separately owns PresentationFramework compilation. Complete WindowsBase suites passed **842/842 on each TFM**, zero failures/skips. The final explicit focused net10 coverage run passed **66/66 DeferredCurrent* cases** (30 existing and 36 new). Execute the fresh test DLL with `--progress off --no-ansi`, adding `--treenode-filter '/*/*/DeferredCurrent*/*'` for that focused cohort. All new assertions are awaited TUnit assertions.

`product-identities.json` records the fresh Debug product/test DLL SHA256 identities. `coverage-net10.zip` archives the scoped 66-case `coverage.cobertura.xml` report (the local expanded copy is ignored by the repository coverage glob), not a whole-solution union or a claim of full patch coverage. MTP file queries correctly report remaining branches/lines; its method query selects the first partial-class record and reports PublishAcceptedDeferredMutation missing, so it cannot be used as evidence that the method is absent or uncovered. An attempted new forced-GC lifetime test was removed when the mandatory performance analyzer rejected forced collection; no new analyzer suppression or GC lifetime-test claim was introduced. Materialization explicitly releases request-owned Factory and live Reference; retained external arguments independently own their necessary references.

## Explicit immediate remaining work

1. Correct the global protected property-change dispatch protocol: native virtual OnPropertyChanged calls base to dispatch captured metadata; a public-constructor argument does not contain captured metadata. The existing RPF protocol invokes metadata before the virtual override. This increment does not claim that dispatch parity.
2. Correct generic ordinary coercion reentry admission: native ordinary outer SetValue/SetCurrentValue can complete after nested typed assignments. Existing generic RPF publication authority still rejects some such outer attempts. Actual caller-owned physical continuation uses fresh requests and is covered separately.
3. Correct generic mutable admission across Freeze inside a coercer: native completes the already admitted current assignment after freeze, leaving the requested child mutable and effective. This increment corrects native child freeze ownership but retains the existing RPF old frozen effective snapshot in that exceptional global admission path. Its regression explicitly checks the current behavior; that is not native effective-winner parity.
4. Complete binding-specific failed-assignment lifetime behavior and the distinction between bound Run physical edits and ordinary deferred current state. Native binding failure controls are tracked by the parent; do not infer them from the plain-local deferred cohort.
5. Add the missing public value-source API and verify complete source/modifier flags, then finish remaining broader collection/rendering/serialization/WPF/native-AOT cohorts. Internal modifier inspection is not that public API.

`changed-files.txt` lists the owned implementation and test changes; all evidence files in this directory belong to this worker. No staging, commit or queue update was performed by the worker.

Parent native follow-up control: rpf-onproperty-captured291 additionally proves that replaying genuine arguments through base.OnPropertyChanged uses the metadata captured in those arguments, even on a different receiver type. Public-constructed arguments invoke no metadata; default arguments throw ArgumentException. The next dispatch correction must carry actual captured metadata rather than look up the replay receiver's metadata.

Parent platform verification: complete Fedora Release WindowsBase suites passed 842 cases each on net10.0/net11.0, with zero warnings/errors in product/test builds. A direct-call C# helper exercised deferred publication, retained argument/cache separation, current-only local projection and identity/distinct physical coercion. Managed and Native AOT executions produced identical 23-line outputs on each target and exited zero. The pre-existing IL2067 registration warning remains in both AOT publish logs; this is scoped execution evidence, not a clean-trimming or full-framework AOT claim.

The parent WindowsBase signature audit found 1,457 identical visible type/method/field records; its finite metadata scope remains unchanged from increment 290. Independent read-only review found no new concrete regression within this partial change. MTP file coverage still reports 11 missed lines and six partial branches in PhysicalCurrentValues; no full patch-coverage claim is made.

parent-validation.json records the hash-verified 58-member linux-api-evidence.zip (94,839 bytes, SHA256 510f8e397bb803f79e7edbfec4fe8df3b50fa753d7e929439df185f95474828c). The archive includes exact executed Windows source bytes, Linux build/test/AOT logs, direct-call helper inputs, command scripts and the earlier standalone-probe configuration failures. The separate original net10 project is retained because the final helper project explicitly targets both frameworks.
Fresh Windows Core test builds also completed cleanly; all 51 tests passed on each target. Exact logs are in core-validation.zip, hashed in parent-validation.json.

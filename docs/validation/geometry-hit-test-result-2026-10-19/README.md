# GeometryHitTestResult validation — 19 October 2026

Status: **ACCEPT** the bounded passive-carrier implementation and evidence overlay from exact successor-validation base `ac35b3e6b0ae8e1a242b8ece4bb033e7770b6874`. The exact-9e producer handoff and independent documentation overlay were composed and fully validated on predecessor `421dd8b83bdb28a09133781ee5dcf46c3522e36d`; successor admission preserves every technical postimage.

This record documents `System.Windows.Media.GeometryHitTestResult` in physical `PresentationCore.dll` and the internal `HitTestResult` construction seam it requires. It accompanies the [consumer guide](../../geometry-hit-test-result.md); it does not widen the accepted implementation domain.

## Sealed inputs

The producer handoff is `/workspace/scratch/passive-contract-inventory-9e-b-v3959/handoff`. Its seal verifies the packet archive, implementation overlay, and producer manifest.

| Input | SHA-256 |
| --- | --- |
| `geometry-hit-test-result-9e-packet.tar.gz` | `b4fa67224b55a943cfcff38bd5b95f4fe7f9f66b792d51500464bc459a695a7e` |
| `geometry-hit-test-result-9e-overlay.tar.gz` | `7bdda925a66ea72d1f721b30b06012efe8caed9f9d9801c2ddceae7ea25befb9` |
| `MANIFEST.tsv` | `de2d45c6ca729dc37d1526212eafd7f8db3ecd8225202675cd2b6612ef87619a` |
| `README.md` | `26cfe1a5ae71ebf1b8752d0baca8252ff54384d45a9b0f8cd7bf645e336061d3` |
| `EVIDENCE.md` | `104a218658c6ee734c1908568a0f4269e2f7bce7fd30f82a0f8a416bea37601e` |
| `SEAL.sha256` | `1cc6baf1785e5cac6b78fbbdc62b30060aec9d41068fb42019947d8c27d1b81` |

The producer packet retains the focused and official-reference caller inputs plus accepted exact-9e JSON receipts. The exact-current admission independently rebuilt the actors and tools and retained compact current receipts before removing replaceable binaries, raw coverage XML, package payload, `bin`, `obj`, CLI state, and tool caches.

## Exact implementation domain

Only these repository-relative paths belong to the reviewed implementation overlay:

| State | Path | Sealed postimage SHA-256 |
| --- | --- | --- |
| modify | `src/RPF.PresentationCore/HitTestResult.cs` | `a9836c3f642d9b64326ed549e8eac849cde8340cc3ea69c5370239a66c332e90` |
| add | `src/RPF.PresentationCore/Media/GeometryHitTestResult.cs` | `a837626a022b01094868f1b83fc56067a5ce291377d49cc681a865cdf8ef054e` |
| add | `tests/RPF.Presentation.Tests/GeometryHitTestResultTests.cs` | `ebe877d5b82b6643ea144282ace10b01ec523989a6c0211ab22fc13ac2173b2c` |

The `HitTestResult.cs` preimage has SHA-256 `a9c59cbc4c64ac71c9c4d819cfd489d227501e84e9101e7bd2e325d77b5da280` at both exact `9e643786` and exact `421dd8b8`. No product or test integration path changed between those commits. Default project compile globs include both additions, so project-file edits remain unnecessary. The shared-ready overlay also carries the reviewed `validation/GeometryHitTestResultParityV3879/` C# and shell evidence harness plus the three documentation paths; generated actors and caches remain outside the integration domain.

## Contract and authority

The constructor retains its `Visual` through the internal base constructor and stores the raw `IntersectionDetail`. Both property views preserve visual identity. Undefined enum values are not rejected or normalized. Nullable-oblivious null input is retained, and both property views return null.

The new base constructor is internal and takes one nullable-oblivious `DependencyObject`. The previous internal parameterless constructor remains available. The selected `HitTestResult` public and protected declaration inventory does not change.

Pinned authority is WPF `10.0.13` and dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`:

| Authority | SHA-256 |
| --- | --- |
| WPF source archive | `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac` |
| Source `GeometryHitTestResult.cs` | `abe666c75477cbc8f5791a42b9fe865bd31aa48e0ec64287d828dad73a69c18e` |
| Source `HitTestResult.cs` | `6c328e913640905f4e51ae864f3f9e3e124ba23aebeae9bd48707ada06b482ef` |
| `microsoft.windowsdesktop.app.ref.10.0.13.nupkg` | `0a3a1df1fdcc315d3eb636ccded23ba1ba43bb32557dcf75c0d9adf2c6560480` |
| Reference `PresentationCore.dll` (546,128 bytes) | `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5` |
| `microsoft.windowsdesktop.app.runtime.win-x64.10.0.13.nupkg` | `af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2` |
| Runtime `PresentationCore.dll` (8,324,904 bytes) | `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31` |

The assembly identity is `PresentationCore, Version=10.0.0.0, PublicKeyToken=31bf3856ad364e35`. Reference metadata establishes the five selected public rows: one constructor, two getters, and two getter-only properties. Runtime metadata establishes the private mutable `_intersectionDetail` field and the exact straight-line constructor/getter IL. The pinned source agrees.

## Build, behavior, and coverage

Each owner and focused-project build used Release, one MSBuild node, disabled shared compilation and build servers, `TreatWarningsAsErrors=true`, and `ContinuousIntegrationBuild=true`. Every build completed with zero warnings and zero errors.

| TFM | Owner build | Focused build | Focused execution | Product DLL SHA-256 |
| --- | --- | --- | --- | --- |
| `net8.0` | pass | pass | 5/5 pass, 0 skip | `9144414e6adbab4411e5b03e23c4ed84d1b4ca4d1b899e0f1e9e946563fbe0d3` |
| `net9.0` | pass | pass | 5/5 pass, 0 skip | `d307b83acce86b6709862a35da3e5184884a91e397b81b4408bb8c36a6a86bfd` |
| `net10.0` | pass | pass | 5/5 pass, 0 skip | `0511eb4555a1bac98efc8a756ff2d9318025e963f4766c55ee03e15e905957d3` |
| `net11.0` | pass | pass | 5/5 pass, 0 skip | `a1b3421f462284728ed018c845ced50147be36f2ee0fe9bd666f4630256156fb` |

The five cases cover canonical and undefined enum values (`-1`, `5`, `Int32.MinValue`, and `Int32.MaxValue`), visual identity through both property views, direct and reflected null construction, both internal base-constructor paths, exact selected metadata, and zero public/protected base-surface drift.

| Changed product file | Lines | Branches |
| --- | ---: | ---: |
| `src/RPF.PresentationCore/Media/GeometryHitTestResult.cs` | 3/3 (100%) | 0/0 (N/A) |
| `src/RPF.PresentationCore/HitTestResult.cs` | 4/4 (100%) | 0/0 (N/A) |
| union | 7/7 (100%) | 0/0 (N/A) |

The fresh exact-current Cobertura report has SHA-256 `a78e896749cea48d171d2d459e48443372864a9fff6b878c6a06f38477b696fb`; the accepted compact coverage receipt has SHA-256 `27d5ef1212f622b24046fd229b42b13fc132dea2652df85ae6de5f02ed364cb6`.

## Metadata, mutations, caller, and package

Exact reference, runtime, four rebuilt candidates, and four packed candidates report `success: true`. A fresh pre-slice/current net8 comparison reports zero unrelated public/protected drift. The metadata verifier self-test passes 140/140 entries, and the wider retained gate harness passes 61/61 positive and coherent rejection cases. Its negative coverage mutates every contract leaf; meaningful IL negatives include `dup`, `pop`, branch-to-next, a second store, and an extra base call. Decoder, normalization, operand, provider, and malformed-metadata controls also pass.

The official-reference caller disables implicit framework references and compiles ordinary calls to every selected public row against the exact WPF 10.0.13 `PresentationCore`, `System.Xaml`, and `WindowsBase` reference assets. The resolved-reference list retains SHA-256 `1466759cc447742e7712210da728484faee812df15269946fd5f2aab0576a757`; the exact-current caller assembly has SHA-256 `e6519dfd01ef9b8b161ed5b55007f4210e4f6cb6857527ecaf4978de81b63929`.

The accepted exact-current `RPF.PresentationCore.0.1.0-preview.0.836.nupkg` has SHA-256 `bc952c92cd648f2ba684d114cb84bdb6d61d15da2bff39b247672bd3a81043aa`. Its receipt validates the ID, version, one README, one product assembly for each of the four targets, and no forbidden payload. Every packaged product DLL byte-matches its corresponding strict-build actor. The compact package receipt has SHA-256 `a16a75c28f371ddc1da8c6288c64825562cee54c5989b4e16a553917931c7466`.

## Independent review and replay

Independent documentation review rehashed `SEAL.sha256`, every retained packet member named by the producer manifest, and all three implementation-overlay members. This admission again reproduced both official NuGet package hashes and the WPF source-archive hash and streamed both source members. It then rebuilt the exact-current owner, focused host, tools, caller, and package; executed 5/5 tests on every target; collected new coverage; and produced new metadata, mutation, package, and byte-binding receipts.

Replay the retained checks from the producer handoff directory:

```sh
cd /workspace/scratch/passive-contract-inventory-9e-b-v3959/handoff
sha256sum -c SEAL.sha256
tar -tzf geometry-hit-test-result-9e-packet.tar.gz
tar -tzf geometry-hit-test-result-9e-overlay.tar.gz
```

The shared-ready admission archive applies only to a clean checkout of exact current base after verifying that `HitTestResult.cs` matches its recorded preimage:

```sh
test "$(git rev-parse HEAD)" = 421dd8b83bdb28a09133781ee5dcf46c3522e36d
test "$(sha256sum src/RPF.PresentationCore/HitTestResult.cs | cut -d' ' -f1)" = a9c59cbc4c64ac71c9c4d819cfd489d227501e84e9101e7bd2e325d77b5da280
tar -xzf /workspace/scratch/geometry-hit-test-421-admission-v3967/handoff/geometry-hit-test-result-421-overlay.tar.gz
```

For any later base, first verify path overlap, preserve the current base behavior and public/protected surface, and rerun the four-target strict owner/focused builds, all five focused tests, changed-product coverage, selected metadata/IL checks, mutation self-test, official-reference caller, and package gate.

## Exact-ac35 successor

The interval `421dd8b83bdb28a09133781ee5dcf46c3522e36d..ac35b3e6b0ae8e1a242b8ece4bb033e7770b6874` intersects the 25-path Geometry overlay only at root `README.md`. The successor packet preserves all 24 non-navigation postimages byte for byte. It reconstructs the README by adding two Geometry navigation lines and deleting none, preserving the DataFormat, XamlSourceInfo, and GestureRecognitionResult paragraphs.

The exact-ac35 overlay SHA-256 is `841be7e86b8b2dab34bad4a3474dc21956f79c1cb89d7a0ec33e74bec6187672`. The deterministic admission packet SHA-256 is `ef226d56fce4247c63d9cc0a52c0e374dd14c65a91266918933520ca06a64041`, and its self-excluding NUL manifest SHA-256 is `9b72c38f9ff12174b70932061df65795783a37e8c0c8aecec6acc6197477fc53`. Direct, exact-checkout read-only, and extracted-packet verification all pass.

## Claim boundary

These results establish the selected carrier declarations, direct managed storage behavior, internal base-construction seam, four-target Linux execution, exact selected WPF 10.0.13 metadata/source agreement, official-reference compilation, mutation-verifier behavior, changed-product coverage, and inspected package actors.

They do not establish a hit-test traversal engine, result production, geometry/rendering behavior, platform or native integration, dispatcher/thread behavior, official Windows runtime execution, or whole-WPF parity.

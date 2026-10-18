# XpsResourceStream final static admission v3776

## Decision

**ACCEPT unchanged for root integration and execution.** This is a static admission of the v3757 production source and focused fixture together with the v3768 documentation packet. It is not a claim that the pending root build, test, coverage, or fresh final-candidate metadata gates passed. No corrected overlay or documentation delta is required.

## Findings

- The sole canonical type is `System.Windows.Xps.Serialization.XpsResourceStream` in physical assembly `ReachFramework` and project/package `RPF.ReachFramework`. No `System.Windows.Xps.Packaging.XpsResourceStream` is proposed.
- The source matches the pinned WPF 10.0.13 declaration and licensed body: public, concrete, unsealed, nongeneric, direct `System.Object`, `BeforeFieldInit`; one `(Stream stream, Uri uri)` constructor; getter-only `Stream` and `Uri`; parameterless `void Initialize()`; and only mutable private `_stream : Stream` and `_uri : Uri` fields.
- Construction stores both references unchanged, including null. `Initialize()` clears `_uri` and then `_stream`, is repeatable, performs no I/O, and neither mutates nor disposes the supplied stream. The type has no `IDisposable`, finalizer, validation, copying, package operation, or ownership transfer.
- `#nullable disable annotations` preserves WPF's oblivious constructor parameters and property returns under the repository-wide nullable setting. Explicit getters avoid compiler-generated accessor attributes. CA1001, SST2241, and SST1420 suppressions match existing ReachFramework practice; the owner does not define `CODE_ANALYSIS`, so `SuppressMessageAttribute` remains source-only.
- The fixture's three tests cover reference identity, null acceptance, both getters, both reset assignments, repeated reset, stream usability and position/length preservation, owner/type/member/parameter/attribute/nullability metadata, and the exact private mutable field shape. Every one of the six executable product statements is reached. The source has no authored conditional branch, so the design supports 100% executable-line coverage and a measured zero branch denominator; root must enforce at least 98% lines and at least 98% branches when the measured branch denominator is nonzero.
- `../../src/RPF.ReachFramework/RPF.ReachFramework.csproj` resolves correctly after the documented repository mapping. TUnit `1.75.0` and Microsoft Testing code coverage `18.12.0` are centrally pinned. SDK default compile inclusion needs no owner project-file edit.
- The source archive, full upstream source hash, REF 10.0.13 owner, runtime 10.0.13 owner, generated REF excerpt, live .NET Foundation MIT license, and all proposal/review/docs manifests are mutually consistent. The archive's `LICENSE.TXT` is byte-identical to live `DOTNET-WPF-LICENSE.txt`.
- No compiled declaration collision exists under current `src`, `tests`, or `validation`. The only other declaration is retained reference evidence in a `.txt` file. The proposed guide and dossier use the Serialization namespace, state the passive/non-owning boundary, and keep every unexecuted root result explicitly pending.

The static review used ordinary file reads, searches, archive streaming, `cmp`, and `sha256sum`. It did not edit the live repository, invoke Git, build or test, execute managed code, or use Python or the network.

## Reviewed hashes

| Input | SHA-256 |
| --- | --- |
| `proposed/src/RPF.ReachFramework/XpsResourceStream.cs` | `aad531071beb59abc183803111028ae68cd55c04633ca67744e230db14632fcc` |
| `proposed/validation/ReachXpsResourceStreamParityV3757/Contracts.cs` | `b5d7f3f5ba75135b98586a79103cc239b3df633e46fc108e6a5a812ebd3224cb` |
| `proposed/validation/ReachXpsResourceStreamParityV3757/ReachXpsResourceStreamParityV3757.csproj` | `2af4cc931b3fe52a64c2628fcb7fe1823846e0960406a2256b4c925df488c987` |
| `xps-resource-stream-review-v3763/REVIEW.md` | `71112298ac51901d9258c35c55ec2cc26ff5942fcbcf090f18346fb0f8c8de2c` |
| docs packet `README.md` | `3d5b8044a3de961e908a2d0109d8159c2d8c8f613536a534ac044940ba4bd99e` |
| `docs/xps-resource-stream.md` | `d40e63f6851571cbd57dd925166d2082157c6e4e237ca44d23cf583d662a753f` |
| dossier `README.md` | `26ff65b4c3be094dd26b26f667ecd2680efb0b92773c417a55eee6dfa1b38766` |
| dossier `ROOT-RESULTS.md` | `1ed1d496b64fa70ae2583ff0dbbfd7969b8341a2458b1a62cda5b5508c6a2e9d` |
| dotnet/wpf commit archive | `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac` |
| complete upstream `XpsPackagingPolicy.cs` streamed from that archive | `2babd8ec9222be228049f6edaef464ecfcffc8c63113ae9a4f76e1cfbcd67bb2` |
| live/upstream .NET Foundation MIT license | `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b` |
| REF 10.0.13 `ReachFramework.dll` | `e0778034b9a4f63dd36c01c0be81bd30eed44587094a63798d0283242e46e482` |
| runtime 10.0.13 `ReachFramework.dll` | `cf1d5720787ef5b35271db8a2b4a22cdbe7a6f7dba28ca69e293c8e1fe89d921` |

## Exact root-run commands

Run from a root-owned shell. These commands deliberately create fresh evidence outside the repository and do not use Git.

```sh
set -eu
source /workspace/setup/activate.sh

proposal=/workspace/scratch/reach-passive-struct-audit-v3757
review=/workspace/scratch/xps-resource-stream-review-v3763
docs=/workspace/scratch/xps-resource-stream-docs-v3768
repo=/workspace/ReactivePresentationFoundation
results=/workspace/scratch/xps-resource-stream-root-results-v3776

(cd "$proposal" && sha256sum -c PACKET.sha256)
(cd "$review" && sha256sum -c REVIEW-SHA256SUMS.txt)
(cd "$docs" && sha256sum -c PACKET-SHA256SUMS.txt)

test ! -e "$repo/src/RPF.ReachFramework/XpsResourceStream.cs"
test ! -e "$repo/validation/ReachXpsResourceStreamParityV3757"
test ! -e "$repo/docs/xps-resource-stream.md"
test ! -e "$repo/docs/validation/xps-resource-stream-2026-10-18"

install -D -m 0644 "$proposal/proposed/src/RPF.ReachFramework/XpsResourceStream.cs" "$repo/src/RPF.ReachFramework/XpsResourceStream.cs"
install -D -m 0644 "$proposal/proposed/validation/ReachXpsResourceStreamParityV3757/Contracts.cs" "$repo/validation/ReachXpsResourceStreamParityV3757/Contracts.cs"
install -D -m 0644 "$proposal/proposed/validation/ReachXpsResourceStreamParityV3757/ReachXpsResourceStreamParityV3757.csproj" "$repo/validation/ReachXpsResourceStreamParityV3757/ReachXpsResourceStreamParityV3757.csproj"
install -D -m 0644 "$docs/docs/xps-resource-stream.md" "$repo/docs/xps-resource-stream.md"
install -D -m 0644 "$docs/docs/validation/xps-resource-stream-2026-10-18/README.md" "$repo/docs/validation/xps-resource-stream-2026-10-18/README.md"
install -D -m 0644 "$docs/docs/validation/xps-resource-stream-2026-10-18/ROOT-RESULTS.md" "$repo/docs/validation/xps-resource-stream-2026-10-18/ROOT-RESULTS.md"

cd "$repo"
sha256sum \
  src/RPF.ReachFramework/XpsResourceStream.cs \
  validation/ReachXpsResourceStreamParityV3757/Contracts.cs \
  validation/ReachXpsResourceStreamParityV3757/ReachXpsResourceStreamParityV3757.csproj \
  docs/xps-resource-stream.md \
  docs/validation/xps-resource-stream-2026-10-18/README.md \
  docs/validation/xps-resource-stream-2026-10-18/ROOT-RESULTS.md

mkdir -p "$results/build" "$results/plain" "$results/coverage"
dotnet restore src/RPF.ReachFramework/RPF.ReachFramework.csproj >"$results/build/restore-owner.log" 2>&1
dotnet restore validation/ReachXpsResourceStreamParityV3757/ReachXpsResourceStreamParityV3757.csproj >"$results/build/restore-fixture.log" 2>&1

for tfm in net8.0 net9.0 net10.0 net11.0; do
  dotnet build src/RPF.ReachFramework/RPF.ReachFramework.csproj -c Release -f "$tfm" --no-restore -p:TreatWarningsAsErrors=true -p:EnforceCodeStyleInBuild=true >"$results/build/owner-$tfm.log" 2>&1
done

dotnet build validation/ReachXpsResourceStreamParityV3757/ReachXpsResourceStreamParityV3757.csproj -c Release -f net10.0 --no-restore -p:TreatWarningsAsErrors=true -p:EnforceCodeStyleInBuild=true >"$results/build/fixture-net10.0.log" 2>&1

dotnet run --project validation/ReachXpsResourceStreamParityV3757/ReachXpsResourceStreamParityV3757.csproj -c Release -f net10.0 --no-build --no-restore -- --minimum-expected-tests 3 --report-trx --results-directory "$results/plain" >"$results/plain/run.log" 2>&1

dotnet run --project validation/ReachXpsResourceStreamParityV3757/ReachXpsResourceStreamParityV3757.csproj -c Release -f net10.0 --no-build --no-restore -- --minimum-expected-tests 3 --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$results/coverage" >"$results/coverage/run.log" 2>&1

dotnet run --project validation/ChangedCodeCoverage -c Release -- --source-root "$repo" --report "$results/coverage/coverage.cobertura.xml" --receipt "$results/coverage/receipt.json" --file src/RPF.ReachFramework/XpsResourceStream.cs >"$results/coverage/gate.log" 2>&1

sha256sum \
  "$repo/src/RPF.ReachFramework/bin/Release/net8.0/ReachFramework.dll" \
  "$repo/src/RPF.ReachFramework/bin/Release/net9.0/ReachFramework.dll" \
  "$repo/src/RPF.ReachFramework/bin/Release/net10.0/ReachFramework.dll" \
  "$repo/src/RPF.ReachFramework/bin/Release/net11.0/ReachFramework.dll" \
  "$results/coverage/coverage.cobertura.xml" \
  "$results/coverage/receipt.json" >"$results/final-artifacts.sha256"
```

The focused fixture performs the exact final-candidate owner/type/member/field/nullability checks. Before changing the dossier from pending to accepted, root must also retain a fresh approved metadata extraction for the SHA-pinned REF, SHA-pinned runtime, and final candidate and compare the public/protected rows raw; the reviewed packet intentionally does not introduce a second general-purpose metadata extractor. Root must record that extractor's exact command, source/binary hash, actor hashes/MVIDs, raw outputs, comparison result, and exit in `ROOT-RESULTS.md`. Private runtime fields must be included if root makes runtime-private shape an admission contract.

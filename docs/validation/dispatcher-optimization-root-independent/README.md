# Dispatcher B: independent allocation and compatibility checks

This validates the private lazy-lock optimization at parent
`c2f27782513b552a9b82017a9f60c077cf0802c8`. The current 18-product B002 closure
preserves the coauthor's DispatcherLifetime facade forwarder and the separate
Build/SDK-test fixes. API A records remain frozen and unchanged. This result
covers the default-token dispatcher allocation path, not complete WPF parity.

The final implementation is WindowsBase
`9279d7fca2cb6013604deb4bfc7d3bd0d5cd76ebd9887f142c2954c613473e63`,
with facade
`44cb4809867e6558f623040a9b4a304b1ecd08ac025c6f966f76dde6e1d025eb`
and PresentationFramework
`c400971206fbb17a73ec73f272fdf4f04ce508a8bf279162fe7cc7eae5d73e1a`.
The current API A baseline uses the approved normal facade rebuild over frozen
A WindowsBase
`23e980a7a5fd53a2bb60dd068b8d0d81f2eb0a7aa6e411a5648295a11a0f5a26`.
Its facade is
`1960fd5ac667da80a113d9988de58aefd7c861b27274d5993dd7cbb2f4cfd12a`.
All 18 baseline files are copied from the independently guarded
`dependency-current-values-revision/baseline/products` closure; no synthetic
implementation swap creates this baseline.

The baseline facade was normally rebuilt at source revision 950, with zero
warnings/errors in 3.31 seconds. Those managed producer inputs match current
parent c2: 521 unchanged inputs match current bytes, and the remaining API A
DispatcherOperation source hash matches the current committed parent. Only that
file's private optimization is dirty. The baseline build, source and product
provenance records are retained under [baseline](baseline/).

The initial optimization check preceded the facade-forwarder integration. Its
paired measurements and metadata remain explicitly [epoch001](retained-epoch001/)
evidence. Both WindowsBase implementation files are byte-identical to the
corresponding current baseline/B002 files, verified again in
[retained-proof-binding.json](retained-proof-binding.json). The facade and
PresentationFramework files differ, so both final complete runtime closures
received fresh genuine/nullable/SDK/CTS and private-owner checks. Measurements
and metadata reads were not needlessly repeated for unchanged implementations.
The retained pause note describes that earlier epoch, not current readiness.

The exact same allocation host remains
`593ee4600ae48f683a216d0ea2656c03191dad6acc398735eeb5728fded85991`.
It warms 20,000 operations and measures 200,000 cached default-token callbacks
through the actual queue and pump. Generic measurement resides in the same
unchanged genuine WPF-reference caller used by API A.

| Allocation per operation | API A | Optimized B |
| --- | ---: | ---: |
| Cached Action | 208 B | 168 B |
| Cached Func&lt;int&gt; | 240 B | 200 B |

Actual totals are 41,600,000 -> 33,600,000 bytes and 48,000,000 -> 40,000,000 bytes.
Each observation has numeric exit 0, with elapsed ticks/frequency preserved.
The 40-byte reduction avoids an eagerly allocated gate when the token cannot
cancel. Cancellable operations still create their registration gate. These
shared-host measurements do not certify CPU improvement, application-wide
memory use or native WPF performance; the actor does not report collection counts.

The source review confirms registration has one producer before queue
publication. It publishes the gate with Volatile.Write before UnsafeRegister
can synchronously invoke cancellation. Registration publication and terminal
cleanup use that captured gate; cleanup clears the retained registration before
unregistering. Default-token cleanup can return without a gate because no
registration producer can later appear on that operation. No callback runs
inside a newly introduced lock, no public declaration changes and no field is
added. Existing task/status, cancellation token and lifetime behavior are retained.

Fresh final002 results are identical on current API A and B:

| Unchanged actor | Each final runtime |
| --- | --- |
| Genuine generic caller `0947b20e…` | marker 31, exit 0 |
| Genuine nullable caller `92b57715…` | marker 31, exit 0 |
| Retained actual SDK caller `e47b6ee1…` | marker 31, exit 0 |
| CTS retention actor `48b956c5…` | both observed sources False, exit 0 |
| Independent private genuine observer | marker 31, exit 0 |

The nullable and SDK hosts record actual private implementation paths/hashes
and unchanged caller bytes. The supplemental genuine observer records each
actual private facade/implementation owner, both protected dispatch slots,
canonical enum literals and all 18 product hashes around execution. Its final
facade receipt therefore checks the added forwarder-containing product rather
than retaining an older loaded facade. The two 33-file managed runtime trees
and their source copies have distinct inodes; no hardlink was overwritten.

The CTS actor executes unchanged in the guarded copied application runtime,
retains its completed generic operation and dispatcher, and reports
`ControlSourceAlive=False CompletedOperationSourceAlive=False` after bounded
collections. Its outputs are raw text with separate numeric exits. The genuine
and nullable/SDK hosts use private contexts; this CTS executable uses the normal
application context. The SDK DLL is retained from the successful API A actual
SDK build, not freshly recompiled for B. Its original portable selection and
build receipt are under [retained-sdk](retained-sdk/).

The [metadata records](metadata/) compare all public/protected method attribute
records on Dispatcher and both operation types: three type records and 42
accessible method records, including public annotation carriers and generic
parameter/return attributes. Only per-file path and SHA fields are removed from
this projection. The normalized A/B bytes are identical, SHA-256
`c5a9f02dece0a74fb34662d5a195eae9616a292649978e27c717975ca32847a7`.
Module attributes and assembly nullable-scope carriers also match unchanged.
Both direct genuine public-contract probes pass all 21 selected rows, including
virtual slots, recursive effective nullability, generic shape and all four
Browsable/EditorBrowsable records on the two awaiters. No semantic attribute or
nullable carrier difference is masked. Public Microsoft reference metadata was
read without reading or executing Microsoft implementation bodies.

The existing nongeneric DispatcherOperation.Task getter still has NotNull
return metadata versus genuine Unknown. API A's expanded negative comparison
and exit 1 are retained separately; the identical public carrier projection
proves the optimization preserves that debt. It is not counted as an exact
WPF match. Missing APIs and further parity work remain independent tasks.

[Guards](guards/) cover before/after final root products (18), producer inputs
(522), both complete private runtimes (33 each), three caller binaries and the
18 frozen actor/SDK/source inputs. The two coauthor files outside the producer
set are separately guarded. The original normal baseline product closure and
retained metadata tool binaries/sources are also verified. No binaries, native
test support or multi-megabyte test reports are redistributed here.

The orchestrator reports final B002 regression runs of the same 203 WindowsBase, 1,488
Presentation and 159 Skia actor bytes: all 1,850 pass with zero failures or skips in the
[current root regression records](../dispatcher-optimization-root/README.md).
This independent observer does not rerun or double-count those suites.
Windows/macOS execution, native lifecycle ordering and WPF performance comparison
remain unverified. Browser and native/Rust source were not changed.

`run-final002.sh.txt` documents exact local historical staging; its artifact paths
require the recorded frozen inputs. `files.sha256` covers all payloads relative
to this directory, excluding itself.

This bundle is frozen at the c2/B002 epoch. The subsequent Application lifetime
cleanup reported at revision 849136e is not part of these source/product inputs;
its composed publication receives separate validation from the orchestrator.

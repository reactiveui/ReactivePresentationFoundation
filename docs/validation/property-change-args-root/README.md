# Property-change arguments: current integration

Parent `55266944bf165083de31e31a031ea6b56ffd25d6` includes the preceding
property-call and callback fixes plus Dispatcher optimization. This section
changes only declaration annotations in the generated event-arguments template.
It preserves the constructor, getters, equality algorithms and internal storage.
Nullable analysis is restored before executable code. Ordinary WPF old/new-value
casts compile unchanged without null-forgiving operators or warning suppression.

WindowsBase, its facade and PresentationFramework build normally with zero
warnings/errors; the actual SDK compiles the same physical caller with zero
warnings/errors. Core, System.Xaml and PresentationCore remain unchanged.

| Current product | SHA-256 |
| --- | --- |
| RPF.WindowsBase.dll | `493798efc093971324c7999537ede3f66c1f71dcc8afb02dd09a88144103c106` |
| WindowsBase.dll facade | `8b566645a972a0d5104c38cb538c48041abb70b875522c921bcb5349d93c05cf` |
| PresentationFramework.dll | `dde36fba03ed4de278c91341a64c4cfb16db155c3be6296edc6f7d150aa52a78` |

The [independent current gate](../property-change-args-root-independent/README.md)
compares the exact public struct metadata against genuine WPF references,
including nullable positions, names, flags, modifiers and compiler/semantic
attributes. Seven unique method positions and three property views change to
the canonical Unknown states. It checks the struct's one field and its storage's
three fields, preserves25 body/initializer entries and runs the frozen genuine
caller and fresh actual-SDK caller in the actual private current closure.

| Retained unchanged Linux actor | Passed | Failed / skipped |
| --- | ---: | ---: |
| WindowsBase | 203 | 0 / 0 |
| Current post849 Application presentation actor | 1,488 | 0 / 0 |
| Skia | 159 | 0 / 0 |
| **Total** | **1,850** | **0 / 0** |

Each process exits0 with maximum parallelism2. These are the preceding
integration's exact actor bytes. No binary signature, enum, test or assertion
changes require recompilation. All18 DLL/PDB/XML products,534 selected managed/
schema/template inputs and complete runtime ledgers retain their hashes after
execution. Logs, numeric exits, actors, source inputs, raw TRX hashes/counters and
guard-ledger hashes accompany this record. Full local reports/runtime trees
remain ignored. `run.sh.txt` records the actual commands; `files.sha256` covers
payloads except itself.

The [historical worker record](../property-change-args-contracts/README.md)
retains its own c9a baseline, three compiler diagnostics and203/1488 runs. It also
preserves an initial11-failure run of a pre849 actor with obsolete Application
expectations. The corrected worker gate uses the post849 actor and pins all206
tracked presentation test files, including202 C# files. No Application code or
assertion was changed to address that actor mismatch. Neither historical count
is added to this current1850 total.

This is a source/metadata repair. The caller's Equals(null) method is a compile
admission check, not executed by its successful Run observation. Existing null/
wrong-type equality policies and other value semantics remain separate review;
this does not certify the entire struct's behavior as WPF-identical. A nullable-
oblivious property parameter also does not make a null identifier runtime-valid.
No microbenchmark is claimed for unchanged execution bodies. Native desktop and
whole-framework parity remain pending; browser/native/signing sources are
unchanged.

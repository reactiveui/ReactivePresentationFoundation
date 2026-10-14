# Window and Application final validation

The combined portable runtime passes **841 presentation, 41 media, 148 Skia and 20 viewport-adapter tests per runtime** on Linux .NET 8–11. The SDK suite passes **226 tests** on .NET 10 and 11. All 22 strict builds finish with zero warnings and errors; all 18 full suite runs have zero failures and skips.

[The lifecycle guide](../../../window-application-lifecycle.md) explains normal cancellation, mandatory cleanup, owner-thread use and deferred unload behavior. [The receipt](receipt.json) ties the results to the nine published source paths. [Source hashes](source-hashes.json), [144 output binary hashes](binary-hashes.json), [the final summary](final-summary.json) and [the execution ledger](final-matrix.json) preserve provenance. Binary hashes identify validated outputs; DLLs are not included in publication. Each full test log is retained, while build logs publish bounded final summaries and the original full-log hashes.

The [earlier foundation receipt](../receipt.json) remains byte-exact: its 820-presentation/41-media phase excludes the published viewport presentation cases and uses the earlier Application source. It records its own source hashes and results rather than being relabeled as final evidence.

The two owner-thread regression cases failed against the earlier Application source: `Caller.HasShutdownStarted` was expected false but was true. The original strict build, [full failing test log](logs/tests-owner-baseline-net10.log) and [source observation](owner-baseline-execution-source.json) are retained. Both cases now pass as part of the full 841-test suites, with the original ownership error and both owners' windows, contexts and queued work preserved.

Two intermediate builds failed with `NETSDK1005` because SDK-generated project restores had narrowed shared dependency assets to .NET 10. Default multi-target restores repaired those assets without source or assertion changes. The ledger retains both failures, all five restore records and the successful resumed builds. SDK .NET 11 ran last.

These are managed lifecycle and adapter checks. Native OS-window behavior, Windows/macOS execution, device audio and WPF behavior parity remain outside this receipt. Existing native viewport correctness evidence remains separate.

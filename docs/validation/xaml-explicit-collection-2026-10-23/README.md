# Explicit collection validation — Linux, 23 October 2026

The saved graph and incorrect pre-fix node stream are recorded in `before-diagnostic.txt`; its diagnostic catches and prints the round-trip exception rather than returning a failing exit code. `before-runtime-xaml-tests.txt` separately records the actual failed unit test. `Diagnostic.cs` is the diagnostic source from that investigation.

The final build and per-class test logs validate the new explicit populated/empty collection and null assignment cases, the original save/parse round trip, direct collection items, tiled brush XAML, rich documents, TextEffectCollection semantics, source information and text settings XAML. Counts in `core-tests.json` require nonzero tests and no failures/skips.

This validates the exercised public writable/read-only collection paths. It is not a complete certificate for every System.Xaml access-level, markup-extension or serialization behavior.

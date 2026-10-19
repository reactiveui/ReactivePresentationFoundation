# PrintSystemObjectPropertiesChangedEventArgs parity validation V4000

This packet adds the passive `System.Printing.PrintSystemObjectPropertiesChangedEventArgs` carrier to its canonical physical owner, `System.Printing`. It is based on exact main `165432794b4c664107bc96f2f4bae8ed197c8478`. The constructor stores the supplied `StringCollection` reference, `PropertiesNames` returns that reference, and disposal preserves WPF's virtual public call path. The type does not produce events, query printers, or call native printing services. The final base advance adds only CalendarDateChanged production, tests, and validation paths; those paths are disjoint from this packet and remain untouched.

## Authority

The contract is fixed to WPF `v10.0.13` commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. Selected reference and implementation source excerpts are retained in `Guidance/`. `records/authority.json` records their hashes and the exact official reference assembly, official win-x64 runtime package, runtime assembly, candidate source, and package artifact.

The reference assembly and candidate accessible contracts compare exactly across all 39 scalar contract leaves: type flags, owner, base, interface, constructor, parameter names and flags, property, methods, virtual slots, and attributes. The official runtime and candidate both retain one mutable private `StringCollection` field, store and return that field, and call `Dispose`, `SuppressFinalize`, and `KeepAlive` in the public disposal path. The C++/CLI runtime's protected disposal body, marshal descriptor, and inaccessible destructor are implementation-profile details outside the reference contract; their difference is recorded explicitly.

## Verification

All validation builds use latest language and analysis, all analyzer rules, deterministic CI output, and warnings as errors.

- Five focused tests cover non-null identity and mutation, nullable-oblivious null, empty collections, virtual disposal dispatch, concurrency, exact reflection metadata, private storage, and candidate IL.
- The production owner and source caller build cleanly on `net8.0`, `net9.0`, `net10.0`, and `net11.0`; all four source caller runs pass.
- A caller compiled against the official WPF 10.0.13 reference assembly runs unchanged against the candidate assembly.
- An isolated `RPF.System.Printing/10.0.13-passive4000` package restores, builds, and runs on all four frameworks. Every package assembly asset is byte-identical to its tested build output.
- Microsoft code coverage reports 9/9 executable lines for the sole type in the new production file. The file has no executable branches, so branch coverage is N/A and meets the branch gate.
- The metadata validator rejects mutations to all 39 scalar contract leaves and records exact metadata and IL for the official reference, official runtime, and candidate.

The final result is zero warnings and errors, 5/5 focused tests, two passing four-framework caller matrices, a passing genuine-reference caller, exact reference metadata, and 100% whole-file line coverage.

## Integrated source subset

The original sealed archive contains 33 source/evidence paths. Main integrates 31: all product, documentation, focused-test, caller, authority, coverage, metadata/IL, package, and exact-base receipts. The disposable two-file `Metadata` verifier project is omitted because its conclusions are preserved in `records/metadata-validation.json` and its executable source does not carry a whole-file coverage receipt. `records/SHA256SUMS` is narrowed to the integrated paths and rehashes this note.

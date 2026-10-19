# PrintSystemObjectPropertyChangedEventArgs parity validation V3988

This validation covers the passive `System.Printing.PrintSystemObjectPropertyChangedEventArgs` carrier added to the physical `System.Printing` assembly. It has no native producer or printing behavior: the constructor stores a string reference, `PropertyName` returns it, and the disposal surface preserves the WPF virtual call path.

## Authority

The contract is fixed to WPF `v10.0.13` commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. Exact retained source excerpts are in `Guidance/`, and their hashes are recorded in `records/authority.json`.

The public and protected API follows `Microsoft.WindowsDesktop.App.Ref` 10.0.13 `System.Printing.dll` exactly: public open class, `EventArgs`, `IDisposable`, one `(string eventName)` constructor, getter-only string `PropertyName`, final public `Dispose()`, and protected virtual `Dispose(bool A_0)`. The reference and candidate metadata contracts compare raw-equal across 112 leaves, including member flags, virtual slots, parameter names, custom attributes, and nullable encodings.

The Windows x64 runtime IL supplies the observable implementation authority. It stores and returns the original string reference, then public disposal calls `Dispose(true)`, `GC.SuppressFinalize(this)`, and `GC.KeepAlive(this)`. Its C++/CLI-only private destructor, `marshal(unsigned int8)` descriptor, false-path finalizer call, and missing public `newslot` flag are absent from the reference contract. The portable candidate follows the reference metadata and retains the observable runtime operations. The three exact type-level IL extracts are under `records/`.

## Verification

All projects enable latest built-in analyzers, all analysis rules, code-style enforcement, nullable analysis, deterministic CI builds, and warnings as errors.

- `FocusedTests`: five tests cover string identity, empty and oblivious-null values, inheritance, repeated virtual disposal, protected true/false paths, concurrent reads, exact reflection metadata, private storage, and candidate IL calls.
- `SourceCaller`: builds and runs through project references on `net8.0`, `net9.0`, `net10.0`, and `net11.0`.
- `GenuineCaller`: compiles against the genuine 10.0.13 WindowsDesktop reference assembly; `GenuineHost` runs that frozen caller against the physical candidate assembly.
- `PackageCaller`: restores `RPF.System.Printing/10.0.13-passive3988` from the isolated feed, builds and runs on `net8.0` through `net11.0`, and proves the dependency is a package asset.
- Microsoft code coverage reports 9/9 executable production lines and no executable branches, meeting the 98% whole-file line and branch gate.
- Five coherent metadata mutations and three production mutations are rejected. The exact outcomes and compact logs are retained in `records/mutation-controls.json`.

The final focused build has zero warnings and errors, all 5 tests pass, both four-framework caller matrices pass, and the genuine-reference caller passes against the candidate. `records/coverage-receipt.json`, `records/metadata-compare.json`, and the compressed raw reports preserve the machine-readable evidence.

# Unix parent traversal workload

`ParentTraversalBenchmarks.Resolve` calls the production `UnixFileSystemPath.ResolveEntry` implementation, including filesystem access and canonicalization. Fixture creation and string construction happen in setup. Cases cover one or eight parent components after existing directories, regular files, and missing entries.

Run Release on macOS for both runtimes:

```sh
dotnet run --project benchmarks/RPF.UnixPath.Benchmarks -c Release -f net10.0 -- --filter '*ParentTraversalBenchmarks*'
dotnet run --project benchmarks/RPF.UnixPath.Benchmarks -c Release -f net11.0 -- --filter '*ParentTraversalBenchmarks*'
```

Compare unchanged and changed source on the same macOS machine and GC configuration, with profilers off. Collect separate CpuSampling and GcVerbose EventPipe traces and attribute native interop string and path-slice allocations separately from setup.

The Darwin correction adds an `access` check for each raw prefix ending immediately before a parent component. The trailing slash requires a directory without requiring directory enumeration permission. This prevents Darwin `realpath` from accepting a regular-file component followed by `..`. Each checked prefix currently allocates one sliced string; UTF-8 interop marshaling can allocate for long paths. Timing and allocation rate remain unmeasured on macOS. No performance or zero-allocation claim is made. Windows and Linux do not execute these extra native lookups.

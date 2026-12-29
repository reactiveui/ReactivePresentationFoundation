# RPF.UnixPath.Benchmarks

This measures resolving Unix file paths that contain `..` parts, including the file system checks.

## Run it

```sh
dotnet run --project benchmarks/RPF.UnixPath.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`. Run it on macOS to include the extra macOS checks.

## What to look for

A regression is more time or bytes per path, or a cost that grows faster than the number of `..` parts.

## GTK directory selection

`DirectorySelectionBenchmarks` measures the production link check for a selected, existing directory. It includes the filesystem lookup and excludes dialog startup and fixture creation. Run the following on Fedora with each of `net10.0` and `net11.0`.

```sh
dotnet run --project benchmarks/RPF.UnixPath.Benchmarks -c Release -f net11.0 -- \
  --filter '*DirectorySelection*' --inProcess --warmupCount 6 --iterationCount 16
```

Fedora 45 x64 on WSL, SDK 11.0.100, concurrent workstation GC, Release. All times are nanoseconds per call, mean ± BenchmarkDotNet error, with profilers off. Both baseline passes use the source at `5cafa5d1`. The second follows a trial that sliced every path. The final code returns immediately from the trimming helper for a path without a separator.

| Runtime | Last component | Trailing slash | Baseline | Repeated baseline | Final |
| --- | ---: | --- | ---: | ---: | ---: |
| 10.0.13 | 8 | No | 370.0 ± 5.11 | 360.2 ± 1.62 | 357.4 ± 2.46 |
| 10.0.13 | 8 | Yes | 400.7 ± 6.35 | 400.9 ± 3.06 | 382.8 ± 2.93 |
| 10.0.13 | 200 | No | 601.0 ± 8.62 | 585.4 ± 6.68 | 561.7 ± 3.25 |
| 10.0.13 | 200 | Yes | 707.3 ± 10.08 | 726.4 ± 6.74 | 638.0 ± 4.55 |
| 11.0.0 | 8 | No | 382.7 ± 3.70 | 384.0 ± 4.09 | 360.1 ± 3.50 |
| 11.0.0 | 8 | Yes | 403.4 ± 3.91 | 403.4 ± 2.62 | 381.1 ± 3.17 |
| 11.0.0 | 200 | No | 646.5 ± 11.60 | 627.9 ± 7.28 | 633.9 ± 4.82 |
| 11.0.0 | 200 | Yes | 755.2 ± 9.03 | 769.1 ± 6.17 | 730.5 ± 4.54 |

The short .NET 10 and long .NET 11 cases without a slash overlap a baseline interval and are inconclusive. The other final means are lower on this host. Filesystem timing varied between runs. The change fixes the path returned to the caller and makes no end-to-end latency claim.

Separate EventPipe CPU sampling and GCVerbose runs used `--trace-selection` with 500,000 long paths per spelling. At `UnixFileSystemPath.ResolveDirectoryLinkCancellable`, baseline to final self/inclusive sample counts were 0/868 to 0/861 on .NET 10 and 1/915 to 0/945 on .NET 11. Most samples were in callees. Setup and harness allocations were counted separately.

| Runtime | Sampled string MB, before → after | Sampled DirectoryInfo MB, before → after |
| --- | ---: | ---: |
| 10.0.13 | 240.1 → 239.9 | 77.6 → 81.6 |
| 11.0.0 | 240.1 → 240.1 | 90.6 → 91.4 |

The link check uses `DirectoryInfo.LinkTarget` for each selection. Resolving the full path unconditionally would change the spelling of parent links. A trimmed selection needs an owned string for the lookup and public result. The helper scans repeated separators as a span and reuses the final string. GC samples estimate bytes and vary between runs. The timed cases cover zero or one trailing separator. A separate TUnit test covers repeated separators and roots.

## Absolute GTK folder patterns

`FolderPatternBenchmarks` measures `GtkFolderEntryResolver.ResolveCancellable` for an ordinary absolute directory, an existing Unix directory containing a literal star, and two absent patterns. Use the directory selection command with `--filter '*FolderPattern*'` and use `--trace-pattern` for profiling. These fixtures require a Unix filesystem.

Fedora 45 x64 on WSL, SDK 11.0.100, concurrent workstation GC, Release. The baseline uses the resolver at `d81ae8d3`. Each run used six warmups and 16 measured iterations in process without profilers. Times are nanoseconds per resolution, mean ± BenchmarkDotNet error.

| Entry | .NET 10.0.13 baseline | .NET 10.0.13 changed | .NET 11.0.0 baseline | .NET 11.0.0 changed |
| --- | ---: | ---: | ---: | ---: |
| `folder` | 92.68 ± 1.65 | 101.2 ± 1.01 | 81.61 ± 0.49 | 87.01 ± 0.35 |
| `literal*` | 95.36 ± 1.10 | 530.8 ± 3.22 | 89.33 ± 1.58 | 512.91 ± 2.46 |
| `missing?` | 96.95 ± 1.03 | 986.2 ± 6.65 | 89.84 ± 0.77 | 950.05 ± 11.09 |
| `missing*` | 94.92 ± 1.26 | 986.8 ± 7.59 | 90.22 ± 0.92 | 952.83 ± 11.79 |

The ordinary entry adds a leaf-name check. Pattern inputs require a lookup that distinguishes absence from a file, dangling link or inaccessible name. The earlier resolver did no such lookup and returned the missing path. These timings exclude the subsequent directory validation and dialog interaction. Network filesystems can take longer.

Separate EventPipe CPU samples for 100,000 repetitions per entry showed `ResolveCore` self/inclusive counts of 9/143 → 4/474 on .NET 10 and 5/127 → 3/491 on .NET 11. Within the changed code `ResolvePattern` accounted for 1/435 and 4/458. Separate GCVerbose traces attributed approximately 26 MB of list allocations and 13 MB of backing arrays to `ResolveCore` in each run, excluding setup. The changed `ResolvePattern` added about 15.9 MB of sampled strings per runtime. Returning the parent requires an owned path string for the selection list. A span into the input cannot back the public folder name. The lookup uses the existing native entry metadata API to avoid an exception per missing name.

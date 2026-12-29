# RPF.FolderPlaces.Benchmarks

This measures how the Linux GTK folder dialog checks and resolves custom places (extra folders that an application adds to the dialog). It does not open a real dialog.

## Shortcut snapshots and cancelled workers

Windows x64 Release, same machine, BenchmarkDotNet in process, six warmups and 16 measured iterations per case. The baseline uses the previous direct enumeration. Times are means ± BenchmarkDotNet error in microseconds. The injected case resolves 16 places with a stub directory check. The single place uses the filesystem.

| Runtime | Places | Baseline | Snapshot and worker recovery |
|---|---|---:|---:|
| net10.0 | 16 injected | 5.512 ± 0.141 | 6.337 ± 0.150 |
| net10.0 | 1 | 18.673 ± 0.270 | 22.126 ± 1.837 |
| net11.0 | 16 injected | 5.543 ± 0.049 | 6.196 ± 0.213 |
| net11.0 | 1 | 18.857 ± 0.533 | 20.338 ± 0.433 |

The changed runs were slower. Concurrent Fedora build activity may have affected the size of the difference. This is dialog setup, outside rendering. The measurements exclude GTK presentation and user interaction.

Separate 12-second EventPipe CPU sampling runs with `--trace gtk-preflight` attributed 27 self / 3,710 inclusive samples before and 17 / 4,253 after to `GtkFolderCustomPlacesProbe.Read` on net10.0. On net11.0 the counts were 921 / 3,681 and 881 / 4,162. Sampling and inlining differ between runtimes.

Separate GCVerbose traces attributed 194,226,016 and 357,440,040 sampled bytes of new `FileDialogCustomPlace[]` snapshots to `GtkPreflightBenchmarkAdapter.Run` calling `CaptureForDialog` on net10.0 and net11.0 respectively. These are sampled totals across repeated operations. The adapter constructs its input outside the loop. The snapshot retains one array of 16 references (152 bytes on x64) per injected operation. The dialog needs stable ownership across callbacks. Direct enumeration can fail after an edit, and pooling would require tracking the lifetime of cancelled reads. Existing result arrays in `Read` accounted for 671,284,152 → 652,401,664 and 672,665,296 → 666,260,568 sampled bytes respectively.

## Run it

```sh
RPF_BENCHMARK_PARENT_EXPECTATION=ordered RPF_BENCHMARK_DRIVE_EXPECTATION=rooted-length dotnet run --project benchmarks/RPF.FolderPlaces.Benchmarks -c Release -f net11.0 -p:PublishAot=false -p:IsAotCompatible=false -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`. The two variables tell the setup which behavior to expect, so that the drive and parent benchmarks can check they loaded the right code.

For a profiler loop, pass `--trace <mode>`, for example `open` or `closed`. To write an allocation count to a file, pass `--allocation <mode> <file>`. `TraceWorkload.cs` lists the modes.

## What to look for

A regression is more time or bytes per check for the same input.

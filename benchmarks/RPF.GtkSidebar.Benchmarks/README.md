# GTK 3 shortcut population

The workload creates a native places sidebar under Xvfb, installs four local folders, waits for their metadata and checks row completeness. The baseline uses native GTK registration alone. The ordered case also attaches the production RPF callback before registration and verifies display order. The identical list traversal and URI decoding are harness work.

```bash
for v in net10.0 net11.0; do
  dotnet build benchmarks/RPF.GtkSidebar.Benchmarks -c Release -f "$v"
  GSETTINGS_BACKEND=memory GDK_BACKEND=x11 dbus-run-session -- xvfb-run -a \
    dotnet "benchmarks/RPF.GtkSidebar.Benchmarks/bin/Release/$v/RPF.GtkSidebar.Benchmarks.dll" \
    --inProcess --filter '*Populate*' --warmupCount 6 --iterationCount 16
done
```

## Fedora 45 x64, GTK 3.24.52

Release BenchmarkDotNet means and 99.9% confidence half-widths from the same machine and session, without profiling.

| Runtime | Native registration | Ordered |
|---|---:|---:|
| .NET 10 | 6.986 ± 0.296 ms | 6.934 ± 0.125 ms |
| .NET 11 | 6.816 ± 0.069 ms | 7.055 ± 0.283 ms |

Both comparisons are inconclusive because the intervals overlap. No rendering performance claim follows from dialog setup.

Separate 12-second EventPipe CPU sampling runs used `--trace false` and `--trace true`. The baseline had no ordering callback. In the ordered case `GtkShortcutOrder.Added` accounted for 9 self and 47 inclusive samples out of 11,054 on .NET 10, and 7 self and 37 inclusive out of 11,083 on .NET 11. Native work can appear under managed callers.

GCVerbose traces sampled strings at the benchmark's URI reader inlined into `Populate` (1,061,648 and 955,560 bytes on .NET 10, 637,040 and 424,608 on .NET 11, baseline then ordered). No allocation sample had a `GtkShortcutOrder` frame. The low sample counts cannot establish zero allocation or a change in allocation rate. GTK native allocations are outside these traces.

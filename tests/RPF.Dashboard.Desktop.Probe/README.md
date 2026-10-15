# Dashboard scene and lifetime probe

Build the OperationsDashboard SDK consumer with compatible local packages. Supply its complete output directory, including all managed dependencies and native window/Skia assets. This probe links the actual shared lab source and actual SDK bootstrap; it does not implement fake media/viewport providers.

```sh
dotnet build tests/RPF.Dashboard.Desktop.Probe -c Release -p:RPFSDKRuntimeDirectory=/absolute/OperationsDashboard.App/bin/Release/net10.0/linux-x64
dotnet tests/RPF.Dashboard.Desktop.Probe/bin/Release/net10.0/RPF.Dashboard.Desktop.Probe.dll structure
dotnet tests/RPF.Dashboard.Desktop.Probe/bin/Release/net10.0/RPF.Dashboard.Desktop.Probe.dll cleanup-failure
dotnet tests/RPF.Dashboard.Desktop.Probe/bin/Release/net10.0/RPF.Dashboard.Desktop.Probe.dll retention
dotnet tests/RPF.Dashboard.Desktop.Probe/bin/Release/net10.0/RPF.Dashboard.Desktop.Probe.dll missing-engines
dotnet tests/RPF.Dashboard.Desktop.Probe/bin/Release/net10.0/RPF.Dashboard.Desktop.Probe.dll reentrant-open-close
dotnet tests/RPF.Dashboard.Desktop.Probe/bin/Release/net10.0/RPF.Dashboard.Desktop.Probe.dll reentrant-open-path
dotnet tests/RPF.Dashboard.Desktop.Probe/bin/Release/net10.0/RPF.Dashboard.Desktop.Probe.dll reentrant-scenario
dotnet tests/RPF.Dashboard.Desktop.Probe/bin/Release/net10.0/RPF.Dashboard.Desktop.Probe.dll reentrant-close-open
```

Run each mode in a fresh process. `missing-engines` specifically expects both optional native engine libraries to be absent; do not run that negative mode against an engine-enabled deployment. The ordinary structure, cleanup and retention modes do not request engine rendering or media decoding.

The first two modes prepare actual 49/97-instance scene snapshots, check unchanged snapshot identity and resource invalidation, read frozen geometry on a real worker, reject mutable foreign reads, and schedule 120 mutation/layout updates. Preparation measurements scope only public `ViewportSceneSource.Prepare`; scene construction/layout and completed rendering are excluded. Timings and allocation observations are local diagnostics, not isolated benchmark comparisons.

`cleanup-failure` attaches a genuine throwing public `MediaPlayer.Changed` subscriber that attempts closed-session reentry. It verifies original exception identity, all mandatory lab resource releases, independent sample-owner reference removal exactly once, and idempotent close. Ordinary multicast `Closed` stops at a throwing earlier subscriber; the test expects that behavior and independently verifies ownership release.

`retention` closes the actual owner with a lab and pending worker work, then forces GC in a noninlined fixture. It checks collection of the owner, lab, viewport source, material, camera and independent player. Forced GC is confined to this mode and never used by the interactive sample.

The four `reentrant-` modes use genuine synchronous player `Changed`, source input `TextChanged`, and rotation `Changed` callbacks. They close the lab while an existing command is running, or attempt a nested open while a close command retires both sessions. They require cleared source/scene ownership, rejection before a command can reopen a closed lab or restart its scenario, exactly-once owner/host release, and actual SDK retirement. The [repair validation](../../docs/validation/dashboard-reentrant-close/README.md) preserves failures against the unchanged source and passing runs against the repaired source.

The fixture's `IWindowHost` is an instrumented C# host that owns a real 64-byte `Marshal.AllocHGlobal` allocation. Release counts validate the real Window ownership boundary; they do not prove native window, minifb, GPU, decoder or audio execution. `missing-engines` exercises the real lazy adapters and missing-library failures, then requires zero provider-owned actors, no registered windows, cleared owned providers and dispatcher shutdown. Actor retirement is not a physical decoder/audio/device termination guarantee.

The bootstrap deliberately exits initialization with a unique exception after successful assertions, avoiding a fake native event loop. The same exception object must survive actual application/dispatcher/provider cleanup. Any assertion or cleanup failure exits nonzero.

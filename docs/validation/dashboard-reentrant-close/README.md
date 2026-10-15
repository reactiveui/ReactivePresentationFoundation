# Dashboard callback continuation and SDK baseline validation

This is a separate repair to the frozen Dashboard composition. Original stage manifests, sources, runtime bundles and historical logs remain unchanged. Local Linux execution used compiler SDK 11.0.100-rc.2.26504.105, .NET 10, and the already-verified local preview.0.132 packages. No Windows runtime, hardware graphics, audible output, browser execution or performance comparison is claimed here.

Four fresh-process regressions fail against the unchanged lab source and pass against the repair:

| Mode | Genuine callback and observed defect before repair |
| --- | --- |
| `reentrant-open-close` | Independent player `Changed` during initial close calls `lab.Close`; the outer open then reopens both sources on the closed lab |
| `reentrant-open-path` | Source input `TextChanged` closes the lab; the outer open resumes and reopens both sources |
| `reentrant-scenario` | Rotation `Changed` during animation reset closes the lab; the outer scenario restarts scheduled work and publishes Running afterward |
| `reentrant-close-open` | Independent player `Changed` during public close opens another source; the outer close returns while both sources remain reopened |

The sample now revalidates its session after callback-capable actions before continuing acquisition or scheduled work. A media-command fence rejects nested transport commands while preserving independently callable cleanup. The first cleanup exception remains unchanged. The repair passes those four regressions plus the existing structure, throwing-cleanup, retention and missing-engine modes in eight fresh processes. Every passing mode validates actual Window/dispatcher/provider retirement and instrumented unmanaged host ownership; these hosts are C# test hosts, not real native engine/window hosts.

An initial diagnostic called its second player notification `reentrant-open-pause`. Source inspection and runtime observation showed that notification came from final Open publication, not Pause: transport with no controller does not issue that player notification. That callback already closed and cleared both sources successfully. Its initial overstrict expected-error failure is retained as diagnostic history and is excluded from the four defect claims and acceptance modes. The initial fixture source and raw log remain recorded; no Pause failure is inferred from it.

The App's existing `.csproj.before` lacked the newly shared lab Compile item. The repair adds that identical item, restoring the documented SDK-only pair. Full Dashboard builds pass with zero warnings/errors for:

- Genuine Microsoft.NET.Sdk WindowsWpf/net10.0-windows, including the ordinary Microsoft SDK control library.
- The matching RPF.Sdk WindowsWpf/net10.0-windows pair with the correct dual-target Reactive package.
- The repaired RPF.Sdk Portable/net10.0 Linux x64 consumer.

All 61 C#/XAML files are byte-identical between the two Windows build variants. App and Controls project text differs only in the SDK attribute; DataService already uses Microsoft.NET.Sdk. Both actual Windows runtime-dependency descriptions exclude portable PresentationFramework/PresentationCore/WindowsBase packages. This is reference/build validation on Linux, not Windows execution. The original portable-only-feed negative remains in the prior package-selection evidence.

`receipt.json` and the copied input inventories identify the exact source, runtime, package and compiled-probe hashes, commands, logs and outcomes. Each probe runs in a fresh process. The public probe README lists its commands. Keep optional media/viewport engines absent when replaying `missing-engines`; this repair's runtime remains separate from later engine-enabled native execution.

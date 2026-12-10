# Migration resource validation fixture

This fixture builds the [showcase migration workspace](../../samples/OperationsDashboard/Migration/) with a separately merged application resource dictionary. The showcase scopes the same dictionary to its window. Both SDK project declarations link the same XAML, code-behind and theme, and differ only in the SDK selection; the SDK migration tests check that relationship.

From the repository root, run `dotnet run tools/Build.cs -- pack` to prepare the local SDK feed. To build this fixture, use `dotnet build validation/RPF.MigrationSample/RPF.MigrationSample.csproj -c Release -p:RPFBackend=Portable`; on Windows use `-p:RPFBackend=WindowsWpf` to build against Microsoft WPF. For interactive use, open **Migration resources** in the Operations Dashboard.

The results below are historical observations of the original standalone sample, before its source was shared with the showcase. Their paths and commands describe that original checkout.

## Verification

Verified at origin/main commit `d1409b5f5312e25f09beb39729377bff2bf3c7b8`, plus the `Themes/Migration.xaml` headline change in the commit that adds this text (`TextWrapping="Wrap"` on the `Headline` style, which fixes the clipped greeting in the 480-pixel window). The packages came from one `dotnet run tools/Build.cs -- pack` run in a private WSL clone of that commit. It exited 0 after about 10 minutes, produced 39 `RPF.*` packages, and wrote `samples/global.json` pinning `ReactiveUI.RPF.Sdk` to `0.1.0-preview.0.2202`. The Windows runs used that feed, copied into the Windows checkout.

At the time of the original run, the Windows host lacked the macOS workload needed by `RPF.Platform`. A later Windows attempt reached package generation but Windows Code Integrity blocked a generated build tool. Prepare the feed on a host with the required workload and a policy that permits the generated tools.

### Windows 11

Screenshots and the run log are in [Windows validation evidence](../../validation/MigrationSampleEvidence/windows). `run-sample-capture.cs` starts the sample, captures the window, clicks the `Press me` button at the position found in the capture, captures again, and stops the sample. The screenshots were originally recorded with PowerShell scripts. Run the capture commands below from the sample directory and the build and test commands from the repository root.

| Command or action | Result |
| --- | --- |
| `dotnet build samples/RPF.MigrationSample/RPF.MigrationSample.csproj -c Release` | Build succeeded, 0 Warning(s), 0 Error(s). `RPFEffectiveBackend` is `WindowsWpf` and `TargetFramework` is `net10.0-windows`. |
| `dotnet run --file ../../tools/MigrationSampleCapture/run-sample-capture.cs -- -Exe bin/Release/net10.0-windows/RPF.MigrationSample.exe -Label windows-native -OutDir ../../validation/MigrationSampleEvidence/windows` | Before the click the greeting wraps onto two lines inside the window and reads `Presses: 0`. The click at client (232, 176) changed it to `Presses: 1`. The process kept running until the script stopped it. Screenshots: `windows-native-before-click.png` and `windows-native-after-click.png`. The after-click frame shows the WPF hover state on the button because the pointer stayed over it. |
| `dotnet build samples/RPF.MigrationSample/RPF.MigrationSample.csproj -c Release -p:RPFBackend=Portable` | Build succeeded, 0 Warning(s), 0 Error(s). The build prints RPF0004. `RPFEffectiveBackend` is `Portable` and `TargetFramework` is `net10.0`. |
| `dotnet run --file ../../tools/MigrationSampleCapture/run-sample-capture.cs -- -Exe bin/Release/net10.0/RPF.MigrationSample.exe -Label windows-portable -OutDir ../../validation/MigrationSampleEvidence/windows` | Before the click the greeting wraps onto two lines and reads `Presses: 0`. The click at client (240, 175) changed it to `Presses: 1`, and the process kept running until the script stopped it. Screenshots: `windows-portable-before-click.png` and `windows-portable-after-click.png`. |
| `dotnet msbuild samples/RPF.MigrationSample/RPF.MigrationSample.csproj -p:RPFBackend=Portable -p:DesignTimeBuild=true -p:BuildingProject=false -getProperty:RPFEffectiveBackend` | `WindowsWpf`, confirming the design-time rule. |
| `dotnet build tests/RPF.Sdk.Tests/RPF.Sdk.Tests.csproj -c Release -f net10.0` and `-f net11.0` | Build succeeded, 0 Warning(s), 0 Error(s) for each. |
| `dotnet tests/RPF.Sdk.Tests/bin/Release/<tfm>/RPF.Sdk.Tests.dll --treenode-filter '/*/*/SampleMigrationTests/*' --maximum-parallel-tests 1 --progress off` | `net10.0`: total 2, failed 0, succeeded 2. `net11.0`: total 2, failed 0, succeeded 2. |

### Fedora 45 (WSL), portable default

The sample runs as a native Wayland client of a nested Weston compositor. That compositor is a window of WSLg on the Windows desktop. [../../validation/MigrationSampleEvidence/fedora/start-under-weston.sh](../../validation/MigrationSampleEvidence/fedora/start-under-weston.sh) starts Weston and the sample, and [../../validation/MigrationSampleEvidence/fedora/stop-under-weston.sh](../../validation/MigrationSampleEvidence/fedora/stop-under-weston.sh) stops both. The distro has no Wayland input tool (`wtype`, `ydotool` and `wlrctl` are not installed) and `sudo` needs a password, so the click was sent from Windows into the Weston window with `../../tools/MigrationSampleCapture/capture-window.cs`. A click injected from inside Wayland would be a stronger check, and it is not verified here.

| Command or action | Result |
| --- | --- |
| `dotnet build samples/RPF.MigrationSample/RPF.MigrationSample.csproj -c Release` in the WSL clone | Build succeeded, 0 Warning(s), 0 Error(s). The build prints RPF0004. Output is `bin/Release/net10.0/RPF.MigrationSample.dll`. |
| `bash ../../validation/MigrationSampleEvidence/fedora/start-under-weston.sh <repo> <evidence>` | Weston socket created, sample alive 8 seconds later (`SAMPLE_ALIVE_AFTER_8S=yes` in `session.log`). |
| `dotnet run --file ../../tools/MigrationSampleCapture/capture-window.cs -- -TitleLike '*Weston Compositor*' -Out ../../validation/MigrationSampleEvidence/fedora/fedora-weston-before-click.png` | The greeting wraps onto two lines and reads `Presses: 0`. Cropped copy: `fedora-weston-before-click.cropped.png`. |
| `dotnet run --file ../../tools/MigrationSampleCapture/capture-window.cs -- -TitleLike '*Weston Compositor*' -ClickX 509 -ClickY 323 -Out ../../validation/MigrationSampleEvidence/fedora/fedora-weston-after-click.png` | The click landed on `Press me` and the frame reads `Presses: 1`. Cropped copy: `fedora-weston-after-click.cropped.png`. |
| `bash ../../validation/MigrationSampleEvidence/fedora/stop-under-weston.sh <evidence>` | `SAMPLE_ALIVE_BEFORE_STOP=yes`, then both processes exited after SIGTERM. `sample.stdout.log` and `sample.stderr.log` are empty. `weston.log` has no error lines. Logs are in `session.log`, `weston.log` and `pids.env`. |
| `dotnet build tests/RPF.Sdk.Tests/RPF.Sdk.Tests.csproj -c Release -f net10.0` and `-f net11.0` | Build succeeded, 0 Warning(s), 0 Error(s) for each. |
| The same scoped test filter as on Windows, run as `dotnet tests/RPF.Sdk.Tests/bin/Release/<tfm>/RPF.Sdk.Tests.dll --treenode-filter '/*/*/SampleMigrationTests/*' --maximum-parallel-tests 1 --progress off` | `net10.0`: total 2, failed 0, succeeded 2. `net11.0`: total 2, failed 0, succeeded 2. |

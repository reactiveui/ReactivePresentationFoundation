# Current Linux validation

Validated on 2026-10-24 using actual current-source execution on Fedora KDE under WSL2. The final prepared canonical verification passed: **15,985 passed, 0 failed, 22 expected platform/device skips; 16,007 total**, in 9m41.875s. Both portable SDK application framework routes passed all five smoke checks. Final desktop-serialization delta verification also passed.

## Environment and source

- Distribution `RPF-Fedora45`, official Fedora 45 WSL prerelease, KDE/KWin, private Xvfb and DBus, Mesa software rendering. Runs use normal user `rpf` (uid1000), not root.
- SDK `11.0.100-rc.2.26504.105`; Core/ASP.NET runtimes `10.0.13` and `11.0.0-rc.2.26504.105`; `DOTNET_PROCESSOR_COUNT=2` and bounded build/test concurrency.
- Isolated checkout `/root/rpf-cleanup-validation`, base `b9db2226162a2d2112fa1e8c711c2207d221c840`, plus merged upstream `f029c1d7ea1d2ca4086720056279c0d4c64c59c4` source/tests/schema and current working-tree repairs. No shared Windows build outputs were used as Linux binaries.
- Final live commands run through tracked `validation/RunLinuxSession.sh`; private KWin/Wayland, X11 and DBus logs persist under `/home/rpf/rpf-session-logs`. Native GTK dialogs and AT-SPI are enabled. Do not reset this wrapper's display/runtime variables inside the child command.
- Actual WSL mode is VirtioProxy after the host reports NAT setup fallback. The boot-enabled localhost-only route service repairs observed `loopback0` policy ordering; independent nonroot loopback control passed again after reboot. Firewalld was not weakened. Approved RPM Fusion free codecs enabled real H.264/AAC tests; details are in [wsl2.md](wsl2.md).

## Final gates

| Gate | Actual result |
| --- | --- |
| Merged full solution Release build | Both TFMs, 0 warnings / 0 errors, 5m58s. Final Wayland deltas subsequently rebuilt with strict analyzers and repacked. |
| Canonical `dotnet run --file tools/Build.cs -- verify --skip-pack` | Exit0; 15,985 pass / 0 fail / 22 expected skips, 16,007 total; both portable SDK application TFMs five smoke checks each. |
| Package feed | All 39 Linux packages built at `0.1.0-preview.0.1213`; final Wayland package rebuilt after both lifecycle repairs. Canonical verification reinstalls repository-local first-party packages through NuGet before publishing consumers. |
| Presentation | 5,432 passed per TFM, no skips, including real GTK dialog. |
| SDK / Skia / AT-SPI / Signing | SDK855, Skia408, AT-SPI46 per TFM, no skips; configured Signing16 passed. |
| Final Wayland | 47 passed per TFM, no skips; six portable lifecycle regressions plus real compositor cases. |
| Focused dispatcher tests | CollectionView33 and keyboard14 per TFM, no skips. |
| Fresh browser unit / real engine coverage | 34 / 134 per TFM, no skips. Genuine external Servo engine, current direct managed bridge; no historical adapter library in either test output tree. |
| Native media / decoder / viewport | 2 / 13 / 46 per TFM, no skips. Independently generated finite video-only AVI and actual H.264/AAC fixtures. |
| Clipboard | 1 passed per TFM, no skips, final rebuilt helper and framework binaries; NET11 process-status API fixed without suppressions. |
| Cleanup / restore safety | 22 passed / 2 explicit Windows-only lock skips, 24 total, latest Cobertura cleanup recognition and preservation regressions; 8.227s. |
| Strict file utility build | `dotnet build tools/CleanUp.cs -c Release` passed against latest cleanup source; no analyzer suppression. |
| Final serialized desktop smoke delta | Both portable application TFMs five checks each, no skips; final assembly-level DesktopSession isolation, unchanged assertions. |
| Core Native AOT | Canonical CI publication and actual ELF execution51 per TFM, no skips; runtime reports dynamic code unsupported. |
| Browser Native AOT | Strict publication and actual engine TUnit probe1 per TFM, no skips; red-frame rendering, Unicode/NUL scripting and retained owned-frame access after native session/runtime destruction. |

The 22 canonical skips are eight GPU hardware cases, ten platform-specific cases and four Windows-native cases. Standalone engine, media, viewport and clipboard counts are separate from the canonical solution cohort; do not add repeated focused cases as unique suite coverage.

## Reproduction and evidence

Use the SDK above with `DOTNET_ROOT=/root/dotnet-11rc2`, `DOTNET_CLI_HOME=/home/rpf`, `NUGET_PACKAGES=/root/.nuget/packages`, and `TMPDIR=/home/rpf/.cache/rpf-temp`. Invoke the normal-user session wrapper around the gate command. Set `RPF_SERVO_ENGINE_PATH=/opt/rpf-native/linux-x64/libservo_capi.so`, its hardlink alias through `RPF_SERVO_ENGINE_ALIAS_PATH`, and `RPF_FILE_DIALOG_NATIVE_TESTS=1`.

The external Servo engine SHA256 is `cddf6b3f95cce1899f64647836b11a2b6e4e350769b05d852da3117cb9cef288`; Servo v0.7.0 revision `aac43a3f31a259f04a574f5ec4e959c943ad7cc7`. Historical adapter assets were not activated as a migration repair.

Build `validation/LinuxClipboardProbe/LinuxClipboardProbe.csproj -c Release`; set `RPF_CLIPBOARD_PROBE_PATH` to its matching `bin/Release/<tfm>/LinuxClipboardProbe.dll`. The probe uses current native clipboard APIs, a live pumping owner, an independent reader, nonce payloads, all six formats and standard image decode. Clipboard's configured project is net10; net11 is explicitly restored/tested with both `-p:TargetFramework=net11.0 -p:TargetFrameworks=net11.0` and the matching helper.

Core AOT follows `.github/workflows/portable-sdk.yml`: `dotnet publish tests/RPF.Core.Tests/RPF.Core.Tests.csproj -c Release -f <tfm> -r linux-x64 -p:PublishAot=true -p:CppCompilerAndLinker=gcc -p:PublishDocumentationFile=false -o /home/rpf/core-aot/<tfm> -m:2`, then run each executable with `--report-trx`. Browser AOT uses `tests/RPF.Browser.Servo.Engine.Tests/AotSmoke/RPF.Browser.Servo.AotSmoke.csproj`, both TFMs, self-contained linux-x64, strict IL warnings, gcc and the same documentation-publication flag.

Per-module counts: [linux-final-modules.tsv](linux-final-modules.tsv).

Final canonical log: `/home/rpf/rpf-final-verify3.log`; standalone logs `/home/rpf/final-*.log`; reports `/home/rpf/native-results/final-*`. Final current Cobertura/TRX copies are under Windows `artifacts/linux-final`, duplicated outside cleanup at `C:/Users/chris/AppData/Local/Temp/rpf-linux-final-20261024/linux-final`.

Mtpunittestmcp bounded inspection of the fresh merged genuine-engine cohort reported `RPF.Browser.Servo`: 2,835/3,437 lines (82.48%), 432/628 branches (68.79%), 122 generated/partial-inclusive classes. This measures that cohort, not the whole framework or patch coverage. A separate fresh 94-test Wayland cohort measured 1,049/1,661 lines (63.15%) and 116/431 branches (26.91%) through the same MCP server.

## Earlier failures retained

Initial Ubuntu work was intentionally stopped and migrated when the user requested Fedora. The first root attempt was replaced by the normal-user run without weakening permission assertions. The initial raw Fedora solution run had 15,695 passed / 37 failed / 27 skipped (15,759 total); it lacked packaged smoke inputs and the migrated browser adapter, had thread-affine test scheduling faults, and lost Weston15 to SIGSEGV. These are earlier attempts, not final acceptance evidence.

Current-source browser migration removed the historical adapter dependency. HTTP failure was independently reproduced by Python and payload-free syscall traces; a live listener received `ECONNREFUSED` because WSL forwarded localhost before the local route table. The narrow persistent route correction made the unchanged engine HTTP assertions pass. The former encoder-limited decoder run had six skips per TFM; approved full codecs removed them.

An initial merged canonical attempt was infrastructure-incomplete during host memory exhaustion and a forced shutdown of only this test distro. After host memory recovery, a full run found one genuine dashboard Wayland error. KWin server traces proved queued configure acknowledgements after `xdg_surface.destroy`, then duplicate old `wl_data_source.destroy` during clipboard cancellation. Both lifecycle faults were fixed with red/green wire regressions; rebuilt-package dashboard smoke and the complete final suite pass. Shutdown errno32 had masked those original invalid-object errors. Failed receipts and server traces remain preserved, with no assertion or diagnostic suppression.

This validates the listed software-rendered WSL/KDE routes and scoped Native AOT executables. It does not establish hardware GPU/device parity or universal WPF/native AOT compatibility.
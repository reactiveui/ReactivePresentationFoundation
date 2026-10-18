# Automated keyboard-navigation evidence

This transcript records the final local gates run on 18 October 2026 after fast-forwarding `main` to upstream commit `efa62391c48198233eed1c5781c3b356af24b60f`. Commands ran serially; no GitHub Actions capacity was used.

## Focused TUnit gates

```text
dotnet run --project tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj -f net10.0 --no-restore -- --treenode-filter "/*/*/KeyboardNavigationTests/*" --maximum-parallel-tests 1
Passed: 13, Failed: 0, Skipped: 0

dotnet run --project tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj -f net10.0 --no-restore -- --treenode-filter "/*/*/BringIntoViewTests/*" --maximum-parallel-tests 1
Passed: 4, Failed: 0, Skipped: 0

dotnet run --project tests/RPF.Sdk.Tests/RPF.Sdk.Tests.csproj -f net10.0 --no-restore -- --treenode-filter "/*/*/KeyboardNavigationCompilerTests/*" --maximum-parallel-tests 1
Passed: 3, Failed: 0, Skipped: 0

dotnet run --project tests/RPF.Platform.Rust.Tests/RPF.Platform.Rust.Tests.csproj -f net10.0 --no-restore -- --treenode-filter "/*/*/WindowInputDispatcherTests/*" --maximum-parallel-tests 1
Passed: 20, Failed: 0, Skipped: 0
```

## Complete TUnit gates

```text
RPF.Presentation.Tests: total 2334, passed 2334, failed 0, skipped 0
RPF.Sdk.Tests: total 608, passed 607, failed 0, skipped 1
  Expected skip: the symbolic-link fixture runs on Unix without Windows privilege requirements.
RPF.Platform.Rust.Tests: total 171, passed 167, failed 0, skipped 4
  Expected skips: three isolated X11 geometry cases and one isolated X11 device-input case.
```

Presentation ran with `--coverage --coverage-output-format cobertura`. Mtpunittestmcp read the resulting Cobertura report and returned:

| Class | Line coverage | Branch coverage |
| --- | ---: | ---: |
| `System.Windows.Input.KeyboardNavigation` | 83.02% (357/430) | 70.42% (169/240) |
| `System.Windows.Controls.ScrollViewer` reveal partial | 96.36% (53/55) | 73.33% (22/30) |

Generated test artifacts were normal ignored build products. Their final hashes were:

```text
e7b18bfd6fb3928634df7f4341a1db5f3b4c3ea39cf2df69984bd69ba1dd1eed  keyboard-navigation-full.cobertura.xml
33938c93ed7d197ef02cc1d186879ee26239cb7e5f255237fadd22da060e4c17  RPF.Presentation.Tests-windows-net10.0-report.html
fbc87f83f2a97e4eae1bfd35d2964a33a1b2b2db5c212dd0098c191f19ad91f1  RPF.Sdk.Tests-windows-net10.0-report.html
7a20c03a4fa3d126904fd0e5d8565d525571987cd766896b8a6aaaad2f523c90  RPF.Platform.Rust.Tests-windows-net10.0-report.html
```

## Shared-source build matrix

The current repository compiler built the same linked C# and XAML for all targets with zero warnings and zero errors:

| Target | Backend | Artifact SHA-256 |
| --- | --- | --- |
| Windows `net10.0-windows` | Microsoft WPF | `00fae815d6d445d8453aa61994ee7493279b412a7e9418c51514595e8e3c78db` |
| Windows `net10.0/win-x64` | Portable RPF | `a5d7226426b94eec4dc5ce9e36a86d50ae32de5c4c47fd7101f4019766f11fe0` |
| WSL2 Linux `net10.0/linux-x64` | Portable RPF | `0fec62e2621010ad936d3fc27ef5c5fdf20588097f1df44f557403d5f1ae487d` |

Runtime execution passed the deterministic `--full` receipt on native Windows WPF, Windows Portable RPF, WSL2 X11/XWayland, and WSL2 native Wayland. Screenshot hashes are in [SHA256SUMS](SHA256SUMS).

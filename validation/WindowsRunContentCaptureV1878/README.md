# Local Windows WPF Run content observation

This standalone C# capture records genuine WPF `Run` behavior on **Windows x64 with .NET Runtime and Windows Desktop Runtime 10.0.13**, using an STA process. It produces observations for review, with no expected Windows results or RPF parity assertion. It runs locally without GitHub Actions, credits, accounts, or tokens.

## Run once on Windows

Use a clean checkout containing this directory at `validation/WindowsRunContentCaptureV1878`. In built-in Windows PowerShell, from the repository root, run this one command:

```powershell
& { Push-Location .\validation\WindowsRunContentCaptureV1878; try { dotnet run -c Release } finally { Pop-Location } }
```

Prerequisites are Git and a **stable x64 .NET 10 SDK** on PATH, plus both **Microsoft.NETCore.App 10.0.13** and **Microsoft.WindowsDesktop.App 10.0.13** in that x64 installation. The local `global.json` selects a compatible stable .NET 10 SDK, minimum 10.0.100, independently of the repository SDK. Empty local `Directory.Build.props` and `Directory.Build.targets` isolate both projects from repository build settings. Do not change these files for the Windows run.

An SDK alone may not include those exact runtime patches. If a runtime is missing, the bootstrap reports HOLD and packages the diagnostic when it can. Manually install **Windows Desktop Runtime 10.0.13, Windows x64**, from Microsoft's [.NET 10 download page](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). If `Microsoft.NETCore.App 10.0.13` is still absent, also install **.NET Runtime 10.0.13, Windows x64**. Confirm both exact entries with `dotnet --list-runtimes`, then rerun the command. Other patches and x86/Arm64 installations do not satisfy this capture. The runner never installs software or requests administrator access. Normal restore may download Microsoft reference packs if they are not cached.

Return both files named by the terminal's **Return archive** and **Archive checksum** paths: the `.zip` and adjacent `.zip.sha256.txt`. **Return these even for HOLD.** If startup fails before these paths print, return the terminal diagnostic. Keep the original evidence directory until review is complete. By default a unique evidence directory is created under the Windows temporary directory, outside the checkout.

Optional arguments go after `--` in `dotnet run`, while in this directory:

```powershell
dotnet run -c Release -- --expected-commit <full-40-character-commit-SHA> --output C:\Evidence\new-run-content-capture
```

The output directory must be new and outside the checkout. Build outputs use the normal ignored `bin` and `obj` directories. A dirty checkout, including untracked files, makes the capture HOLD.

## What the archive establishes

The bootstrap records the checkout commit, source inputs, SDK/runtime listings, child commands and exit statuses, build binlog, generated and executed runtime configurations, and its own compiled caller/PDB. It pins both WPF caller runtime frameworks to 10.0.13 with roll-forward disabled. The WPF caller independently checks Windows x64/STA, actual core runtime version, all four canonical WPF reference-pack hashes, physical WPF runtime assembly locations, and absence of loaded RPF assemblies. Assembly versions, file/product versions, MVIDs, full paths, SHA-256 hashes, assembly references, and portable PDB source checksums are retained.

The archive contains `native/observations.json`, a readable duplicate at `native/observations-readable.txt`, `native/receipt.json`, compiler reference identities, retained caller/source files, bootstrap logs, and an artifact manifest. `native` is the output directory name for the genuine Windows WPF caller. The manifest covers finalized files except itself; the adjacent checksum covers the finished ZIP. `CAPTURED_REVIEW_REQUIRED` means collection finished and still requires semantic review. It does not accept any behavior or establish parity. Failed case setup makes the capture HOLD; exceptions from operations under observation remain recorded outcomes. Each child command has a 15-minute timeout.

## Cases and observation order

The 20 named cases investigate fresh nonempty metadata; equal and changed setters; equal and changed string constructors; first setter coercion and direct `CoerceValue` with untouched and observed variants; actual `Style` assignment with equal metadata, same-object reassignment, equal-value replacement and changed replacement; equal assignment after setter, constructor and public pointer insertion content; base/inherited and overridden null coercion; callback reentry; and a parent cursor over an initially empty derived `Run`. These experiments are informed by public WPF v10.0.0 source, not assertions of expected 10.0.13 behavior.

Each ordinary transition first reads `Run.Text` (the `readable-Text` timeline entry), then `new TextRange(ContentStart, ContentEnd).Text` (document range content), then fresh logical children. These are recorded separately: a readable property value must not be taken as proof of the range content. Four independent old logical-child enumerators are prepared: not started, positioned with `Current` unread, positioned with `Current` cached, and exhausted. Those preparation names describe the attempted protocol; the timeline records actual outcomes. After mutation each old enumerator receives `Current`, `MoveNext`, `Current`, `Reset`, `Current`, `MoveNext`, `Current`, in that order. Fresh post-operation snapshots follow. The parent case advances the positioned cursors twice toward the middle child before mutation. Reference identity numbers are stable within a case and assigned without reading element content.

Untouched first-write cases deliberately perform no Text, range or cursor read before the initial operation. Their derived callbacks still perform the explicitly logged observations. Derived changed callbacks log old/new values, entry/exit order, readable Text and range content. Coercion callbacks log input/result and range content, omitting the Text getter while that property is being coerced. A guard logs and suppresses recursive diagnostic reads. These instrumented public-API reads can influence subsequent observations, so their exact order is part of the experiment. No framework internals are inspected or called for behavior. WPF composes metadata callbacks; the harness does not call or replace the framework's base changed callback. Reentry sets `inner` from the derived callback handling `outer`; a nested setter exception propagates to the recorded outer operation.

`TextRange.Text` is stored without whitespace or newline normalization. Exceptions retain fully qualified and assembly qualified types, messages, HRESULTs, stacks, and inner exceptions. The corpus uses `en-US` culture and UI culture and records the original process cultures. No assumptions about empty content, callback eligibility, cursor invalidation or exception messages are encoded as expectations.

## Validation status and limits

The root compiled private copies of both the bootstrap and genuine WPF project on Linux, with zero warnings and zero errors. That compile privately selected preview SDK `11.0.100-rc.2.26504.105` to fit the available Linux toolchain; the public files retain the stable SDK 10 selection and empty build isolation files described above. This verifies compilation under that private adaptation only. **No Windows execution or Windows observations have been collected.** A Linux compile cannot establish Windows behavior or verify that the unchanged public SDK 10 command runs successfully on Windows.

The source guidance is v10.0.0; the requested runtime is 10.0.13 and must be identified by returned evidence. Source provenance and physical hashes are local evidence, not remote attestation or signature verification. Runtime implementation binaries are hashed but are not bundled as a complete runtime closure. Archives include local paths and diagnostic stacks.

RPF `ObserveChanges`, initialization/publication hooks, raw pending values, and observer-failure behavior are separate RPF extension characterizations outside this Windows-only corpus. This capture changes no product code and adds no production-coverage claim. See [SOURCE-REVIEW.md](SOURCE-REVIEW.md) for source pointers, reference hashes and the review checklist, or the [consumer instructions](../../docs/windows-run-content-capture.md) for a short handoff.

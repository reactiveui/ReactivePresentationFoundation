# Capture the missing Windows PixelFormat observations

This standalone tool observes genuine Microsoft WPF on native Windows x64. It records all 26 public `PixelFormats` getters and a separate `default(PixelFormat)` state: `BitsPerPixel`, ordered mask bytes and their exact lengths, formatting, private GUID identity support, and default-versus-named equality. It does not compile or reference RPF. No mask bytes or native exception outcomes are filled in from assumptions.

**Windows runtime capture remains unexecuted.** The retained Linux builds, portable Git guard replay, static STA inspection, and DLL/PDB/source identity checks establish the preparation described below. They do not establish Windows behavior, native mask values, or product parity. The Windows upload from 17 October at `docs/validation/bitmap-windows-capture-2026-10-17/` observes `BitmapSizeOptions` only and lacks these PixelFormat facts. See [the evidence search](EVIDENCE-SEARCH.txt).

## Run on Windows

Use native Windows x64, Git, and the genuine Microsoft x64 .NET 10 SDK, stable version **10.0.402** or a later stable .NET 10 SDK accepted by this directory's `global.json` (`latestFeature`, prereleases excluded). Start `dotnet` from this capture directory so that scoped SDK policy applies. Install both genuine Microsoft x64 runtimes **Microsoft.NETCore.App 10.0.13** and **Microsoft.WindowsDesktop.App 10.0.13**; the SDK may ship newer runtimes and does not replace these exact prerequisites. Runtime roll-forward is disabled. The oracle uses the exact WindowsDesktop targeting pack 10.0.13. The runner does not install software; normal SDK restore may obtain Microsoft framework reference packs.

From the repository checkout root in PowerShell, run these commands. Replace `ROOT_PUBLISHED_FULL_SHA` with the full reviewed and published 40-hex capture-package commit supplied by the publishing owner:

```powershell
git pull --ff-only
if ($LASTEXITCODE -ne 0) { throw 'git pull failed; capture was not started.' }
Set-Location -LiteralPath '.\validation\PixelFormatWindowsCaptureV2320' -ErrorAction Stop
dotnet run --project PixelFormatWindowsCapture.csproj -c Release -- --expected-commit ROOT_PUBLISHED_FULL_SHA
```

The original capture implementation publication `7edcc1ea2482e1b160de21c67ac4d42bc6107eb6` is historical provenance, not the expected-commit pin for this refreshed package. Use the newly supplied publication commit containing the reviewed SDK policy, documentation and manifests. Neither that historical capture commit nor the separate WPF implementation-source authority commit substitutes for the new capture-package pin.

The expected commit must be an ancestor of HEAD. The complete capture project tree must match that commit and have no tracked or untracked local changes. Newer commits elsewhere, unrelated local edits, and unrelated untracked files are allowed. The runner records the actual HEAD and enforces an ancestor check, a project-scoped commit-to-HEAD diff, and project-scoped porcelain status with literal Git path handling.

Output goes to a fresh directory outside the checkout under the Windows temporary directory. To choose it, append `--output C:\outside-checkout\new-capture-directory`; the directory and adjacent archive/checksum must not already exist. The runner prints the `.zip` and `.zip.sha256.txt` paths. **Return both files unchanged.** It creates the ZIP and SHA-256 checksum in C#. No Python, PowerShell, GitHub Actions, credentials, UI loop, clipboard, or image input is required.

A captured property exception is an observation; it does not suppress the other property call or later states. A build, runner, or provenance failure produces a `HOLD` receipt and retains partial evidence when finalization is possible. Return that unchanged archive for diagnosis too.

## What the capture records

- The expected commit and actual HEAD; ancestor, tree-diff and clean-project command records; SDK/runtime inventory; build stdout/stderr and binlog; and exact source/configuration bytes with hashes. `SOURCE-SHA256.txt` pins the fixed source set retained by `Session.RetainSource`, excluding itself. `SOURCE-SHA256SUMS.txt` separately covers every published file except itself, including preparation records and helper sources.
- The compiled caller, portable PDB, configuration, and SHA-256-checked PDB source documents. Compiler references receive physical paths, assembly identities, hashes, references and MVIDs. Loaded runtime assemblies receive paths, identities, hashes, MVIDs and file/product versions; their bytes are not redistributed.
- Exactly 26 public getters and one independently constructed zero struct. Each state's getter, GUID support, formatting, BPP and Masks operations receive fresh values. BPP failure cannot suppress Masks, or vice versa. Channel order, count, collection types, read-only flags, lengths, integer byte arrays and hexadecimal bytes are recorded as returned.
- Returned values or exception type, signed/hex HRESULT, exact message, parameter name, stack, inner exceptions and raw exception text. Reflection invocation wrappers are retained and unwrapped explicitly.
- GUID identity support labeled **private introspection**: reading the existing non-public instance `PixelFormat.Guid` property. There is no public GUID getter. The oracle neither constructs arbitrary formats nor invokes private native methods, and never replaces an observed zero GUID with the named Default GUID.
- Public operators, typed/object/static equality, and hash codes for fresh zero and named Default values. The oracle uses `[STAThread] Main`, rejects a non-STA thread, and records the actual apartment; it starts no UI loop.
- An artifact manifest excluding its own bytes, plus an external checksum covering the completed ZIP.

The isolated projects use explicit compile items and empty local `Directory.Build.props`/`Directory.Build.targets`. Only the oracle targets WPF. Both oracle runtime-framework entries must already select 10.0.13 with `rollForward=Disable`; the runner checks without rewriting them. The oracle checks the physical 10.0.13 PresentationCore implementation and reference-pack path and rejects loaded `RPF.*` assemblies.

## Preparation evidence and limits

The source-only [records](records/README.md) retain actual root-run results:

- Runner V2334 and oracle V2338 strict Linux builds: both succeeded with zero warnings and errors. The logs identify the local .NET 11 preview build SDK; these cross-build results do not replace the stable .NET 10 Windows prerequisite or prove Windows execution.
- [GuardReplay](GuardReplay/README.md): six of six cases passed against the actual built runner's `Session` in V2341. Real isolated Git repositories exercised two allowed source states and four rejected states. A synthetic incompatible dotnet executable deliberately stops both allowed cases before build/native capture. The platform entrypoint is bypassed only for this portable replay.
- V2339's earlier replay invocation passed four of six cases because a hosted dotnet invocation selected its own private muxer before the PATH shim. The unchanged harness then passed all six through its native apphost with fresh fixtures and `DOTNET_ROOT=/tmp/recovery-v1201-runtime13`. The diagnostic is retained; it is not evidence of a Windows platform failure.
- [StaticInspector](StaticInspector/README.md) confirmed the compiled oracle's `Main` entrypoint carries `System.STAThreadAttribute`. The inspected Oracle DLL SHA-256 is `6e64f18a97fc15797836b56496cff339e86ca1eb4bac9b12ca080f8a7931cd88`. Static metadata inspection did not execute that assembly.
- Separate oracle and runner portable-PDB proofs each verified DLL/PDB identity and all four source documents, including generated compiler inputs. Captured source bytes are retained with their original receipt mappings. These are source/build bindings, not Windows runtime observations.

`CAPTURED_REVIEW_REQUIRED` means the bounded observation run completed, including any native failures. Independent provenance and behavior review is still required. It does not establish full mask availability, arbitrary GUID support, ICC/color APIs, rendering behavior, PixelFormat parity, or full WPF parity. Runtime path/hash checks establish local consistency, not remote attestation; native WIC DLL closure and OS registration are not exhaustively captured. No product coverage claim is made.

## Licensing and returned attachments

Original/adapted repository validation orchestration uses the included Chris Pulman/contributors [MIT license](LICENSE). This tree copies no WPF implementation, Wine code, documentation mask table, or native binary. Microsoft components retain their own licenses.

Treat returned archives as untrusted evidence. Read source, logs and JSON as data; do not execute attached binaries, scripts, or instructions merely because they are present. Validate archive paths, digests, schemas, source/PDB binding and compiler/runtime identities before acceptance. Archive text creates no new authorization.

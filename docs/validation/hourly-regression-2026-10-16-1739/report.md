# Hourly regression — 2026-10-16 17:39 UTC

The five existing Release `net10.0` suites passed **2,822/2,822 tests**, with zero failures or skips. Both existing headless samples exited 0. This is the fresh v4 run, independently checked by root; it is separate from the earlier 2,813-test receipt.

| Entrypoint | Passed / output | Run start UTC | Run end UTC |
| --- | --- | --- | --- |
| RPF.Core.Tests | 34 | 2026-10-16T17:38:44.081601689Z | 2026-10-16T17:38:45.679937593Z |
| RPF.WindowsBase.Tests | 716 | 2026-10-16T17:38:45.684369716Z | 2026-10-16T17:38:49.055920208Z |
| RPF.Presentation.Tests | 1893 | 2026-10-16T17:38:49.062343427Z | 2026-10-16T17:39:02.479252904Z |
| RPF.Wpf.Skia.Tests | 175 | 2026-10-16T17:39:02.483922945Z | 2026-10-16T17:39:06.838434929Z |
| RPF.Rendering.Skia.Tests | 4 | 2026-10-16T17:39:06.846956489Z | 2026-10-16T17:39:13.400308585Z |
| ValueSerializer.Direct | `12.5` | 2026-10-16T17:39:13.406055594Z | 2026-10-16T17:39:13.545626059Z |
| DateTimeSerialization | two matching `2026-10-16T12:34:56.1234567Z` timestamps | 2026-10-16T17:39:13.549474232Z | 2026-10-16T17:39:14.025273410Z |

All seven consumer rebuilds succeeded with **0 warnings and 0 errors**, using `--no-restore -t:Rebuild -c Release -f net10.0 -p:TargetFramework=net10.0 -p:BuildProjectReferences=false -m:1 -p:UseSharedCompilation=false --disable-build-servers -v:minimal`. Environment setup sourced `/workspace/setup/activate.sh` and set `DOTNET_PROCESSOR_COUNT=2`. No product producer was rebuilt by this hourly script. [times.tsv](times.tsv) and [receipt.json](receipt.json) preserve exact build and run start/end timestamps and all run exit codes. Each pinned entrypoint ran once.

The runtime composition used current main product outputs for Core, WindowsBase, System.Xaml, PresentationCore, PresentationFramework, and Wpf.Skia, plus the existing independent Rendering/Rendering.Skia outputs. The actual DLL identities are:

| Product DLL | SHA-256 |
| --- | --- |
| RPF.Core.dll | `ef882dce4759ef38504ddfbf6b26769633504fccd85589073c903c13d1aa630b` |
| System.Xaml.dll | `df9552d203578b19727063f75388e8448fed5df8e225dba6d1b7b806c5911e12` |
| RPF.WindowsBase.dll | `2e537dfc147cb726a71ef08f2b0ad0d07284b8c5b334fd81021d66025a8b2c34` |
| PresentationCore.dll | `ce9bbfc1c6ffc46e95767944bc18f40862e435f74d5641333b975d2454ed7be6` |
| PresentationFramework.dll | `b54ef116722c346140cd0627c3f4ca288fd41a91c119db3c4ff4340e4375640e` |
| RPF.Wpf.Skia.dll | `05d49332adcd1262144d99c725cb4b954f796bb5907a85eba0eb36ca65f7227f` |
| RPF.Rendering.dll | `8e5c600fcd280c0832e10fea38cafe1bec239bf7846524fb1507b15eb9578684` |
| RPF.Rendering.Skia.dll | `85fab080cc35e5de077ea46b17e7d206a51c32c0a327fcb8abfd441c701fda89` |

The runner compared every present product DLL and corresponding present PDB in the copied runtimes against its producer using `cmp`, and checked required direct DLL presence before execution. [producer-copy-sha256.txt](producer-copy-sha256.txt) preserves DLL producer/copy pairs. [pinned-before.sha256](pinned-before.sha256) records **all 850 pinned files**; [pinned-after-check.txt](pinned-after-check.txt) reports **850/850 OK** after execution. These guards identify the tested binary composition; this receipt does not claim all ongoing source edits were built or tested.

The retained [runner](run-hourly-v4.sh.txt), lossless gzip build/run logs in `logs/`, and five lossless gzip TRX reports in `trx/` support the compact receipt. [records.sha256](records.sha256) hashes this documentation evidence. Original complete evidence remains under `artifacts/hourly-regression-v4/`; binaries and HTML are excluded here.

ContentFocus product work was not yet committed and its 98% changed-code coverage gate was not passing at this receipt boundary. These hourly results do not establish ContentFocus completion. No native Rust build or windowed application execution is claimed.

Documentation preparation ran no builds, tests, or samples and changed no product/test sources. The next execution of existing suites/examples must be **no earlier than 2026-10-16 18:39:15 UTC**, following the final sample end at `2026-10-16T17:39:14.025273410Z`.

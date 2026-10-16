# Hourly regression — 2026-10-16 18:45 UTC

The five existing Release `net10.0` suites executed **2,822 tests: 2,821 passed, 1 failed, 0 skipped**. Both existing headless samples exited 0. This v5 run preserves the failure; the subsequent focused correction described below is separate evidence and is not a full-suite rerun.

| Entrypoint | Passed / total or output | Exit | Run start UTC | Run end UTC |
| --- | --- | --- | --- | --- |
| RPF.Core.Tests | 34 / 34 | 0 | 2026-10-16T18:45:17.635859035Z | 2026-10-16T18:45:19.168518812Z |
| RPF.WindowsBase.Tests | 716 / 716 | 0 | 2026-10-16T18:45:19.173253859Z | 2026-10-16T18:45:22.458343376Z |
| RPF.Presentation.Tests | 1892 / 1893 | 2 | 2026-10-16T18:45:22.462939378Z | 2026-10-16T18:45:36.265182210Z |
| RPF.Wpf.Skia.Tests | 175 / 175 | 0 | 2026-10-16T18:45:36.269438876Z | 2026-10-16T18:45:39.811348079Z |
| RPF.Rendering.Skia.Tests | 4 / 4 | 0 | 2026-10-16T18:45:39.818095817Z | 2026-10-16T18:45:41.151365980Z |
| ValueSerializer.Direct | `12.5` | 0 | 2026-10-16T18:45:41.153844632Z | 2026-10-16T18:45:41.211363362Z |
| DateTimeSerialization | two matching `2026-10-16T12:34:56.1234567Z` timestamps | 0 | 2026-10-16T18:45:41.214263083Z | 2026-10-16T18:45:41.263146285Z |

The sole failure was `GridTests.ConstraintsAndOwnershipAreValidated`, at the stale assertion `Assert.That(default(GridLength).IsAbsolute).IsTrue()` in `GridTests.cs:140`. The canonical default is Auto, with `Value == 1D` and `IsAbsolute == false`. The test section was subsequently corrected to assert those three properties. Root independently ran that modified case alone through the original source linked into [GridDefaultBaseline](../../../validation/GridDefaultBaseline/README.md): **1 passed, 0 failed, 0 skipped**. Its compressed log and 29/29 unchanged DLL-input guards are retained there. The [Presentation run log](logs/RPF.Presentation.Tests-run.log.gz) and [TRX](trx/RPF.Presentation.Tests_net10.0_x64.trx.gz) continue to record the original hourly failure. **No full-suite rerun after the correction is claimed.**

All seven consumer rebuilds succeeded with **0 warnings and 0 errors**, using `--no-restore -t:Rebuild -c Release -f net10.0 -p:TargetFramework=net10.0 -p:BuildProjectReferences=false -m:1 -p:UseSharedCompilation=false --disable-build-servers -v:minimal`. Environment setup sourced `/workspace/setup/activate.sh` and set `DOTNET_PROCESSOR_COUNT=2`. The runner rebuilt no product producers. [times.tsv](times.tsv) and [receipt.json](receipt.json) preserve exact build/run times and exit codes. Each existing entrypoint ran once.

The runtime composition used the current product outputs for Core, WindowsBase, System.Xaml, PresentationCore, PresentationFramework, and Wpf.Skia, plus the existing independent Rendering/Rendering.Skia outputs. The tested DLL identities were:

| Product DLL | SHA-256 |
| --- | --- |
| RPF.Core.dll | `ef882dce4759ef38504ddfbf6b26769633504fccd85589073c903c13d1aa630b` |
| System.Xaml.dll | `42ff502ebfe282f3159a77b5badad6a6002f225900c7d0cd651debac4439daaf` |
| RPF.WindowsBase.dll | `6c7286693247b764c9991244921a9eab9927bf1262948e54717c9a0928976b49` |
| PresentationCore.dll | `f4ba3b31bec077c7eab1c296eb5a17b344902f6d39546a2cfe723023aad523b1` |
| PresentationFramework.dll | `faf347a65a1d712f7915adf2b8a809c6119d400b4e562fcceb72a26430aa8e19` |
| RPF.Wpf.Skia.dll | `858f7847ae0064eec7f62ecb7ba5223771e8a6b6e11b149557e26ebb6b2b17ec` |
| RPF.Rendering.dll | `8e5c600fcd280c0832e10fea38cafe1bec239bf7846524fb1507b15eb9578684` |
| RPF.Rendering.Skia.dll | `85fab080cc35e5de077ea46b17e7d206a51c32c0a327fcb8abfd441c701fda89` |

The runner compared every present product DLL and corresponding present PDB in copied runtimes with its producer using `cmp`, and checked required direct DLL presence before execution. [producer-copy-sha256.txt](producer-copy-sha256.txt) retains the producer/copied DLL identities. [pinned-before.sha256](pinned-before.sha256) contains all **850 pinned files**, and [pinned-after-check.txt](pinned-after-check.txt) contains **850/850 OK** after execution. These guards identify the tested binary composition without asserting that every ongoing source edit was built.

The retained [runner](run-hourly-v5.sh.txt), 14 lossless gzip build/run logs in `logs/`, and five lossless gzip TRX reports in `trx/` support this receipt. [records.sha256](records.sha256) hashes the retained evidence. Original evidence remains under `artifacts/hourly-regression-v5/`; binaries, intermediate outputs, and HTML are excluded here. The [17:39 receipt](../hourly-regression-2026-10-16-1739/report.md) remains the earlier, separate successful run.

Documentation preparation ran no builds, tests, or samples and changed no product/test sources. No native Rust build or windowed application execution is claimed. The next execution of existing suites/examples must be **no earlier than 2026-10-16 19:45:42 UTC**, following the final sample end at `2026-10-16T18:45:41.263146285Z`.

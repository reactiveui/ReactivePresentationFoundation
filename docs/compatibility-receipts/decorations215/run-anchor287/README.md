# Run split callback and live-anchor receipt

Diagnostic build, test, format and MCP logs are stored losslessly in `evidence.zip`; `evidence-manifest.tsv` records their original names, lengths and SHA-256 values. Every member was read back and verified before removing its untracked loose copy. References to diagnostic log names below identify archive members. The common C# source/projects, current counts, final identities and WPF/RPF/native traces remain loose.

Windows x64, 2026-10-24. Six direct cases compare native Microsoft WPF with RPF: InsertLineBreak, InsertParagraphBreak, and Run(string, TextPointer), each with a successful or throwing original Run.Text callback. The common WindowsOracle.cs is copied to scratch outside repository imports. WindowsOracle.csproj uses the installed Microsoft WPF runtime; RpfOracle.csproj selects the raw nine-DLL RPF framework directory.

The two 24-line traces windows-oracle.txt and rpf-oracle.txt are byte-identical: SHA256 4BC0AD5531DE499EC341E3D6DED856F752F2F1B61B3C1A1B3E660C523CF21357. In every callback the original Run is ab and the attached trailing Run is cd; the left/right anchors read b/d and both gravities at the split remain in their respective Run. A callback exception stops the outer insertion/split while retaining both connected Runs. A later insertion through the right anchor changes the trailing Run to c!d.

The fix journals surviving anchors against the original topology, attaches the trailing Run without publication, and truncates the original while both surviving ranges are connected. Parent publication follows truncation; local publication failures preserve the first exception. It does not promise rollback of an entire edit or implement range constructors.

## Managed validation

Strict fresh Presentation tests and dependency builds for net10.0 and net11.0 pass with zero warnings/errors. The five disjoint cohorts pass 2687 cases per TFM (5374 executions), zero failures/skips: core 1971, documents 382, focused existing 309, isolated implicit style 19, and new Run anchor 6. Existing cohort filters are in ../atomic286/managed-test-filters.json. The new filter is /*/*/TextBlockRunSplitAnchorTests/*. Extra focused 92-case execution overlaps these totals and is not added again.

The identical net10 test DLL (SHA256 C7E8A8C31F9DCF217BD7C38CC5A259C6C23F857C50322EF607A71C65F9AFFA4D) fails all six cases against the frozen pre-fix PresentationFramework (SHA256 D36F9D3FF9760592A33974B30751D15DC7AEA0DEC57EFAF006EC5DAC82571EF1), exit 2. It passes all six against corrected PresentationFramework (SHA256 EE866799112C1CF3361E60B65418FF967F98518550FB8A32E2C25B77A1F93B08). final-assembly-identities.txt and baseline-tests-frozen-final.txt retain hashes and actual red execution status. The baseline was built from the starting source at commit 7229ce157ab3b7f5c18c86e884e88d007fabf25c, before the three production files were edited. The test changes are additional uncommitted source during that baseline build.

Initial strict test builds surfaced ordinary analyzer errors. The final test source fixes them without suppressions; interim logs are diagnostic history and not acceptance evidence.

The required Mtpunittest MCP server was used to inspect merged repository coverage. It exposes coverage inspection but no test runner, so tests execute directly through their Microsoft.Testing.Platform DLL. Its aggregate includes historical reports and is not current patch coverage. No new coverage percentage is claimed. Reactive Memory tools are absent from the session inventory; its local skill was read, and no unavailable call was fabricated.

## Reproduction

Build tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj with dotnet build -f <net10.0|net11.0> -p:RPFPlatformTargetFrameworks=<same> -m:1 -nr:false. Execute dotnet tests/RPF.Presentation.Tests/bin/Debug/<TFM>/RPF.Presentation.Tests.dll --treenode-filter <filter> --progress off --no-ansi, using each PF filter from atomic286 plus the six-case new filter. Each test is TUnit with awaited TUnit assertions.

Copy WindowsOracle.cs and the chosen project outside the repository. Run dotnet run --project WindowsOracle.csproj -c Release for Microsoft WPF. Run dotnet run --project RpfOracle.csproj -c Release -p:FrameworkDllDirectory=<absolute raw framework DLL directory> for RPF. RpfOracle.csproj pins its package dependencies. WPF oracle coverage is the installed net10 WindowsDesktop runtime; the managed RPF tests cover both net10 and net11.

This scoped result does not establish full WPF API/metadata/rendering parity or full native AOT support. Range constructors and the queue's broader remaining actions remain outstanding.

## Scoped Linux native execution

The identical WindowsOracle.cs source publishes and runs with linux-x64 NativeAOT on the existing RPF-Fedora45 validation distro as user rpf. The fresh reproducibility distro was not modified. linux-verify.sh records the commands: overlay only the three changed Documents sources into /root/rpf-cleanup-validation, build PresentationFramework Release/net10 with existing reference outputs, and publish the raw-DLL consumer outside the repository. The isolated tree starts from the parent's f029 baseline plus its previously validated cleanup overlay; this is a scoped operational overlay and not a claim that every current Windows framework source was rebuilt on Linux.

The Linux product build has zero warnings/errors. Publication succeeds and the native executable exits 0; all six case traces match the Windows WPF oracle exactly (the first 24 lines, before the separately recorded exit status). Native publication retains four IL2104 assembly trim warnings (WindowsBase, PresentationFramework, PresentationCore, System.Xaml) and one IL3053 AOT analysis warning (System.Xaml). They were not suppressed. linux-native-identities.txt records the exact native executable, framework and common source/project hashes. This proves operational native execution of these six text-edit cases with known analysis warnings; it does not establish warning-free or complete framework AOT support.

Scoped dotnet format whitespace --verify-no-changes checks pass for the three production files and the new TUnit test file. The final test source normalized its line endings after the original cohort executions; final test builds, all five cohort repeats per TFM, and the identical-DLL six-case red/green repeats retain the final assembly identities.

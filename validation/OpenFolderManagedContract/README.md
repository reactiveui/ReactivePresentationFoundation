# OpenFolderDialog managed contract characterization

The two executables compile the same TUnit test source against genuine WPF and the source RPF project. The WPF executable pins both runtime frameworks to **11.0.0**, disables patch selection and disables roll-forward. The RPF executable targets portable .NET 11.

Eight tests exercise caller-supplied names (empty, ordinary, whitespace, Unicode/percent and embedded NUL), preservation across option changes, defensive snapshots, lexical safe-name handling of parent components and trailing separators, replacement of custom-place collections on repeated reset, retained application tags and clearing names without changing prior snapshots. Every assertion uses TUnit.

These are public managed API observations. The embedded-NUL test does not submit the name to a native chooser. No chooser, callback transaction, Windows Shell, GTK, macOS backend, Native AOT, package boundary or complete API parity is established by this fixture.

Build each project with its own `--artifacts-path`, `-m:1`, `-p:BuildInParallel=false` and `-p:UseSharedCompilation=false`. For the RPF build, also set separate `RPFWpfGeneratorRoot` and `RPFShadowGeneratorRoot` directories. Run the resulting DLL with `--results-directory <directory> --report-trx`. The RPF fixture additionally supports `--coverage --coverage-output-format cobertura`.

On 2026-11-11 the repository's central System.Windows.Extensions version was 11.0.0 while its official-input target still required the reviewed 10.0.13 archive and hash. RPF source verification used `-p:PkgSystem_Windows_Extensions=C:/Users/chris/.nuget/packages/system.windows.extensions/10.0.13`, retaining the target's archive/DLL hash checks. This is a local reviewed-input override; it does not verify that the central package configuration builds without an override.

The Windows WPF oracle built with zero warnings/errors and passed 8/8 tests, with zero skips. Its exact-runtime receipt is the generated `Wpf.runtimeconfig.json` and its TRX records the cases. Local evidence is under `C:/Temp/rpf-folder-contract-3bc-wpf`.

The final RPF source build passed with zero warnings/errors. The same eight tests passed on Windows (.NET 11.0.0) and Fedora 45 WSL (.NET 11.0.0-rc.3.26522.148), with zero skips. Fedora executed copies of the Windows-built portable DLLs; only its copied `Rpf.runtimeconfig.json` framework version was changed to the installed RC runtime. An initial `--fx-version` launch failed because the test controller's child process still read the stable-runtime configuration; that failed launch is not counted as a test run. This is runtime execution on Fedora, not a fresh Fedora source compilation or stable .NET 11 Fedora verification.

RPF evidence is under `C:/Temp/rpf-folder-contract-3bc-rpf` (`windows-results`, `fedora-results`, and `fedora-bin`). The final source build log is `C:/Temp/rpf-folder-contract-3bc-rpf-final-build.log`. Mtpunittestmcp inspected the Windows Cobertura report: `OpenFolderDialog` has 9/62 executable lines and 11/40 branch paths covered by this deliberately public-only fixture. Getters, the name setter and reset were exercised; callback/native paths were not. The WPF coverage report contains no instrumented packages, so it supplies no official-framework coverage measurement.

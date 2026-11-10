# ResourceDictionary finite hardlink oracle

On Windows, run `dotnet run tools/RunIsolatedValidation.cs -- alias Oracle` from the repository root. The isolated TUnit executable pins genuine WPF to Windows Desktop 10.0.13 with roll-forward disabled. The runner creates an empty source file and a hardlink under `sub`, then the test writes XAML through the first path. It creates a separate terminating dictionary under `sub/sub`, initializes WPF's XAML converter, loads the first file, and asserts that the terminal resource is found.

Both first paths address the same physical file, but their relative `Source` resolves against different lexical base paths. The successful load demonstrates that repeating file identity does not by itself imply a source cycle. The script leaves its uniquely named temporary fixture in place. This test does not exercise symbolic links, infinite recursion, or other operating systems.

## RPF comparison

The separate `validation/FiniteAliasRpf` project compiles the same TUnit source against RPF. Run `dotnet run tools/RunIsolatedValidation.cs -- alias Rpf` on Windows or `bash validation/FiniteAliasRpf/Run.sh` on Linux. These runners create a fresh hardlink fixture and leave it in the temporary directory. RPF's Windows and Linux build artifacts are kept separately under `validation/FiniteAliasRpf`; neither shares WPF's output or framework references. The fixture requires a filesystem that supports hardlinks.

On 2026-11-05, the shared test passed on Windows against genuine WPF 10.0.13 and against RPF (one test in each run). On Fedora 45, the Windows-built portable RPF test executable also passed with .NET 10.0.13. A fresh Fedora build did not complete: its repository status check stalled on the Windows-mounted filesystem, so the Fedora compilation remains unverified.

To repeat the Fedora runtime check using the Windows-built output, run from the repository root after the Windows RPF script:

```bash
directory=$(mktemp -d /tmp/rpf-finite-alias-runtime-XXXXXXXX)
mkdir -p "$directory/sub/sub"
touch "$directory/dict.xaml"
ln "$directory/dict.xaml" "$directory/sub/dict.xaml"
export RPF_ALIAS_DIRECTORY="$directory"
dotnet validation/FiniteAliasRpf/artifacts-windows/bin/FiniteAliasRpf/release/FiniteAliasRpf.dll --minimum-expected-tests 1
```

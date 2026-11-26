# File dialog safe names with null elements

WPF 11 returns an empty safe name when a selected item name is null, while
preserving the selected-name array. Its [FileDialog implementation](https://github.com/dotnet/wpf/blob/v11.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/Microsoft/Win32/FileDialog.cs)
applies this rule to both `SafeFileName` and `SafeFileNames`.

The shared TUnit fixture injects a result array containing one null and one
ordinary path into `OpenFileDialog` and `SaveFileDialog`, with null in each
position. It checks both safe-name properties, ordering and defensive copies
without changing the original names. This deliberately exercises internal
result state; it does not claim that a particular native chooser produces a
null element.

On 26 November 2026, all four cases passed on Windows against genuine WPF
11.0.0 and a fresh RPF .NET 11 source build, with zero skips. On Fedora 45
WSL2, a preserved pre-fix source-built RPF assembly failed all four cases
because a safe name was null; the fixed source build passed all four. Builds
completed without warnings or errors. The test source and relevant production
source matched their PDB checksums, and the runtime PresentationFramework
copies matched the source-build outputs.

The file chooser workspace displays the first safe name and the full safe-name
list. The report formatter's four focused tests passed on both Windows and
Fedora; all 41 Dashboard tests passed on Windows. No full showcase UI run or
native null-result interaction was performed for this change. macOS remains
unverified.

Evidence is under `C:/Temp/rpf-null-safe-win-20261126`,
`C:/Temp/rpf-safe-name-dashboard-tests`, and
`/home/rpf/filedialog-null-safe-55d-20261126`.

# Null folder-name projection

`Shared/OpenFolderNullSafeNameTests.cs` compares mixed two-element selections
with a null name first or last. The fixture injects the already materialized
selection into each implementation's private selection field, explicitly
requiring exactly one matching field. Existing synthetic Shell callback tests
separately establish that a successful null display-name pointer can produce
a null selected name; this fixture does not exercise mixed native enumeration.

Genuine WPF 11.0.0 preserves the null element in `FolderNames` and returns null
from `FolderName` when that element is first. `SafeFolderName` and
`SafeFolderNames` project null to an empty string, preserve the other path's
final component, and expose independent safe-name arrays. Current RPF agrees;
this investigation found no production discrepancy and changes no production
code or parity inventory entry. Paths are constructed using the host separator.

Both cases passed without skips against WPF 11.0.0 on Windows on 26 November
2026. The focused filter is `/*/*/OpenFolderNullSafeNameTests/*`.

The same two cases passed on RPF on Windows and Fedora 45 WSL with .NET
11.0.0. RPF and its project dependencies were built from the current Windows
worktree with `C:/Temp/rpf-dotnet-11-ga/dotnet.exe`, setting `DOTNET_HOST_PATH`
to that host and passing `-p:RuntimeFrameworkVersion=11.0.0`
`-p:RollForward=Disable -p:UseSharedCompilation=false`; the build reported zero
warnings and errors. Fedora executed those portable Windows-built assemblies
using `/opt/rpf/dotnet/dotnet`; this was not a separate Linux source build.
The built and test-output `PresentationFramework.dll` SHA256 values both were
`064E0A25AAE85F144ED91BDE835CAFCB11238C086DBD478EE4A20AC9B0D2989B`.
Mtpunittestmcp inspected `C:/Temp/rpf-null-safe-names-coverage.cobertura.xml`:
both safe-name getters had full line and branch coverage for this narrow
fixture, while `OpenFolderDialog` overall had only 4/64 lines and 7/40 branches.

This managed, reflection-based characterization does not verify native chooser
presentation, Shell reference counting, acceptance, history, macOS, or Native
AOT. Reflection here is test infrastructure, not a production dependency.

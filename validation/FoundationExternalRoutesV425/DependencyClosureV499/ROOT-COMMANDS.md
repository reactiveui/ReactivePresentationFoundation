# Root-only next commands

Root has now downloaded both actual official 10.0.13 archives into `/tmp/foundation-portable-v501`. `supplemental-packages.json` pins their measured SHA256 plus extracted nuspec bytes, and selects arrays containing all three Drawing DLLs plus Events in each role. The older acquisition/template instructions below are retained for reproducibility; use the populated supplemental JSON for the next invocation. Archive membership was inspected as ZIP data; DLL metadata inspection and execution remain root-only. Drawing dependencies are Windows-only. Actual nuspec net8/net9/net10 groups require SystemEvents 10.0.13.


This utility is source only. Root reviews before compiling. V473 remains untouched.
The two URLs below are candidates; any HTTP error is a blocker, not permission to
substitute an unreviewed version. Download only from official NuGet flatcontainer:

```bash
mkdir /tmp/foundation-dependency-v499-downloads
curl --fail --location --proto '=https' https://api.nuget.org/v3-flatcontainer/system.drawing.common/10.0.13/system.drawing.common.10.0.13.nupkg --output /tmp/foundation-dependency-v499-downloads/system.drawing.common.10.0.13.nupkg
curl --fail --location --proto '=https' https://api.nuget.org/v3-flatcontainer/microsoft.win32.systemevents/10.0.13/microsoft.win32.systemevents.10.0.13.nupkg --output /tmp/foundation-dependency-v499-downloads/microsoft.win32.systemevents.10.0.13.nupkg
```

Root may fetch each same URL plus `.sha512`, decode the Base64 and compare with
SHA512(archive) before accepting. Record SHA256 of the actual archive and its sole
nuspec. Do not fill template hashes using a package-version guess. This read-only
archive inspection prints required metadata without extracting/running PE files:

```bash
sha256sum /tmp/foundation-dependency-v499-downloads/*.nupkg
unzip -p /tmp/foundation-dependency-v499-downloads/system.drawing.common.10.0.13.nupkg System.Drawing.Common.nuspec
unzip -p /tmp/foundation-dependency-v499-downloads/microsoft.win32.systemevents.10.0.13.nupkg Microsoft.Win32.SystemEvents.nuspec
unzip -l /tmp/foundation-dependency-v499-downloads/system.drawing.common.10.0.13.nupkg
unzip -l /tmp/foundation-dependency-v499-downloads/microsoft.win32.systemevents.10.0.13.nupkg
```

Copy `supplemental-packages.TEMPLATE.json` to an authenticated root input JSON.
Fill actual archive/nuspec paths and hashes, and all eight exact case-sensitive
Entries arrays (one or more DLL paths per role) for each selected package. Inspect actual nuspec dependencies:
SystemEvents is a candidate until Drawing.Common confirms its dependency group.
Add any further official package inputs using the same shape. Do not label an
unprovided ref asset as present. Do not infer Windows runtime path existence.
Root metadata inspection must confirm selected asset refs and route definitions.

Then, from `/workspace/ReactivePresentationFoundation`:

```bash
/workspace/toolchains/dotnet/dotnet build validation/FoundationExternalRoutesV425/DependencyClosureV499/Manifest.csproj -c Release -o /tmp/foundation-manifest-v499-bin -bl:/tmp/foundation-manifest-v499-build.binlog
/workspace/toolchains/dotnet/dotnet /tmp/foundation-manifest-v499-bin/Manifest.dll /workspace/ReactivePresentationFoundation /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/WindowsBase.dll /workspace/ReactivePresentationFoundation/validation/FoundationStageBReadinessV403/remaining-25.tsv /tmp/foundation-manifest-v499-inputs /workspace/ReactivePresentationFoundation/validation/FoundationExternalRoutesV425/DependencyClosureV499/framework-selection.json /workspace/ReactivePresentationFoundation/validation/FoundationExternalRoutesV425/DependencyClosureV499/supplemental-packages.json
/workspace/toolchains/dotnet/dotnet /tmp/foundation-routes-v457-fixed/probe/RPF.Validation.FoundationExternalRoutesV425.dll probe /tmp/foundation-manifest-v499-inputs/reviewed-pins.json /tmp/foundation-routes-v499.json
```

Root verifies the existing probe path before use. Fresh output directory is
required. A failed partial directory is evidence and must not be silently reused.
The supplemental selection file hash is recorded in each oracle selection file.
Canonical oracle metadata selection remains distinct from a product compiler
invocation. Net11 exact v10/v11 dependencies remain blockers even if 25 routes pass.

## V540 source-only exact eight-package candidate

Use `supplemental-packages-v540.json` with the same six-argument utility. This
contains Drawing/Events plus Immutable/Nrbf/Metadata, each selected per net8/net9/
net10 and explicitly net10 for net11. Root supplied the official archives in
`/tmp/foundation-portable-v537`; only ZIP names and nuspec text were inspected
while preparing source. Candidate packages enter the graph before framework
recursion. An existing framework reference to a different assembly version still
produces an exact dependency blocker; no version unification waiver is added.

```bash
/workspace/toolchains/dotnet/dotnet build validation/FoundationExternalRoutesV425/DependencyClosureV499/Manifest.csproj -c Release -o /tmp/foundation-manifest-v540-bin -bl:/tmp/foundation-manifest-v540-build.binlog
/workspace/toolchains/dotnet/dotnet /tmp/foundation-manifest-v540-bin/Manifest.dll /workspace/ReactivePresentationFoundation /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/WindowsBase.dll /workspace/ReactivePresentationFoundation/validation/FoundationStageBReadinessV403/remaining-25.tsv /tmp/foundation-manifest-v540-inputs /workspace/ReactivePresentationFoundation/validation/FoundationExternalRoutesV425/DependencyClosureV499/framework-selection.json /workspace/ReactivePresentationFoundation/validation/FoundationExternalRoutesV425/DependencyClosureV499/supplemental-packages-v540.json
/workspace/toolchains/dotnet/dotnet build validation/FoundationExternalRoutesV425/Probe/Probe.csproj -c Release -o /tmp/foundation-routes-v540-probe -bl:/tmp/foundation-routes-v540-build.binlog
/workspace/toolchains/dotnet/dotnet /tmp/foundation-routes-v540-probe/RPF.Validation.FoundationExternalRoutesV425.dll package-controls /tmp/foundation-manifest-v540-inputs/reviewed-pins.json /tmp/foundation-v540-package-controls.json
/workspace/toolchains/dotnet/dotnet /tmp/foundation-routes-v540-probe/RPF.Validation.FoundationExternalRoutesV425.dll probe /tmp/foundation-manifest-v540-inputs/reviewed-pins.json /tmp/foundation-routes-v540.json
```

These commands are proposed for root, not executed here. Inspect observations and
retain exact blockers even when profile controls pass. Net11 v10/v11 closure is
held. No actual product package migration or deployment is claimed.

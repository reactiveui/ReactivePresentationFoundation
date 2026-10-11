# Stage a reviewed Servo native distribution

Run the [Servo engine builder](../tools/BuildServoEngine.cs) first. Prepare a separate input directory for each target, using `win-x64` on Windows and `linux-x64` or `linux-arm64` on Linux. Place `servo_capi.dll` or `libservo_capi.so` at the input root. Copy the required runtime libraries, plugins, plugin scanner and other redistributable files into the paths they should occupy relative to the application. Use the exact engine configuration and GStreamer build you reviewed. A library needed by the OS loader may belong beside the engine while a dynamically discovered plugin may belong in a nested directory.

Include these configuration-specific records in the input directory.

- `notices/PROVENANCE.md` records the OS and architecture, engine and dependency versions, build options, source references, dependency audit and runtime smoke-test evidence. Identify dependencies intentionally supplied by the target OS.
- `notices/LICENSES.md` identifies the conditions and location of notices, license texts, and any source or offer required by the exact redistributed configuration. Put the actual notice and license files under `notices/` and list each in the inventory.

Prepare and review a UTF-8 `inventory.tsv` with one SHA-256 hex digest, one literal tab, and one input-relative path per line. Use forward slashes and letters, digits, underscores, hyphens and interior dots in each path segment. Empty lines and lines beginning with `#` are allowed. Include the engine, every dependency file, and both required notices. For example, a Windows inventory can contain rows ending in `servo_capi.dll`, `libEGL.dll`, `lib/gstreamer-1.0/gstexample.dll`, `notices/PROVENANCE.md`, and `notices/LICENSES.md`. These paths are illustrative. Derive the file list and hashes from your reviewed build.

Run the .NET file-based packager from the repository root, using a new output directory under an existing parent.

```powershell
dotnet run --file tools/PackageServoDistribution.cs -- win-x64 ./reviewed-win-x64 ./win-x64.inventory.tsv ./servo-dist-win-x64
```

```bash
dotnet run --file tools/PackageServoDistribution.cs -- linux-x64 ./reviewed-linux-x64 ./linux-x64.inventory.tsv ./servo-dist-linux-x64
```

For a Linux ARM64 target, substitute `linux-arm64` and the corresponding reviewed input, inventory, and output paths. Build and verify the native engine on an ARM64 host; staging an inventory on another architecture does not verify that the binaries run on the target.

On Fedora, use real regular files with the required loader names and scanner execute permissions. Resolve any required distro symlink aliases into separately reviewed regular files in the input tree. The Linux run carries executable bits into the staged distribution. Keep the output together when transferring it and use an archive format that preserves Unix modes.

The tool validates paths and staged file digests, requires both notices, and emits the reviewed inventory and an import next to the staged assets. A failed run leaves the destination absent. The tool packages the supplied inventory. Dependency discovery, binary architecture checking, runtime feature coverage, and license review belong to the release process. Before distributing each RID, audit both loader dependencies and dynamically discovered plugins and smoke-test the published app in a clean environment using the intended deployment setup.

## Consume with the RPF SDK

Set an explicit `RuntimeIdentifier` before importing `ServoDistribution.props` in the portable RPF SDK application project. Import one distribution per selected RID.

```xml
<PropertyGroup>
  <RuntimeIdentifier>win-x64</RuntimeIdentifier>
</PropertyGroup>
<Import Project="../servo-dist-win-x64/ServoDistribution.props" />
```

The generated import opts into Servo staging and provides each dependency's destination to the SDK. The publish operation copies engine and tree files into the app output and the notice tree into `licenses/optional-native/`. Keep the published directories together. Configure runtime discovery for the reviewed GStreamer configuration, including its private plugin directory and scanner path where required, before Servo starts. Check discovery and playback from the publish directory on each target host.

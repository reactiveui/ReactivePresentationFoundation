# XDG environment override home handling

When GLib has no configured value for an XDG-backed known folder, RPF's native
environment override must apply the same disabled-directory rule as a configured
GLib value. The [XDG convention](https://wiki.freedesktop.org/Software/xdg-user-dirs/)
disables a directory by pointing it at the home directory. Previously an absolute
environment override bypassed this check and installed Home as a custom place.
Using an environment override when GLib has no configured value is an RPF
fallback; the XDG rule is applied consistently to both sources.

The production resolver now shares the configured-value check. TUnit covers all
six mapped identifiers with home, a trailing separator, home/., an independent
absolute path, invalid absolute bytes, relative overrides, and GLib precedence.
The six newly added home cases failed before the production change on Windows.
Afterward the Windows managed subset passed 19 cases with two Linux/opt-in skips;
Fedora 45 managed and strict Native AOT subsets passed 20 cases with one opt-in
skip each.

`NativeMusicEnvironmentOverrideHonorsDisabledHome` separately uses actual GLib
and native environment lookups. It requires a fresh Linux process with an empty
configuration directory, asserts that GLib returns a null native pointer for
the configured Music directory (rather than conflating invalid UTF-8 with absence),
and verifies that the existing absolute override is equivalent to the actual
GLib home in home mode and distinct in independent mode. Both modes passed on
Fedora 45 in managed and strict Native AOT processes. Reproduce from the repo:

```sh
dotnet publish validation/FolderLinkAot -c Release -r linux-x64 \
  -p:MinVerVersionOverride=11.0.0 --artifacts-path /tmp/rpf-xdg-build \
  -o /tmp/rpf-xdg-publish
fixture=$(mktemp -d /tmp/rpf-xdg-home-XXXXXX)
mkdir -p "$fixture/config" "$fixture/home" "$fixture/independent"
for mode in home independent; do
  HOME="$fixture/home" XDG_CONFIG_HOME="$fixture/config" \
    XDG_MUSIC_DIR="$fixture/$mode" RPF_XDG_MUSIC_OVERRIDE_TEST="$mode" \
    /tmp/rpf-xdg-publish/FolderLinkAot \
    --treenode-filter '/*/*/XdgKnownFolderTests/NativeMusicEnvironmentOverrideHonorsDisabledHome'
done
```

This is Linux known-folder mapping behavior. It does not establish Windows Shell
equivalence, full OpenFolderDialog parity, native Cocoa behavior, or full-framework
Native AOT support. The WPF inventory entry remains open.

The showcase test `FolderLabHonorsMusicEnvironmentOverride` passed both cases on
isolated Xvfb/X11 and headless Weston/Wayland. It uses the actual Music preset,
checks installed GTK shortcuts, and cancels the chooser. The framework assembly
was built on Windows with the .NET 11 GA host, `RuntimeFrameworkVersion=11.0.0`,
`RollForward=Disable` and `UseSharedCompilation=false`, reusing the existing
snapshot's dependency outputs. Only `GtkKnownFolders.cs` was copied from the
workspace into that snapshot; its SHA256 matched the workspace, and the tested
`PresentationFramework.dll` matched the source build. This tests that assembly
inside the existing application closure, not a fresh full solution build.
The previous cached framework DLL was restored after each run.

With the instrumented application built as described in the parent validation
guide, run on each isolated display:

```sh
RPF_FOLDER_LAB_APP=/absolute/path/OperationsDashboard.App.dll \
  dotnet run --project tests/RPF.App.Smoke.Tests -c Release -f net11.0 -- \
  --treenode-filter '/*/*/*/FolderLabHonorsMusicEnvironmentOverride'
```

Artifacts are retained at `/home/rpf/xdg-home-override-showcase` and
`/home/rpf/xdg-home-override-showcase-x11`; coverage files are
`C:/Temp/rpf-xdg-home-showcase.cobertura.xml` and
`C:/Temp/rpf-xdg-home-showcase-x11.cobertura.xml`. Mtpunittestmcp inspected the
showcase coverage; the framework resolver was absent from that report, so it
does not supply a resolver coverage percentage.

An exploratory run of the broader existing `FolderLabOmitsInvalidHomeShortcut`
suite completed four cases without failure, then remained at `chooser-starting`
in `music-env-invalid` for over a minute. That owned run was interrupted; it is
unresolved, and the broader suite is not reported as passing. No existing test
assertions were weakened. Its application witness remains at
`/home/rpf/xdg-home-override-showcase/folder-lab-bd23cd4815ce46d89ed16c29cfb3d421.txt`,
with an interruption note at `C:/Temp/rpf-xdg-existing-case-stall.txt`.

A subsequent isolated Wayland rerun selected only `music-env-invalid` through a
temporary diagnostic wrapper that called the original test and assertions
unchanged. It passed in six seconds under a 60-second process-group timeout;
artifacts are at `/home/rpf/xdg-invalid-override-rerun`. That rerun omitted coverage
and the preceding cases. The original stall was not reproduced and its cause
remains unknown; this does not turn the interrupted broader run into a pass.

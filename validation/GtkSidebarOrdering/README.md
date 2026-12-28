# GTK sidebar ordering

Five model tests cover relationships between application shortcuts, built-in folders, mounts and bookmarks. The opt-in sixth test opens a real GTK 3 chooser, installs four shortcuts through RPF, changes desktop visibility to rebuild the sidebar, and activates the second row. It checks the displayed order and the resulting folder.

## Run on an isolated Linux display

```bash
dotnet publish validation/GtkSidebarOrdering -c Release -r linux-x64 -o artifacts/sidebar
(
  export RPF_GTK_SIDEBAR_TESTS=1 GDK_BACKEND=x11 GSETTINGS_BACKEND=memory NO_AT_BRIDGE=1
  export XDG_DATA_HOME=$(mktemp -d) XDG_STATE_HOME=$(mktemp -d) XDG_CONFIG_HOME=$(mktemp -d)
  export XDG_RUNTIME_DIR=$(mktemp -d) XDG_CACHE_HOME=$(mktemp -d)
  dbus-run-session -- xvfb-run -a artifacts/sidebar/GtkSidebarOrdering --minimum-expected-tests 6 --zero-tests-policy strict
)
```

Use an isolated Wayland compositor with `GDK_BACKEND=wayland` and its own `WAYLAND_DISPLAY` and `XDG_RUNTIME_DIR` to repeat the test without Xvfb. Check that all six tests pass with no skips. The native executable includes the production ordering callback and shortcut installer. Full RPF dialog interaction and Windows Shell identity are separate checks.

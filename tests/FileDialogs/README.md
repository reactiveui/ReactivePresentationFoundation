# FileDialogs

Checks the open, save and folder dialogs, with real GTK choosers on Linux and Shell tests on Windows.
`FocusedTests` links the dialog tests from `tests/`. `GenuineCaller` compiles against official WPF assemblies.
`SdkSwitch` and `PackageTests` check the dialogs through the packaged SDK. `AtSpiTreeProbe` reads the accessibility tree.
See [file dialogs](../../docs/controls/file-dialogs.md) for behavior and limits.

## Run it

Native tests need `RPF_FILE_DIALOG_NATIVE_TESTS=1`. Without it they skip.
**XDG** folders hold user data and settings on Linux. Use new empty folders for each run.

```sh
data=$(mktemp -d /tmp/rpf-dialog-test-XXXXXX)
state=$(mktemp -d /tmp/rpf-dialog-test-XXXXXX)
env -u WAYLAND_DISPLAY GDK_BACKEND=x11 GSETTINGS_BACKEND=memory RPF_FILE_DIALOG_NATIVE_TESTS=1 \
  TESTINGPLATFORM_TELEMETRY_OPTOUT=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 \
  XDG_DATA_HOME="$data" XDG_STATE_HOME="$state" \
  xvfb-run -a dotnet run --project tests/FileDialogs/FocusedTests/FocusedTests.csproj -c Release -f net10.0
```

Some scenarios need their own `RPF_..._TESTS=1` variable. Read the test source for the names.
Run each of those in a separate process.

A failure means a dialog result, callback order, history entry or label differs from the expected behavior.

You need GTK 3 and an X11 or Wayland display. Use [the isolated launcher](run-folder-multi-order-isolated.sh) for multi-selection checks.
`PackageTests` also needs a local package feed in `artifacts/packages`.

# GTK folder dialog Native AOT smoke test

Publishes a program with **Native AOT**, which compiles to native code before it runs.
It opens a real GTK folder chooser, rejects the first `FolderOk`, accepts the second and checks the result.

## Run it

Use a new empty folder for each XDG variable. The test refuses to start GTK otherwise.

```sh
dotnet publish validation/FileDialogs/AotSmoke/RPF.FileDialogs.AotSmoke.csproj -c Release -f net10.0 -r linux-x64 --self-contained true -o artifacts/dialog-aot -p:IlcTreatWarningsAsErrors=true
data=$(mktemp -d /tmp/rpf-dialog-test-data-XXXXXX)
state=$(mktemp -d /tmp/rpf-dialog-test-state-XXXXXX)
RPF_FILE_DIALOG_NATIVE_TESTS=1 GSETTINGS_BACKEND=memory GDK_BACKEND=x11 \
  TESTINGPLATFORM_TELEMETRY_OPTOUT=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 \
  XDG_DATA_HOME="$data" XDG_STATE_HOME="$state" \
  timeout 45s xvfb-run -a artifacts/dialog-aot/RPF.FileDialogs.AotSmoke
```

Add `-p:RPFRegisteredOnlySmoke=true` to the publish to turn the reflection fallbacks off.

A publish error means the dialog path is not safe for Native AOT. A test failure means the chooser misbehaves.

You need Linux x64, GTK 3, `xvfb-run` and the Native AOT compiler tools.

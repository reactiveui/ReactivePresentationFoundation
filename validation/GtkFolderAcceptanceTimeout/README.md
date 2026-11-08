# GTK folder acceptance timing fixture

This TUnit fixture source-links the GTK acceptance session and a simulated name entry. It checks slow and invalid filesystem validation, cancellation, superseding input, committed navigation and the timeout for an unreported native navigation. The controlled clock and worker tests do not run GTK or reproduce a slow network filesystem.

Run the managed tests with `dotnet test validation/GtkFolderAcceptanceTimeout/GtkFolderAcceptanceTimeout.csproj -c Release -p:PublishAot=false`. For a Linux Native AOT check, publish the project for `linux-x64` with `PublishAot=true`, then run the published executable. The native GTK tree-navigation scenarios require the separate isolated-display fixture in `validation/FileDialogs/FocusedTests`.

For managed coverage, pass the absolute path to `instrumentation.runsettings` using the test executable's `--coverage-settings` option; it includes the source-linked test assembly in the report.

The focused suite passed 63 tests on Windows and Linux managed runtimes and in a strict Linux x64 Native AOT publish. Native macOS behavior was not verified.

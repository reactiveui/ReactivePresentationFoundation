# SDK-switch validation fixture

This fixture builds the [showcase SDK-switch window](../../samples/OperationsDashboard/SdkSwitch/) using the same XAML and code-behind as the dashboard. Its project and `.csproj.before` differ only in the SDK declaration. The application wrapper supports the repository's startup, binding, routed-click and rendering smoke checks.

Run `dotnet run tools/Build.cs -- pack` from the repository root to prepare the local feed and resolve the SDK version. `dotnet run tools/Build.cs -- smoke` builds and runs the fixture as part of the verification matrix. For interactive use, launch the [Operations Dashboard](../../samples/OperationsDashboard/README.md) and open **SDK switch**.

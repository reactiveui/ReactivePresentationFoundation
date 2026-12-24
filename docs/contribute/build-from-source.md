# Build from source

This page shows how to build Reactive Presentation Foundation (RPF) from its source and make a local set of packages. You need this only when you change RPF itself.

## What you need

- The latest .NET 11 SDK.
- The .NET 10 runtime. The XAML compiler runs on .NET 10.
- Git.
- On Linux, the libraries listed in [Linux setup](../getting-started/linux-setup.md).

You do not need Rust or a C++ compiler. The windows, input, drawing, media and 3D layers are written in C#.

## Build the solution

Run these commands from the repository root. The first command creates the folder that holds the local packages.

```sh
mkdir -p artifacts/packages
dotnet restore RPF.slnx
dotnet build RPF.slnx -c Release --no-restore
```

To build one project, name it:

```sh
dotnet build src/RPF.PresentationFramework/RPF.PresentationFramework.csproj -c Release
```

## Make a local set of packages

The samples use RPF the way an application does: through packages. The build tool packs every RPF package into `artifacts/packages`.

```sh
dotnet run tools/Build.cs -- pack
```

The build tool has three commands:

| Command | What it does |
| --- | --- |
| `pack` | Publishes the XAML compiler and packs every RPF package |
| `verify` | Builds the solution, then builds and checks the samples and test fixtures. Add `--skip-pack` to reuse existing packages |
| `smoke` | Publishes and runs the sample applications against the existing packages |

## Run the sample application

The Operations Dashboard is the sample application. It shows the controls, layout, data binding, rich text and media features in one place. Pack the packages first, then run it:

```sh
dotnet run --project samples/OperationsDashboard/OperationsDashboard.App -c Release -f net11.0 -p:RPFBackend=Portable
```

## Build without the macOS targets

On Windows and macOS, the platform packages include macOS targets. Those targets need the .NET macOS workload. If you do not have the workload, set the environment variable `RPFWithoutAppleTargets=true` before you build. The packages you make will not run on macOS.

## Run on Linux without a display

Some commands open windows. On a Linux machine with no display, `tools/RunUnderWeston.cs` starts a private Weston compositor for one command. A compositor is the program that puts windows on the screen under Wayland.

```sh
dotnet run tools/RunUnderWeston.cs -- dotnet run tools/Build.cs -- smoke
```

## See also

- [Run the tests](run-the-tests.md)
- [Clean the repository](clean-the-repository.md)

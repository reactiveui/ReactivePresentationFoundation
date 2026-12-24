# Clean the repository

Builds, tests and benchmarks leave many output files behind. The clean-up tool removes them without touching your source.

## Preview what the tool will remove

Run the tool from the repository root. With no options it removes nothing. It reports how many files it found and their total size.

```sh
dotnet run tools/CleanUp.cs
```

Add `--verbose` to list every file:

```sh
dotnet run tools/CleanUp.cs -- --verbose
```

## Remove the files

1. Close every build, test run and editor that holds output files open.
2. Run the tool with `--apply`:

```sh
dotnet run tools/CleanUp.cs -- --apply
```

If a file is locked, the tool reports it, keeps it, and returns an error code. Close the program that holds the file, then run the tool again.

## What the tool removes

The tool looks only inside these folders: `bin`, `obj`, `TestResults`, `BenchmarkDotNet.Artifacts`, `artifacts`, `.artifacts` and `target`.

Inside those folders it removes only file types it recognizes as build output, such as compiled assemblies, symbols, test results, memory dumps, profiler traces and build logs.

## What the tool keeps

- Every file that Git tracks.
- Every file it does not recognize, even inside an output folder.
- Restored NuGet packages.
- Downloaded inputs in `artifacts/toolchains` and `artifacts/reference-wpf`.
- The `artifacts/local-linux` folder.
- The `.git` folder, nested repositories and linked folders.

The tool removes files one at a time. It never deletes a whole folder.

## Options

| Option | What it does |
| --- | --- |
| `--verbose` | Lists every file the tool found |
| `--apply` | Removes the files |
| `--root <path>` | Cleans another Git repository |

The size the tool reports is the total length of the files. The disk space you get back can differ.

To get the output files back, build again.

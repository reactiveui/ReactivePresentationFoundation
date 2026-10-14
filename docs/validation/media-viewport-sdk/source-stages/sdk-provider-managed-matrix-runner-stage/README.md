# SDK/provider managed matrix runner source stage

This is authored runner source, not a verification receipt. No runner compilation, build, test, native execution, restore, or Git operation was performed by its author. Root owns review, configuration, execution, actual counts, source admission, and any unsigned skip-CI commit.

`SdkProviderManagedMatrixRunner.cs` is a standalone NET10 file app using only the BCL. `SdkProviderManagedMatrixRunner.Project.cs` is the identical body with the six file-app directive lines and following blank line removed. The isolated project compiles only that body and bypasses repository Directory.Build imports. Neither entry point restores a target project or changes the target build's project-reference policy.

Root may copy the file app byte-for-byte to `/tmp/rpf-sdk-provider-managed-matrix-runner.cs`, compare SHA-256, and compile/run it with the explicit NET10 SDK. Invocation:

```sh
/absolute/dotnet run --file /tmp/rpf-sdk-provider-managed-matrix-runner.cs -- --config /absolute/root-owned-config.json
```

The runner's target processes execute sequentially. For every configured project/framework, it executes:

```text
<dotnet> build <project> -c Release --no-restore -p:TargetFramework=<framework> -p:TargetFrameworks=<framework> -p:TreatWarningsAsErrors=true -maxcpucount:1 -p:UseSharedCompilation=false -nr:false -v:normal
<dotnet> <root>/<project-directory>/bin/Release/<framework>/<project-name>.dll
```

Root must prepare restored assets beforehand. The runner contains no restore or test-discovery step. Builds keep normal project references and require actual exit zero, a success footer, and explicit zero warnings/errors. DLL tests require actual exit zero, the passed summary, exact configured total and succeeded counts, and zero failed/skipped. Failure stops the matrix immediately.

## Configuration API

See `config.schema.json`. Configuration is a JSON object with these fields:

| Field | Requirement |
| --- | --- |
| `root` | Existing absolute source root. |
| `dotnet` | Existing absolute executable file; symlink/reparse inputs are rejected. |
| `output` | Fresh absolute directory outside the source root. |
| `projects` | Nonempty ordered array; unique supported project paths. |
| `buildTimeoutSeconds` | Optional integer 1–7200; default 900. |
| `testTimeoutSeconds` | Optional integer 1–7200; default 900. |
| `guardFiles` | Optional array of additional absolute files to guard. |

Each `projects` entry contains `project`, an ordered nonempty unique `frameworks` array, and an `expectedCounts` object mapping each requested framework to an explicit integer 1–100000. Its key set must exactly equal `frameworks`. Unknown properties are rejected. Test counts have no defaults and are never inferred by the runner. SDK tests accept NET10/NET11; the other four supported projects accept NET8/NET9/NET10/NET11. Root may configure a subset for a diagnostic or all requested projects for the complete matrix.

## Evidence and guards

The source closure includes every file below `src`, `tests`, `tools`, `scripts`, `schema`, `native`, and `build`, excluding directories named `bin`, `obj`, `artifacts`, `target`, and `.git`. It also includes root solution files and build controls, ancestor build controls, the configuration file, the executing source file, and configured guard files. Controls include Directory.Build props/targets/rsp, Directory.Packages.props, global.json, .editorconfig, NuGet.Config, and MSBuild.rsp. Files/directories requiring traversal through a reparse point are rejected. Hashing checks size and last-write time before/after each read.

`sources.json` stores the full source hash/size map once. `matrix.json` stores its hash, count, and ordered-map digest. Every build/test records before/after closure digests and verifies exact file-set, byte-count, and hash equality against that baseline; the explicit dotnet binary is guarded too. This is interval evidence and does not claim to detect a file changed and restored between guard observations.

After each successful build, `runtime-<project>-<framework>.json` stores the actual built-DLL bundle map once. The ledger records its hash, directory, count, digest, actual test module PE machine/COR flags, assembly name/version, MVID, file hash, and managed DLL module identities. Before and after the DLL test, the entire runtime bundle is hashed and compared with its post-build baseline. The bundle guard excludes `TestResults`. Module metadata is read through PEReader; assemblies are not loaded into the runner. These identities describe the files executed and do not prove which runtime framework host resolution selected.

Each child has independently captured exact stdout/stderr bytes in fresh log files, SHA-256/byte counts, observed/retained bytes, completeness and clipping flags, actual PID/exit code, elapsed time, timeout status, parsed counts, exact argument array, and working directory. Each log retains at most 64 MiB. A clipped/incomplete log fails admission; no pass is synthesized from it. Child exit and pipe collection share the configured deadline. Timeout/collection failure attempts process-tree kill, cancellation and pipe disposal, with a five-second cleanup deadline; it preserves partial logs and fails. Process.Kill's tree semantics are the platform BCL semantics, and descendants already reparented after parent exit are outside that guarantee.

The matrix ledger is replaced atomically from a same-directory temporary file. Successful execution reports `AllRequestedStrictBuildsAndTestsPassed`; failure reports `StoppedOnFailure` with preserved step records. An admission failure before output creation prints an error and creates no receipt. No source hash, test count, pass result, native evidence, browser evidence, parity result, performance result, or release approval is embedded in this source stage.

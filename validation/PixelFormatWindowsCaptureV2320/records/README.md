# Preparation records: Linux only

These are historical root-run logs and JSON, retained unchanged from the private preparation paths below. They contain no genuine Windows runtime observations. No DLL, PDB, executable, build-output directory, or downloaded package is included. The `.source` files are exact UTF-8 compiler source bytes, not binaries or executable instructions. Public source and configuration are in the surrounding project tree.

| Public record | Original record and meaning |
| --- | --- |
| `runner-build-v2334.log` | `/tmp/pixel-format-capture-v2334-runner-build.log`; strict runner build, zero warnings/errors |
| `oracle-build-v2338.log` | `/tmp/pixel-format-capture-v2338-oracle-build.log`; strict oracle cross-build, zero warnings/errors |
| `guard-build-v2339.log` | `/tmp/pixel-capture-v2339-guard-build.log`; guard harness build |
| `guards-v2339-diagnostic/` | `/tmp/pixel-capture-v2339-guards/`; earlier hosted-muxer invocation, four of six passing; retained failure diagnosis |
| `guards-v2341/` | `/tmp/pixel-capture-v2341-guards/`; native-apphost replay, all six passing; two source states allowed to synthetic-runtime HOLD, four rejected at source gates |
| `oracle-sta-v2342.json` | `/tmp/pixel-capture-v2342-sta-receipt.json`; static PE entrypoint/STA attribute PASS |
| `oracle-pdb/identity-receipt.json` | `/tmp/pixel-capture-v2342-pdb/identity-receipt.json`; oracle DLL/PDB identity and all four source documents verified |
| `runner-pdb/identity-receipt.json` | `/tmp/pixel-capture-v2350-runner-pdb/identity-receipt.json`; runner DLL/PDB identity and all four source documents verified |
| `runner-pdb-v2350.log` | `/tmp/pixel-capture-v2350-runner-pdb.log`; stdout of the same runner identity proof |

The two builds used the local .NET 11 preview SDK identified in their logs. This records what was actually compiled on Linux; the supported Windows command requires the genuine stable x64 .NET 10 SDK and exact 10.0.13 core and desktop runtimes.

The V2339 diagnostics show two missing shim-call logs. In that run, launching `dotnet GuardTests.dll` made a hosted dotnet muxer select its private executable before the PATH shim. V2341 used the unchanged source through the native `GuardTests` apphost, fresh fixtures, and `DOTNET_ROOT=/tmp/recovery-v1201-runtime13`, obtaining six passes. Its runner hash is `fa1611f27d9b43c3cd3331bb82794540e32bc364e1efff8017216bdff163e22d`. Real Git was used; the SDK/runtime responses were deliberately synthetic. This diagnosis does not establish a Windows failure or behavior result.

The oracle static check and oracle PDB proof identify DLL SHA-256 `6e64f18a97fc15797836b56496cff339e86ca1eb4bac9b12ca080f8a7931cd88`. Each PDB proof separately checks DLL/PDB binding and all four SHA-256 source documents. The snapshots originally mapped from `/tmp/pixel-format-windows-capture-v2320` to `/tmp/pixel-capture-oracle-sources-v2342`; those paths remain in the unchanged JSON as provenance data. The public `sources/` files preserve each receipt's relative `retainedFile` names:

| Document | Oracle proof | Runner proof |
| --- | --- | --- |
| `sources/000000.source` | Exact `Oracle/Program.cs` bytes | Exact root `Program.cs` bytes |
| `sources/000001.source` | Generated `Oracle.GlobalUsings.g.cs` | Generated `PixelFormatWindowsCapture.GlobalUsings.g.cs` |
| `sources/000002.source` | Generated `.NETCoreApp,Version=v10.0.AssemblyAttributes.cs` | Same generated document for runner |
| `sources/000003.source` | Generated `Oracle.AssemblyInfo.cs` | Generated `PixelFormatWindowsCapture.AssemblyInfo.cs` |

Hashes and lengths are in the respective identity receipt. The generated sources are retained under `sources/`, without publishing `obj` directories. These records bind source/build artifacts and describe the portable guard run; Windows runtime capture and independent review remain pending. Do not execute attachment content to validate a claim.

# Packaging nested forwarder probe: V406 desktop and V420 portable-input fixtures

Observed 2026-10-17 from the retained root probe artifacts. The strict Reader rebuild and
Carrier rebuild both succeeded with zero warnings and errors after their first attempts
failed. The original failures remain preserved: Reader CA5350 at `Reader/Program.cs:121`
(SHA-1 is required by ECMA-335 public-key-token derivation), and Carrier CA1016 (assembly
version missing). Root added `[assembly: AssemblyVersion("1.0.0.0")]` in
`validation/PackagingNestedForwarderProbeV406/Carrier/Forwarders.cs`; the project has
`GenerateAssemblyInfo=false`, so the AssemblyVersion project property did not emit it.

The fixture selected the retained genuine desktop implementation
`artifacts/resource-reference-exception/oracle/System.IO.Packaging.dll` as the **compiler
reference** and the same file as the **runtime metadata input**. This is a bounded desktop
compiler-reference/runtime-metadata observation, not a portable package reference asset or
runtime selection. Reader inspected PE metadata; it did not load or execute the implementation
DLL. It compared the carrier's exports to canonical WindowsBase v10.0.13 reference metadata.

The result `artifacts/packaging-forward-probe-v406/desktop-result.json` reports
`Pass=true`, `Failures=[]`, `MigrationReceipt=false`. Its carrier has exactly four rows:

| Export | Parent | Raw attributes | Implementation |
| --- | --- | ---: | --- |
| `Package` | top-level | 2097152 (`0x00200000`) | AssemblyReference |
| `Package+PartOperation` | `Package` | 0 | ExportedType parent |
| `PackUriHelper` | top-level | 2097152 (`0x00200000`) | AssemblyReference |
| `PackUriHelper+ValidatedPartUri` | `PackUriHelper` | 0 | ExportedType parent |

The genuine compiler-reference/runtime-metadata input hash is
`787feb238f47d039109c6ebdedb665efd4f443962636a5a12adf4a0cd0d440a6` (MVID
`3da4dc38-4484-4bc5-98be-cf75320494e7`). Canonical WindowsBase reference hash is
`f1d0d54f72c01996d00c3b2705af5a43640e011b109b058430995c44c58a732c` (MVID
`0210c10e-3f40-4433-a8ae-b9ef829db0cb`). The exact pre-probe input hashes are retained in
`artifacts/packaging-forward-probe-v406/desktop-inputs-before.sha256`.

Retained fixed build log hashes:

- `reader-build-fixed.log`: `6c24ac4063f0455a981492ea5a1872a8304663cf8ca1b7a263c76c88b8daab8b`
- `desktop-carrier-build-fixed.log`: `c42682cdca1b14969cbf7c655a4323ac06bbd0887c795d787e36101dac79a26c`
- `desktop-result.json`: `b9c1aa07898ec0cd5123f8532a0213c2da815effbdf0953a07cfe6d630f3c7ce`

First-failure logs remain available as `reader-build.log` (SHA-256
`6dcfd6bf6b517a906bdec229de1e69cda5a55a1e6993b84ba0c281fc5b12ebb1`) and
`desktop-carrier-build.log` (SHA-256
`b0da628041163d6f2ed9eb8a47344b0ec021332b6b756bb5a8467ef8a13d8119`). Fixed build exit
files contain `0`; original build exit files contain `1`; `desktop-result.exit` contains
`0`. The empty stderr hash is the SHA-256 empty value.

## Root portable-input probe (V420)

Root subsequently repeated the bounded four-row probe using the `lib/net10.0` assets from
the official NuGet packages `System.IO.Packaging` 10.0.0 and
`System.Security.Permissions` 10.0.0. The former was both the compiler reference and the
runtime **metadata** input; Reader used PE metadata only and did not load or execute either
implementation. This confirms the four-row compiler mechanism with the selected portable
input for this net10.0 probe. It does not establish other target frameworks or a shipping
runtime closure. The archive under `evidence-v420/` retains raw result JSON, concise build
logs and exits, nuspecs, input/archive hashes, and the signature-verification output.

`portable-result.json` passed (`Pass=true`, no failures, exit 0). Its compiler-input hash is
`9bb8a5a10d002364469cfdf98487504549aef7510646c1e4c3afc9f2d786f9f6` (MVID
`8219b673-fd9b-4a01-9357-f5c88528011a`). It contains both outer definitions and the two
NestedAssembly child definitions. The carrier has exactly the four rows shown above, with
the same parent relationships, attributes, implementation kinds, and final assembly identity
as the bounded canonical rows. The runtime metadata input was the same hashed package asset.
The selected net10.0 Permissions metadata asset is recorded in `evidence-v420/selected-net10.sha256`
and the raw result's `PermissionsObservation`; this observation does not prove dependency
closure or runtime behavior.

The original childless reference-only negative is now retained as
`evidence-v420/childless-result.json`: root used canonical WindowsDesktop 10.0.13
`ref/net10.0/System.IO.Packaging.dll` as compiler input, while retaining the implementation
input as runtime metadata. The compiler reference contains only the two public outer types;
the carrier has only those two outer rows. Reader exited 1 (`Pass=false`) with exactly three
expected failure messages: the exact-four count and one missing occurrence for each child.
The two missing-child failures are the expected diagnostic; no fixture/source mutation was
made to manufacture a pass. The earlier desktop implementation-input positive remains
preserved and unchanged.

NuGet signature verification exited 0. Its raw output also contains NU3018/NU3028 warnings:
certificate revocation status was unknown because the revocation server/CRL could not be
reached. Record this as a successful command exit with unresolved revocation checks, not as
a fully trusted signature chain.

All positive evidence here is bounded to the four canonical nested-forwarder rows and the
selected net10.0 compiler/runtime metadata files. MigrationReceipt remains false. The
separate all-25-row probe remains `Preparing`; no Stage B migration receipt exists, and this
evidence does not certify the remaining 21 routes, all target frameworks, shipping closure,
or Stage B acceptance. Root recipe and limits are in
`validation/PackagingNestedForwarderProbeV406/ROOT-RECIPE.md`.

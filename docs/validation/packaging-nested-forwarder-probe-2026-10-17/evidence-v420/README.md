# V420 portable-input evidence archive

Root selected the official NuGet packages `System.IO.Packaging` 10.0.0 and
`System.Security.Permissions` 10.0.0. Package archives and nuspecs are identified by
`package-archives.sha256` and the retained nuspec metadata. The relevant files are the
`lib/net10.0` assets. Their hashes are in `selected-net10.sha256`: Packaging
`9bb8a5a10d002364469cfdf98487504549aef7510646c1e4c3afc9f2d786f9f6` and Permissions
`ed5da0f65bf1f2440e74abb1ee74f515fe566cd88673e51e2c8458cb3616edc8`. The compiler and
runtime metadata roles for Packaging point to the same selected portable file. Reader only
inspected PE metadata; no implementation assembly was loaded or executed.

The package source URLs are NuGet flat-container URLs:
`https://api.nuget.org/v3-flatcontainer/system.io.packaging/10.0.0/system.io.packaging.10.0.0.nupkg`
and
`https://api.nuget.org/v3-flatcontainer/system.security.permissions/10.0.0/system.security.permissions.10.0.0.nupkg`.
The nuspecs identify the Microsoft repository commit for each package. The carrier build
log records 0 warnings and 0 errors; its root binlog remains at
`artifacts/foundation-portable-inputs-v420/carrier-build.binlog` (SHA-256 is recorded in
`validation/PackagingNestedForwarderProbeV406/ARTIFACT-SHA256.txt`).

`portable-result.json` is the positive result: exit 0, `Pass=true`, no failures, and exactly
the expected four rows. The compiler input contains the two public outers and both nested
Assembly visibility definitions. The resulting outer rows use AssemblyReference with raw
attributes `0x00200000`; child rows use parent ExportedType implementations with raw
attributes zero. `childless-result.json` preserves the reference-only negative: canonical
WindowsDesktop 10.0.13 `ref/net10.0/System.IO.Packaging.dll` lacks both children, so the
carrier contains only two outer rows. Reader exit is 1 and the result records the exact-four
failure plus one missing-row failure for each child.

The two carrier build logs and exit records, result exits, signature-verification output,
package archive hashes, asset hashes, and the source nuspecs accompany those JSON files.
Signature verification exited 0, while NU3018/NU3028 reported that certificate revocation
status was unknown because the revocation server/CRL was unavailable. This does not support
a fully trusted-chain claim. The archive deliberately excludes package archives and DLL
copies. `../README.md` describes how this fits the earlier desktop result and the remaining
validation limits.

# Encrypted envelope DataSpaces oracle

The project links the exact portable `EncryptedPackageEnvelopeDataSpacesTests.cs` source against genuine WPF, pinned to Windows Desktop runtime 10.0.13 with roll-forward disabled. On 2026-11-06 its Release build completed with zero warnings/errors and all 20 TUnit cases passed.

The compressed fixtures are independently assembled CFB v3 files, not output from RPF or its storage writer. Each has a root `EncryptedPackage` stream and root `\u0006DataSpaces` storage. Payloads use mini streams; FAT, miniFAT, directory records and sorted sibling references were assembled independently. `IndependentCfbGenerator.cs.txt` preserves the fixture assembly code for audit and reproduction in a scratch TUnit project, including observation output. It is intentionally not included in ordinary builds.

The fixtures establish:

- Missing Version and DataSpaceMap, empty/invalid Version without a map, valid 1.0 Version, and trailing Version bytes without a map allow detection.
- Empty DataSpaceMap throws exactly EndOfStreamException.
- A 16-zero-byte map throws exactly FileFormatException.
- An empty valid map (header length 8, entry count 0), with or without trailing bytes, permits detection; Version is optional.
- Wrong-kind DataSpaceInfo and TransformInfo entries (streams containing 16 zeros) are ignored.
- An unreferenced malformed definition inside a DataSpaceInfo storage throws FileFormatException, message `File contains corrupted data.` (HResult 0x80131537).
- An unreferenced transform storage missing its primary stream throws IOException, message `Cannot open data stream.` (HResult 0x80131620).
- Read and Seek callbacks failing at the root mini stream payload offset 2560 propagate InvalidOperationException, IOException, and NotSupportedException directly, with default message, original HResult, and no inner exception. Offset 1536 in these independent fixtures is the second directory sector and remains inside storage construction, so it exercises constructor wrapping instead.
- The caller stream remains readable after every successful or failed probe.

Run:

```powershell
dotnet build validation/EncryptedPackageEnvelopeDataSpacesOracle/EncryptedPackageEnvelopeDataSpacesOracle.csproj -c Release
dotnet validation/EncryptedPackageEnvelopeDataSpacesOracle/bin/Release/net10.0-windows/EncryptedPackageEnvelopeDataSpacesOracle.dll --progress off --maximum-parallel-tests 1
```

Only native Windows verification was performed by this independent probe task. Parent integration owns portable Windows/Linux verification. The Mtpunittestmcp server exposes coverage queries but no test execution tools; its project coverage query found no instrumented project in the native WPF coverage report.

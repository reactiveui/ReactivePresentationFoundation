# Metadata inventory proposal

Source only. No build, managed execution, runtime validation, or live product changes were performed by the author.

Root runs with a .NET 11 SDK:

```text
dotnet run --project /workspace/scratch/missing-enum-metadata-inventory-v3234/Inventory.csproj -- GENUINE_REF_DIRECTORY CANDIDATE_MANIFEST EXPECTED_MANIFEST_SHA256 NEW_OUTPUT_JSON
```

The UTF-8 TSV manifest has optional exact header `ownerName<TAB>path<TAB>sha256`. Each data row has exactly three columns. `ownerName` is the exact metadata assembly simple name (without `.dll`). Paths must be absolute; SHA256 is the expected 64-character hex digest. An owner with empty path and SHA columns is explicitly in scope but absent from the candidate. Empty lines and lines beginning `#` are ignored. Duplicate owner rows fail. Example (the gaps are literal tabs):

```text
ownerName	path	sha256
WindowsBase	/absolute/current/baseline/WindowsBase.dll	ACTUAL_SHA256_FROM_ROOT
PresentationUI		
```

Root supplies and independently pins the genuine 10.0.13 directory and current candidate baseline. Every top-directory genuine file is snapshotted, read, hashed, and included in `Inputs`; only files ending `.dll` undergo metadata inspection. Subdirectories are explicitly excluded. Candidate inputs come only from the manifest, including any facades deliberately listed there. The manifest hash is checked before parsing; each candidate hash and metadata owner are checked before comparison. All inputs are reread for hash comparison and genuine directory membership is checked twice before output creation. This detects observable mutation, not adversarial transient changes between reads. Output uses `CreateNew` and must be outside the genuine directory.

Only manifest owners contribute to the missing-enum deficit. All genuine DLLs are still inventoried; outside-scope owners and enum counts appear separately. The report compares public top-level enum definitions by exact assembly owner, namespace, and type name. `MissingFromExpectedOwner` includes full genuine enum metadata, whether the owner has a candidate input, whether no public enum definition exists anywhere in the explicit candidate set, and all same-name public/nested-public candidate definitions. Wrong-owner definitions and duplicate candidate names are explicit separate lists. A public non-enum with the same name does not satisfy an enum definition. Nested-public enums are separate lists and never enter the top-level deficit.

Enum detection requires the metadata base type full name `System.Enum`; assembly loading and dependency resolution are never used. Enum fields include raw signature bytes, numeric/text flags, literal count, constant type, raw constant bytes, and signed/unsigned decoded integral values (including negative Int32). Type custom attributes include constructor full name, signature, and raw blob. ExportedType rows, including forwarders, remain separate and do not satisfy a definition. No alias or forwarding resolution is attempted. Results establish metadata absence only within the pinned inputs and stated scope, not Windows runtime behavior.

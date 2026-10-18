# Source-only enum metadata gate

Root must build and run; no build, test, or managed execution was performed by the author.

```
extract <owner.dll> <expected-sha256> <full-type-name> <core-ref-dir> [--enum-only-assembly]
compare <left-extraction.json> <right-extraction.json>
```

The core directory is the retained official `Microsoft.NETCore.App.Ref/10.0.13/ref/net10.0` directory. Its parent package root must contain `microsoft.netcore.app.ref.10.0.13.nupkg`, SHA-256 `328d34a9376870ce0cb6215e14d2a01a2ce42be6e5603b0ebad901128f903eec`. Every BCL resolver DLL is checked against that archive and captured as bytes. The owner bytes must match the explicitly supplied hash. There is no owner-directory DLL discovery, legacy closure requirement, runtime resolver, or fallback.

Extraction reads PE metadata and uses MetadataLoadContext; it never loads an owner into an executable AssemblyLoadContext, instantiates attributes, or invokes owner members. The selected type must be a locally defined Int32 enum with no declared methods. Fields include exact raw constant type/blob, flags, assembly-qualified types, modifiers, decoded attributes and raw attribute value blobs. Assembly identity includes the complete public key and token. Attribute constructor metadata is inspected without invoking constructors. No reference/runtime COM attribute normalization occurs; a stripped reference attribute and a genuine runtime attribute remain different.

Use `--enum-only-assembly` for the enum-only product candidate. It additionally requires every defined non-module type to be an Int32 enum and the complete PE MethodDef table to be empty, including module initializers. Genuine WPF owner files contain unrelated executable types, so omit that flag for genuine reference/runtime owners; the selected enum still requires zero methods. The proof reports the whole-owner PE method/body counts without treating a genuine executable owner as an enum-only assembly.

Compare uses structural JSON equality of the entire `contract` object. It ignores provenance/proof fields, preserves array order, and rejects any added, removed, or changed contract content. Exit codes: 0 success/equality; 1 unequal contracts; 2 invalid input or extraction failure.

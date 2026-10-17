READY — independent generic argument supplement V145, C# verifier

The original 246 canonical rows, original Oracle, fixtures, ActualV116, and product sources were not modified. This supplement adds sixteen distinct public contract cases with IDs beginning `v145.generic.`. Its unique frozen assembly is `XamlXmlWriterParity.GenericSupplementV145`; replay through the public entry point `XamlXmlWriterParityV145.Program.Collect(string output)`.

The active verifier is entirely C#: `Verify/Program.cs`. There are no JavaScript scripts in this folder. Previous observation, identity, verification and manifest records remain unchanged as history; `frozen/manifest-csharp.json` supersedes the historical manifest and its removed JavaScript input references.

Frozen genuine evidence `frozen/expected.json` retains the original public observation schema, public metadata, runtime identities, callback logs, per-step XML, and full typed exceptions. `StableErrors.Project` in the C# verifier recognizes only objects having exactly the original ten error keys, validates their field types and recursive Inner exception shape, and excludes only Raw and StackTrace. All other row values remain significant. One case intentionally preserves the genuine XML prefix exception when the schema prefers an empty prefix but the default namespace is occupied.

The cases cover known List/Dictionary generic types; same-namespace arguments through default and named prefixes; externally declared default and named namespaces; new argument namespaces; named-prefix collisions; empty preferred prefixes with available or occupied defaults; repeated arguments sharing newly established prefixes; different argument namespaces; and a child generic object's inherited argument namespace.

Source branch implications: same.default / same.prefixed exercise matching existing scope bindings and both lexical prefix alternatives. external.new.prefix / external.new.default exercise newly introduced prefixes and both lexical prefix alternatives. The `existing != ns` conjunct cannot independently become true after SelectPrefix under stable public callbacks: SelectPrefix returns either a matching binding or a free prefix. These cases use no private state manipulation or internal/native execution.

The caller DLL/PDB, MVID, portable PDB identity, CodeView entries, source document SHA256 records and document snapshots are frozen. The active C# manifest pins caller files, source/build inputs, generated source documents, C# verifier sources, historical frozen evidence and genuine runtime DLL sources. The C# verifier checks PE MVID, DLL/PDB CodeView pairing, PDB document SHA256, fresh freeze identity, full rows and pre/post input hashes.

Active manifest `frozen/manifest-csharp.json` SHA256:

255968c16fa8ef435f8c864a9c7a913bfe119eab7deabc66440516b5254fea4c

Caller DLL SHA256: 44a8480d33fb5bfaa0c64c3479ae4b559ca71261e90d886cc676c8960b55f4c1

Caller PDB SHA256: e0f65ae5f732dc1deb0649f5f93913224c95f956e475fec76e0a60615e07f1d0

Caller MVID: 013aaf57-556b-45e6-809e-d58a244ae035

CodeView GUID: f045ba76-db01-47b2-b3c0-91f80a3a0043

Expected evidence SHA256: 9b5e4fc49d66011e8077c643aa25922472ddc6da453549098847bd1a7a1c6bc7

Genuine execution guards System.Xaml, full genuine WindowsBase, System.Private.CoreLib and System.Private.Xml by full assembly identity, SHA256, MVID, file version and absence of ReferenceAssemblyAttribute; the framework must be exactly .NET 10.0.12. System.Xaml comes from artifacts/reference-extension-oracle; WindowsBase comes from artifacts/resource-reference-exception/oracle and has the identical genuine SHA to reference-extension-oracle's full WindowsBase. COMPlus_ReadyToRun=0 is set only for child runtime execution, never builds.

Reproduce using only the isolated C# verifier; no product/test build is involved:

```sh
/workspace/toolchains/dotnet/dotnet build /workspace/ReactivePresentationFoundation/validation/XamlXmlWriterParity/SupplementV145/Verify/Verify.csproj --nologo -v:q
/workspace/toolchains/dotnet/dotnet /workspace/ReactivePresentationFoundation/validation/XamlXmlWriterParity/SupplementV145/Verify/bin/Debug/net10.0/XamlXmlWriterParity.GenericSupplementV145.Verify.dll /ABSOLUTE/FRESH/receipt-prefix
```

Fresh C# replay `records/csharp-replay-verification.json` passed all sixteen genuine rows, direct PE/PDB/source pairing, fresh freeze identity, and pre/post immutable source/runtime inputs. Build passed with zero warnings and errors. Existing history files were not overwritten.

Integrate these sixteen rows as an optional unique supplement while retaining all original 246 rows. Replay the frozen DLL's public Collect method against the actor; do not recompile the caller or execute Main's genuine-runtime-only guards against an actor. Compare complete rows with the exact typed error projection above. Pin the active C# manifest SHA independently. No actual-product build/test, Python or Git was used during supplement preparation.

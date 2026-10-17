READY — independent generic argument replacement supplement V167

Nineteen genuine public cases replace SupplementV145's sixteen cases. Integrate the original 246 canonical rows plus these nineteen rows: **265 total**. Do not also add the old sixteen rows. All sixteen `v145.generic.*` IDs and semantics are preserved; three `v167.generic.*` IDs are new.

The new caller is `XamlXmlWriterParity.GenericSupplementV167`, with public entry point `XamlXmlWriterParityV167.Program.Collect(string output)`. Caller sources were cloned from V145's frozen PDB source documents `frozen/documents/0.cs.txt` and `1.cs.txt`, then given the new namespace, assembly, and source-root identity. V145 was never rebuilt or edited. The verifier compares the first sixteen complete rows against V145 after exactly two caller identity substitutions (`XamlXmlWriterParityV167` → `XamlXmlWriterParityV145`, `GenericSupplementV167` → `GenericSupplementV145`), in addition to the typed exception diagnostic projection. The existing urn:v145 namespaces and semantic case IDs remain unchanged.

The new cases declare the existing XAML `x` prefix and require an undeclared caller CLR argument namespace:

| ID suffix | Public generic type | Target |
| --- | --- | --- |
| xalias.new.argument | List<PortableRecord> | TextWriter |
| xalias.dictionary.new.argument | Dictionary<string, PortableRecord> | XmlWriter probe |
| xalias.nested.new.arguments | Dictionary<PortableRecord, List<PortableRecord>> | XmlWriter probe |

The genuine result is a **TypeArguments element**, with the new argument xmlns declaration on that element. Existing `x` alone is insufficient to select the attribute form. The frozen callback sequence proves this directly: `WriteStartElement(x|TypeArguments|...)`, then `WriteStartAttribute(xmlns|p|...)`, then the lexical argument value. The canonical known.string.xalias case continues to show the attribute form when every argument namespace is already bound. The new rows are counterexamples to selecting an attribute solely because `x` exists. Earlier unknown-generic exploration is retained under records and is not part of frozen expected evidence.

The C# verifier parses the new XML and asserts that each new row has a TypeArguments child, no TypeArguments attribute on the parent, and the new caller namespace declaration on the child. It also compares every complete public row, including per-step output and callback sequences. Its exact ten-key typed exception projection validates field types and recursive Inner shape; only Raw and StackTrace are diagnostics excluded from equality. All other values remain significant.

The frozen DLL/PDB, MVID, CodeView pairing, portable-PDB document SHA256 and source snapshots are checked directly. The manifest pins the new caller/build inputs, caller and verifier sources, generated source files, frozen evidence, original V145 frozen files and inputs, and original canonical frozen caller/evidence. Pre/post checks passed for every pinned input. System.Xaml, genuine full WindowsBase, System.Private.CoreLib and System.Private.Xml retain full runtime identity guards (name, hash, MVID, file version and no ReferenceAssemblyAttribute), with exact .NET 10.0.12 and COMPlus_ReadyToRun=0 during execution only.

Independent anchors:

- Manifest `frozen/manifest-csharp.json` SHA256: `bb51a368c289694de141f28f3c8e1ca03b3e66be941e65c4567b4b723d5bedbf`
- Caller DLL SHA256: `beee06fa48eddf8814f0d2375ef808a91179218a774e5072aa4ea861bc211cdb`
- Caller PDB SHA256: `065b52e3db669e4b9a47953b52d626b408c19cd7e5a145a37c62a9c824053b57`
- Caller MVID: `c527c0f7-5d90-41a5-9ff9-19484d8df0f9`
- CodeView GUID: `2ede83a6-08bf-478d-bf01-8e46a3dd40e5`
- Expected evidence SHA256: `1125d1b8e12b14c06f34e1af7cdb07877e64f6d79385846323e3b20813f51c69`
- Original V145 manifest SHA256: `255968c16fa8ef435f8c864a9c7a913bfe119eab7deabc66440516b5254fea4c`

Reproduce with the isolated C# verifier:

```sh
/workspace/toolchains/dotnet/dotnet build /workspace/ReactivePresentationFoundation/validation/XamlXmlWriterParity/SupplementV167/Verify/Verify.csproj --nologo -v:q
/workspace/toolchains/dotnet/dotnet /workspace/ReactivePresentationFoundation/validation/XamlXmlWriterParity/SupplementV167/Verify/bin/Debug/net10.0/XamlXmlWriterParity.GenericSupplementV167.Verify.dll /ABSOLUTE/FRESH/receipt-prefix
```

`records/csharp-replay-verification.json` reports PASS for nineteen genuine rows, sixteen preserved semantic rows, immutable inputs, source/PDB provenance and runtime guards. The verifier build passed with zero warnings/errors. The isolated caller build passed with one inherited unused XmlProbe.ThrowOn field warning and zero errors. No product/test build, harness edits, Python, JavaScript scripts, Git, private-state manipulation or internal/native oracle execution was used.

For actor replay, load the frozen DLL and invoke public Collect. Do not rebuild the caller or invoke Main's genuine-only runtime guards against the actor. Pin the exact manifest anchor above and compare complete rows using the exact typed error projection. This is an optional replacement for V145, with all original 246 rows retained.

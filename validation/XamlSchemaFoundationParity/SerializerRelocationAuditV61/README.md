# Serializer relocation audit v61

This read-only C# tool independently reads the archived pre-relocation sources. Removing one added import and restoring one namespace declaration must recover all three legacy files byte for byte. The template must differ by exactly four helper qualifications, and the regenerated file must contain the exact current template. These checks establish unchanged executable source text in the legacy files; they do not establish coverage or unchanged binary IL.

Run the source-only stage from the repository root:

```sh
/workspace/toolchains/dotnet/dotnet run --project validation/XamlSchemaFoundationParity/SerializerRelocationAuditV61/SerializerRelocationAuditV61.csproj -- /workspace/ReactivePresentationFoundation validation/XamlSchemaFoundationParity/records/serializer-relocation-audit-v61/source-audit.json
```

For the actual stage, append the newly rebuilt own-product DLL path and its matching portable PDB path, and use `actual-actor-audit.json` as the output. The tool requires matching PE CodeView GUID/stamp/age and SHA256 PDB document checksums for all four current source files. It rejects stale actors, checks that namespace/import changes intersect no visible sequence points, and records complete visible sequence-point spans for the four changed generated call lines. Root must correlate those spans with its coverage report before making coverage claims.

The source-only receipt deliberately leaves actual-actor proof pending. The earlier v51 actor predates relocation and cannot complete this proof. No product build, test run, or Microsoft private IL inspection is performed by this tool.

The actual-stage receipt subsequently passed against `artifacts/xaml-schema-composed-v61/actor/System.Xaml.{dll,pdb}`. Its JSON records matching identities, all four current source checksums, no visible sequence points intersecting the changed legacy declarations/imports, and four generated call spans. `changed-executable-spans.tsv` lists those spans for the root coverage gate; coverage remains a separate root check.

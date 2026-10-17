# Paired declaration proof

Build `Proof.csproj`, then run `Proof.dll /absolute/actual/PresentationFramework.dll ../profiles/framework-enums-v225.scope.json` from an appropriate directory, using absolute scope paths if needed. The scope hash and exact 20-type count are fixed in the helper.

The helper requires the adjacent matching portable PDB, checks PE CodeView GUID/stamp/age against its ID, locates every exact scoped TypeDef, and counts only its declared MethodDefs and corresponding sequence points. Document paths are separate provenance. A successful actual proof establishes declaration-only coverage N/A; the old missing-type PE cannot pass this cohort proof.

# Input enum declaration-only proof

This proof classifies the scoped 21 `System.Windows.Input` enums as declarations with no executable method bodies in the produced PresentationCore assembly. It binds the PE and portable PDB by their full debug identity and verifies zero method definitions and zero source sequence points for each scoped type. The v127 Release result, hashes, MVID, and per-type source documents are recorded in `../InputEnumContractsParity/records-root-v127/declaration-proof.json`.

The resulting coverage classification is N/A for this proven cohort. It is not a runtime behavior claim or an assembly-wide coverage percentage. See [the contract guide](../../docs/input-enum-contracts.md) and [the parity gate](../InputEnumContractsParity/README.md).

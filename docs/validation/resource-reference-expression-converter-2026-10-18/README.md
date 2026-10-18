# Resource reference expression converter evidence — 2026-10-18

This dossier records the direct conversion contract of
`System.Windows.Markup.ResourceReferenceExpressionConverter`, expression
TypeDescriptor discovery, captured key identity, validation order, base diagnostics
and fourteen localized resource forms. It does not certify the full XAML/BAML
serialization pipeline.

- Strict v1777: zero warnings, zero errors, 55.23 seconds.
- Plain v1813: six focused tests passed; genuine official-reference caller passed.
- Raw v1809: exact public/protected metadata equality, 175 leaf and 90 cardinality
  mutations rejected. Explicit whitespace passed; protected, nullable, flags,
  parameter and return controls rejected.
- Closure v1818: missing, tampered, extra-entry and duplicate-entry guards rejected
  for their intended causes; restored positive passed. Both runner directories
  contain actual byte-compared eight baseline DLLs, six PDBs and 26 satellite DLLs.
- Coverage v1815: five behavior tests passed; whole new converter file, including
  static initializer line17, plus complete ResourceKey getter line39 reached
  12/12 lines and 6/6 branches. The uninstrumented sixth test validates original
  physical closure; before/after comparison receipts establish restoration.

The failed v1775 strict build and v1805 fixture run are retained. The v1805 failure
came from a fixture-wide converter-name replacement in expected diagnostics;
the v1810 correction preserved genuine caller behavior. The private metadata tool
targets net11/runtime11 RC for SDK11 MetadataLoadContext; behavior runs use
net10/runtime10.0.13.

The frozen v1790 closure has six actual DLL/PDB pairs, two dependency DLLs and
13 culture directories with both PresentationCore and PresentationFramework
satellites: 26 actual culture DLLs. Every one of the 1,124 PDB source entries is
checked against a retained snapshot. Source identity is established by PDB
documents and SHA-256, not by a direct Git checkout or assembly Git stamp.

The [source-only archive](evidence.tar.gz), [outer digest](evidence.tar.gz.sha256)
and [seal verification log](seal-verification.log) are published by the root after
review. Root independent fresh extraction passed; the [independent verification log](independent-verification.log) checks the outer digest, every archived member, all 1,124 product and eight tool source documents, and live artifact pins. The archive's README retains its preacceptance staging state. The archive
contains source, fixtures, metadata, input hashes, logs and scope evidence, with
all-member SHA256SUMS and separate product/tool source document hash ledgers.
The actual v1199 bounded-process and pdb-review projects, all eight physical tool
PDB source documents, and v1781 source-provenance helper/receipt/logs are included.
No empty output-only tool source directory substitutes for those sources.

No binary, PDB, native payload, package archive or Microsoft implementation body
is bundled. The fourteen raw official diagnostic XML inputs remain in the public
sibling fixture, with their public provenance/hash ledgers retained here; replay
obtains those pinned XML and excluded upstream source inputs separately. The
archive's SOURCE-MAPPING.md explains these intentional external prerequisites.

See the [consumer guide](../../resource-reference-expression-converter.md) and
[public replay fixture](../../../validation/ResourceExpressionConverterParityV1759/README.md).

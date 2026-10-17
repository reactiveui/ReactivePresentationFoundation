# Linked correction to V403 guidance

This document supplements, and does not rewrite, historical
[FoundationStageBReadinessV403/REPORT.md](../FoundationStageBReadinessV403/REPORT.md)
and [NEXT-SLICE.md](../FoundationStageBReadinessV403/NEXT-SLICE.md).

V403 correctly required evidence for the two internal nested exported rows. That
condition is now established for the actual selected net10 portable Packaging
implementation by root's V420 four-row result, and independently for the retained
desktop implementation by V406. V406's retained public Roslyn source explains why:
forwarding an accessible outer makes the compiler enumerate its imported nested
types, including internal children. C# does not need to name either internal child.

Consequently, “resolve the nested blocker” is no longer a reason to design a metadata
emitter or stop source preparation. Use ordinary public outer TypeForwardedTo syntax
and the actual official implementation as compiler input. Preserve the raw child
ExportedType flags=0 and parent links. A childless reference input still cannot emit
those rows and remains a useful negative. Input identity, per-TFM contents and final
PE rows must still be checked; the observed net10 proof is not automatically a
net8/net9/net11 emitted-product result.

V325's historical package-count paragraph predates Input. Current baseline is 21
first-party package IDs; a Stage B canonical split is 22, retaining both Input and
Ribbon. V325's graph methods/controls are reusable unchanged; its schema-one migration
receipt and old package catalog are not current acceptance infrastructure.

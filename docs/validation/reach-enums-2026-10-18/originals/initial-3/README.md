# ReachFramework enum proposals

Source-only proposals for three `System.Printing` enum declarations attributed to `ReachFramework`. No owner project or schema admission is included.

## Source evidence

Pinned genuine WPF source: commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d` in `/tmp/genuine-wpf-csharp-v3109/wpf-4726a1a94599e1c2aa090f5326e2ca930f016c7d`.

Retained files are unchanged copies of the genuine source and reference source, with their MIT headers:

- `retained-source/PrintSchema.cs` — source declarations for `Collation` and `Duplexing`; SHA-256 `395d4427998209bb78efe7d31f22c7ecb3b97d1db46360be5cd3ab62487b47fa`.
- `retained-source/PTManager.cs` — source declaration for `PrintTicketScope`, including `[ComVisible(false)]`; SHA-256 `a78c2a567d0586698923d5da2e108fd399d294d37e350372ef92441ccdfcd3b0`.
- `retained-source/ReachFramework.cs.ref` — reference declarations and explicit integral values; SHA-256 `4f47b4860179bcc3e0ff44114e90a5b65801ca3ba9122e89709073459c5da771`.

All three are public enums with the default `System.Int32` underlying type. `PrintTicketScope` has the explicit `ComVisible(false)` type attribute in implementation source; the other two have no explicit type attributes. No enum members have attributes. The proposal files state explicit integer literals and use file-scoped namespace syntax.

A full-name search of `/workspace/ReactivePresentationFoundation/src` and `/workspace/ReactivePresentationFoundation/schema` found no matching enum declarations or generated names. This establishes source absence only. Current binary metadata and intended public assembly ownership remain for root review. This proposal does not claim that the types are absent from binaries or implemented/accepted by the product.

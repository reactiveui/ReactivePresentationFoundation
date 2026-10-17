# Reader source repair V560

Replaced the top-level command with a documented named class and small typed methods. Moved the metadata reader into Image.cs and gave each metadata record its own file in FoundationRealCarrier.Reader. Added the repository license header, explicit accessibility, named protocol constants, and private TextWriter output abstractions. Replaced LINQ enumeration with explicit loops and SHA256 text equality with fixed-time digest comparison.

The validation still requires exactly 25 distinct inventory routes and 25 carrier exports, matching full canonical and carrier identities, exact declared namespace/name/flags/forwarder/TypeDefinitionId/implementation-kind/parent-name/target fields, no carrier-local definitions, and exactly one physical selected owner with matching full identity and expected visibility. Evidence snapshots retain all export row and parent fields, definition nesting and flags, physical path and SHA256/MVID, assembly definition flags/full public key, and raw assembly reference flags/key-or-token/hash blobs. Pin checks and source/archive provenance inputs remain intact. Dependency closure and runtime execution remain explicitly pending in the receipt.

The existing exact CA5350 public-key-token protocol pragmas remain around SHA1 token derivation only. No NoWarn, broad analyzer disable, IL patch, shared manifest update, build, runtime execution, tests, Git operation, Python, or Node operation was performed. Root owns the next strict build and behavioral verification.

Source SHA256 values at handoff:

| Source | SHA256 |
| --- | --- |
| Definition.cs | 589764054796eda84e87e2ebe7d202a5b7ce3e578e7220f86d01b5c39eea1537 |
| Export.cs | ee97ea91020d13ad7efc9a5c7cd222bfb543b8888e7e92053e75349bb7b85b41 |
| Identity.cs | 87d179c43f0548fd703f242512a331afd940baf4351dbb95325f4b82ffc58a0a |
| Image.cs | bbf0e385da5ab555c2f93aa79695b23cae045d5d2ee65adda0897e58197a1144 |
| Program.cs | f7e27656c0a1a5de230758478a0832affede733d39dc1ab33a99db480465a908 |

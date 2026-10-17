# WPF API declaration baseline — 17 October 2026, 00:09 UTC

Frozen public metadata inspection of six RPF own-project Release/net10.0 core/facade products at `2026-10-17T00:09:09.2985357+00:00`, HEAD `5fe4e064990035c974dcf204b4308ff37853d5e0`. The reference scope remains the same 22 genuine Microsoft Windows Desktop 10.0.13 assemblies. These are declaration observations; they do not measure functional WPF parity.

| Measure | Present or matched | Reference denominator | Remaining |
| --- | ---: | ---: | ---: |
| Accessible type names | 582 | 2,428 | 1,846 absent |
| SDK-key declaration rows | 7,514 | 37,100 | 29,586 unmatched |
| Strict declaration-shape rows | 7,264 | 37,100 | 29,836 unmatched |

The 582 present names account for 11,465 reference declaration rows. Within those types, 3,951 SDK-key and 4,201 strict rows remain unmatched. Rows include accessors and are not unique APIs. Matching names do not certify completed types.

Compared with the preserved [16 October, 21:21 snapshot](api-parity-baseline-2026-10-16-2121.md), the frozen observation adds 60 present names, 941 SDK-key matches and 941 strict shape matches. Reference scope and historical counts are unchanged. This delta is not attributed to one implementation batch.

The [dated worklist](api-parity-worklist-2026-10-17-0009.json) contains 2,428 nodes and 1,557 independently rederived dependency edges. Every prerequisite set and topological order passed verification. Zero types are certified complete. WebBrowser and BrowserInteropHelper remain excluded from implementation authorization.

SDK keys compare declared member kind/name, staticness, return/parameter names of types and generic arity. Strict keys additionally compare the scanner's encoded declaration details, metadata flags, parameter names and constants. The strict matches are declaration-shape matches: SupportingAudit aliases `RPF.WindowsBase` to `WindowsBase` and uses assembly-independent signature type names. They are not raw defining-assembly identity matches. Physical facade forwarding and the existing raw WindowsBase 79-row identity mismatch remain separate unresolved gates. See the [WindowsBase identity guide](windowsbase-identity.md). No count waives those gates or certifies exhaustive attributes, nullable annotations, binary routing, rendering, behavior or full WPF parity.

Inherited declarations and accessor representation can affect declared gaps; a row deficit needs genuine-caller triage before becoming implementation work. The reference-pack System.Printing exception to ReferenceAssemblyAttribute admission remains SHA-pinned and metadata-only. No Microsoft implementation bodies were read or executed.

[Provenance and root reproduction](validation/api-parity-baseline-2026-10-17-0009/README.md) retain frozen inputs, capture HEAD/status, 1,290 source/build-input fingerprints, DLL/PDB producer receipts, isolated tool builds and guards. Root runner reproduction passed at 00:13:08 UTC and is recorded in the validation folder. Root's independent graph CLI review also passed; this snapshot is published as the current declaration baseline.

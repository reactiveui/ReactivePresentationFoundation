# Byte-preserved V325 source reuse

Original relative to repository root:
`validation/FoundationStageBExternalRoutesV325/after/tools/RPF.BuildTools/WindowsBaseMigrationGuard.ExternalRoutes.cs`
SHA256 `66694cd0326469cc5ed9c9e3d2deb3235a182d6dae3851ab2a519f3a0ada67ce`.

`Probe/V325Graph.cs` is the concatenation of original inclusive source line spans
1–33, 123–134, 166–195 and 226–285, with no substitutions. The excluded portions are
V325's old five-actor CLI integration, old Image adapter and actor-only edge policy.
All copied constants, digest function, identity constructor, graph insertion,
accessible-owner validation, seven-name contract, exact route resolver and node
record remain byte-identical. Concatenated fragment SHA256:
`2b9dab4439b4f8b65ee7cb871f9af601523ef544a7143703e451865f77738b97`.

`Probe/V325Controls.cs` is the entire original ExternalRouteControls.cs, unmodified.
Both source and copy SHA256:
`0cb926f6786b60e3a049d431d80760c27e12bf82bf74636548ff928e148cf4e7`.
`remaining-25.tsv` is also byte-identical to V403:
`03e5a4d6954b5f503948edb25be1680235c003daf7270ad17353cf44f302a8dc`.

Static source comparison recipe (no compiler/runtime needed):

```bash
cmp <(sed -n '1,33p;123,134p;166,195p;226,285p' validation/FoundationStageBExternalRoutesV325/after/tools/RPF.BuildTools/WindowsBaseMigrationGuard.ExternalRoutes.cs) validation/FoundationExternalRoutesV425/Probe/V325Graph.cs
cmp validation/FoundationStageBExternalRoutesV325/after/tools/RPF.BuildTools/WindowsBaseMigrationGuard.ExternalRouteControls.cs validation/FoundationExternalRoutesV425/Probe/V325Controls.cs
cmp validation/FoundationStageBReadinessV403/remaining-25.tsv validation/FoundationExternalRoutesV425/remaining-25.tsv
```

The new adapter uses the same V325 Identity field representation: neutral culture is
empty string and Token is a lowercase physical public-key token. That representation
does not normalize or permit mismatched nonneutral cultures, versions or keys.
Public-key-token derivation uses the ECMA-specified SHA-1 operation; input integrity
and provenance hashes use SHA256. V425's narrowed CA5350 comment is the same reason
already accepted in the V406 reader, not a broader warning/analyzer bypass.

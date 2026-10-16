# ComponentResourceKey parity validation

This record validates the public `ComponentResourceKey` and `ComponentResourceKeyConverter` contract against the official .NET reference surface and genuine public-runtime behavior. It does not validate resource dictionary lookup, resource engine behavior, or native GUI behavior.

## Evidence

The root-review-v25 run compares the complete declared public and protected metadata surface, including constructor-aware custom attributes, flags, parameter names, effective nullable-reference metadata, and interfaces. The comparison passed. The genuine-runtime observation set contains 300 exact rows; a canonical typed caller compares every row with an ordinal value match and no filtering. The run used the official .NET runtime 10.0.12 and reference assemblies 10.0.13.

The focused tests report 36 of 36 executable lines and 24 of 24 branches covered (100% for each) across the two complete implementation files. The coverage receipt is unfiltered by source ranges. The root-review restoration record reports successful restoration and an unchanged runtime manifest. These results concern the scoped files and scenarios recorded here; coverage is not a general claim about RPF.

## Behavioral points recorded

The observations include both constructors; null validation and parameter names; initial, assigned-null, and repeated setter behavior; assembly, equality, hash, and string results; custom value call direction; converter capability and conversion behavior; the converter attribute; and consumer use through `ResourceKey`. In particular, the `ResourceId` setter is one-assignment even when its first assigned value is null, while `TypeInTargetAssembly` validates null before checking whether it has already been assigned. Equality invokes the other key's non-null identifier's `Equals` with this key's identifier. Converter `CanConvertFrom` and `CanConvertTo` return false for non-null types, while `ConvertTo` returns boxed false for a valid key and any non-null destination type. Invalid values and null destination types follow the observed exception behavior described in [the API note](../../docs/component-resource-key.md).

## Reproducibility records

The preserved root-review-v25 evidence is under `records/root-review-v25/`: the coverage receipt and Cobertura report, metadata comparison and candidate metadata, genuine oracle output, immutable manifest, and restoration receipt. Earlier and worker records are retained separately and should not be combined with the root-review-v25 result when citing it. Source and validation inputs are frozen by the associated hash records; the implementation source files were not modified as part of documenting this evidence.

The run executed against a composed RPF runtime in the .NET 10.0.12 environment and compared its public surface to .NET 10.0.13 reference metadata. It demonstrates the listed managed behaviors only. It does not establish full WPF parity or behavior in a Windows desktop process.

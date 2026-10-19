# Mutation matrix

The machine-readable gate changes each of 12 independently observed contract leaves and requires the mutated serialization to differ from the accepted exact contract. The focused behavior and shape tests provide the corresponding source-level kill conditions.

| Mutation | Killer |
| --- | --- |
| Rename or hide the type | exact full name and public visibility assertions |
| Seal the type | `IsSealed == false` |
| Make the type abstract | `IsAbstract == false` |
| Change auto layout | `IsAutoLayout == true` |
| Change the base type | exact `System.Object` base assertion |
| Add an interface | zero-interface assertion |
| Expose or remove a constructor | exact one-internal/no-public constructor assertions |
| Rename/retype/reorder a constructor parameter | exact parameter name/type/order assertions |
| Rename, retype, or add a setter to either property | exact property name/type/accessor assertions |
| Rename, retype, make static, or make readonly either field | exact field name/type/modifier assertions |
| Default, normalize, or swap a stored value | six distinct raw-value behavior cases, including undefined and signed extremes |
| Load the wrong field from either getter | distinct raw-value cases plus normalized runtime/candidate IL field-target gate |

`records/metadata-validation.json` records the 12 changed contract leaves and both runtime and candidate IL bodies. All mutations are rejected.

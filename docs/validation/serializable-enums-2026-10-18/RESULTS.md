# Serializable enum correction results

## Strict builds

| Owner | TFM | Exit | Warnings/errors | Elapsed seconds |
| --- | --- | ---: | --- | ---: |
| `PresentationCore` | `net8.0` | 0 | 0 / 0 | 63.575 |
| `PresentationCore` | `net9.0` | 0 | 0 / 0 | 59.015 |
| `PresentationCore` | `net10.0` | 0 | 0 / 0 | 57.675 |
| `PresentationCore` | `net11.0` | 0 | 0 / 0 | 59.776 |
| `PresentationFramework` | `net8.0` | 0 | 0 / 0 | 70.647 |
| `PresentationFramework` | `net9.0` | 0 | 0 / 0 | 84.300 |
| `PresentationFramework` | `net10.0` | 0 | 0 / 0 | 70.235 |
| `PresentationFramework` | `net11.0` | 0 | 0 / 0 | 71.956 |

All builds were Release, `--no-restore`, `--no-dependencies`, single-node, shared-compilation disabled, SHA-256 checksums enabled, and warnings treated as errors.

## Complete 310-enum audits

| TFM | Extractions | Runtime comparisons | REF comparisons | Bounded exit |
| --- | ---: | --- | --- | ---: |
| `net8.0` | 930 successful / 0 errors | 310 equal / 0 different | 268 equal / 42 different | 1, expected raw REF differences |
| `net9.0` | 930 successful / 0 errors | 310 equal / 0 different | 268 equal / 42 different | 1, expected raw REF differences |
| `net10.0` | 930 successful / 0 errors | 310 equal / 0 different | 268 equal / 42 different | 1, expected raw REF differences |
| `net11.0` | 930 successful / 0 errors | 310 raw differences, all `System.Runtime` version 10→11 | 310 version differences plus 42 established REF differences | 1, expected raw differences |

For both corrected types, all four candidate contracts retain the exact names, constants, owner identities, enum shape, and attributes. `net8.0`–`net10.0` are raw runtime-equal. Each .NET 11 runtime row has one difference: `value__` is `System.Int32` from `System.Runtime` 11 rather than the WPF 10 authority's `System.Runtime` 10. Each REF row also differs at `/contract/flags` because the candidate has `Serializable`.

## Executable-body and coverage disposition

Every retained candidate contract for both types on every target contains `constructors: []` and `methods: []`. Enum literals and `value__` fields emit no executable body. Executable source-line and branch denominators are therefore zero, so coverage is N/A rather than a percentage.

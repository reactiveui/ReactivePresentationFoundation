# Style resource lookup and expression authority

The [source scope and remaining gaps](../../../validation/StyleResourceLookupParityV46/README.md)
describe the implementation against pinned dotnet/wpf source. Local Linux/net10.0
strict builds passed with zero warnings and errors. All 513 selected cases passed:
49 presentation groups and four WindowsBase current-value/authority groups.
The JSON summary and individual logs accompany this receipt.

Before publication, upstream main advanced to `46c4818864af80008753913b49de9eeb26fec7eb`.
Its managed-platform replacement and subsequent build/dependency changes were applied
without conflicts. The integrated strict presentation build and all 49 presentation
groups passed again. The four WindowsBase groups retain their preceding passing run;
upstream did not modify WindowsBase or these resource-lookup sources. This does not
independently certify all upstream platform functionality.

Coverage includes derived/BasedOn resource order, stored nulls, merged winner cache
permission, explicit content styles, ancestor style selection, dynamic Style admission
after a stale resource generation, scope-capture callbacks, and existing expression
replacement/current-value/reentrancy regressions. Test fixtures sensitive to the
process-wide resource generation run serially.

This is scoped runtime validation. Template/theme/system lookup, FCE implicit styles,
deferred references and complete WPF API/platform compatibility remain outstanding.

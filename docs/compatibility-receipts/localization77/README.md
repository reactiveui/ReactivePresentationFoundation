# Localization attribute validation

Linux x64, .NET 10 target. All 102 selected cases pass across 15 groups with no
failures or skips. PresentationCore and presentation-test strict builds report
zero warnings and errors. Individual logs and a JSON summary accompany this receipt.

Coverage includes constructor/default/property contracts, every valid setting,
invalid values and preserved state, plus existing metadata consumers and schema
regressions. Earlier runtime/compiler receipts remain separate overlapping runs.
See [canonical evidence and scope](../../../validation/LocalizabilityAttributeParityV77/README.md).

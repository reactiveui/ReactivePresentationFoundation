# Lexical binding lookup validation

Linux x64, .NET 10 target. All 166 selected SDK cases pass across twelve groups
with no failures or skips. Compiler and SDK-test strict builds report zero warnings
and errors. JSON totals, individual test logs and build receipts accompany this document.

The 24-case generated-consumer class compiles actual emitted C# with CS8321 treated
as an error. Fourteen focused compiler cases verify helper usage, lexical scope,
repeated calls, resource-shaped literals and complete marker removal. Existing
trigger, condition, empty-conjunction, resource and AST regressions also pass.
See [scope and implementation evidence](../../../validation/TriggerBindingLookupParityV83/README.md).

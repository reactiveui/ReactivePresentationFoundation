# Condition binding-object compiler validation

Linux x64, installed SDK targeting .NET 10. All 146 selected SDK cases pass
across eleven groups, without failures or skips. Compiler and SDK-test strict
builds report zero warnings and errors. JSON totals, individual test logs and
build receipts accompany this document.

Four generated consumers execute Binding/MultiBinding conditions in styles and
templates, including lexical converter lookup, context replacement and retirement.
Additional cases cover declarations, metadata preservation and malformed input.
Earlier DataTrigger, empty conjunction, source-name and upstream AST regressions
are included. See [canonical source and scope](../../../validation/ConditionBindingParityV80/README.md).

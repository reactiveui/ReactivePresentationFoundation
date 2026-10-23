# Canonical conditions and named conjunctions

Linux x64, .NET 10 target using the installed SDK. All 976 selected cases pass
without skips: 923 presentation cases in 95 groups and 53 SDK cases in six groups.
The JSON summaries and individual logs accompany this receipt. Four strict builds
complete with zero warnings and errors.

The upstream compiler AST migration at `bd1efdcf3a5c7d4b2cf0c2b3033a6c2d6117793f`
was then preserved and the named-condition emitter ported to its XamlElement API.
Both compiler and SDK-test strict builds remain clean. Nine SDK groups pass on
the integrated tree; `sdk-integrated-tests.json` records their separate totals,
including the new upstream document, syntax and compiler-input tests. These
reruns overlap the earlier SDK cases and are not added to the 976 unique cases.

This section adds canonical Condition/ConditionCollection contracts, sealed
condition snapshots, named property conjunctions, composite binding conditions,
and compiler support for independent condition source names. Style retirement and
reentrant replacement preserve the current owner's authority and original errors.
See [scope and source provenance](../../../validation/ConditionParityV69/README.md).

Full WPF parity remains incomplete, including PriorityBinding, trigger actions,
data-template trigger execution, BAML and prebuilt WPF binary compatibility.

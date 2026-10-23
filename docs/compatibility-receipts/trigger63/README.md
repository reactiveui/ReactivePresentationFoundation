# Trigger conversion and named-source receipts

Linux x64: 900 selected cases pass across 95 distinct groups with zero failures
or skips: 859 presentation cases in 90 groups and 41 SDK/compiler cases in five
groups. `tests.json`, `sdk-tests.json` and adjacent logs record final execution.
The SDK cohort includes actual generated C# consumer execution with both x:Name
and ordinary Name sources, child changes and restored setter values.

Strict net10.0 builds of PresentationFramework, the XAML compiler, presentation
tests and SDK tests each report zero warnings and errors. All configured analyzers
remain enabled. `reference-metadata.txt` records genuine Windows Desktop 10.0.13
Trigger declarations; it is reference evidence, not a whole-assembly API gate.

The [scope](../../../validation/TriggerSourceParityV63/README.md) describes the
implemented contracts, callback authority and remaining limitations. These checks
do not establish complete WPF parity, arbitrary SDK-only migration, native
Windows/macOS execution, trigger actions, BAML or prebuilt binary compatibility.

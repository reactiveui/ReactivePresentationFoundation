# Framework template foundation receipts

On this Linux x64 machine, 789 selected cases passed in 79 distinct test groups,
with zero failures or skips. `tests.json` records each group; adjacent logs contain
the measured execution results. Strict net10.0 builds of PresentationFramework,
System.Xaml and the test project each reported zero warnings and zero errors.
No analyzer-disable switches were used for these final receipts.

The [scope description](../../../validation/FrameworkTemplateParityV49/README.md)
records canonical API contracts, source pin, ownership behavior, reviewed fixture
changes and remaining gaps. `reference-metadata.txt` records the corresponding
Windows Desktop 10.0.13 reference declarations; it is reference evidence, not a
complete production API comparison.

These results establish the selected Linux contracts only. They do not establish
full WPF parity, Windows/macOS runtime behavior, SDK-only migration for arbitrary
applications, BAML compatibility or prebuilt WPF binary compatibility.

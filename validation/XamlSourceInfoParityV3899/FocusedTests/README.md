# Focused fixture

Stage the packet payload into an isolated repository checkout. At its mapped validation path, the fixture references the real `RPF.PresentationCore` project and links the staged test through repository-relative paths; it does not redeclare the product type or use friend access.

Run the fixture separately for `net8.0`, `net9.0`, `net10.0`, and `net11.0` under repository analyzer settings. Collect Microsoft Testing Platform coverage on the `net10.0` run, then gate the tracked `validation/XamlSourceInfoParityV3899/changed-lines.json` with `validation/ChangedCodeCoverage`. The selector covers the whole new production file. Require at least 98% line coverage and at least 98% for every nonzero branch denominator; record a zero branch denominator as N/A. Gate all three retained C# tools separately through `changed-lines-tools.json` at the same thresholds. Do not use hand-picked ranges.

Preparation did not run a managed restore, build, test, or coverage command. Final root admission followed this fixture design on all four targets and retained the exact commands, actors, results, and coverage receipts under `docs/validation/xaml-source-info-2026-10-19/Evidence/root-v3907/`.

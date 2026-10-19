# Tool self-tests

This project calls the actual three retained C# tool entry points through their file contracts. Reproduction supplies the pinned WPF reference/runtime and an uninstrumented candidate through `XAML_SOURCE_INFO_REF`, `XAML_SOURCE_INFO_RUNTIME`, and `XAML_SOURCE_INFO_CANDIDATE`, collects coverage with `SkipAutoProperties=False`, and gates every complete named tool source through `changed-lines-tools.json`. The threshold is at least 98% executable lines and at least 98% of every nonzero branch denominator; zero branches are N/A.

Final root admission passed 3/3 self-tests and measured all three complete tool sources at 275/275 executable lines and 116/116 branches. The same coverage gate rejected positive-bracketed zero-hit, missing-file, and unusable-branch controls. The accepted reports and source-hash receipts are under `docs/validation/xaml-source-info-2026-10-19/Evidence/root-v3907/coverage/`.

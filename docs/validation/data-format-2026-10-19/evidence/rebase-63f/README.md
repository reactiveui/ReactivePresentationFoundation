# Exact-current supplement

This supplement rebases the reviewed DataFormat cohort from technical head `46433f87b3a9acd88feabd6fee8138c9258215e6` to exact current main `63f06619edad5abc203ed51082151bf80dc444f0`.

`postimage-audit.tsv` proves that all 31 product, resource, test, validator, and fixture postimages are byte-identical. The only base-to-current cohort intersections are root `README.md` and `docs/consumer/README.md`; both current-main additions and the DataFormat navigation text are preserved in the clean-base packet. The shared checkout separately contains XamlSourceInfo additions on those two navigation paths, so the packet requires a semantic navigation rebase after that work commits.

All four strict owner builds pass with zero warnings and errors. The focused `net8.0` actor builds strictly and passes 4/4. Package `0.1.0-preview.0.832` has SHA-256 `07688276b08b743db5b3aab4bd882fc0d27d1d70dd4171679ec019bd7fff5ed0`; the combined validator accepts its 67 entries, four metadata/resource profiles, and four source/package comparisons. All 80 current-package self-tests pass. Four fresh local-only package callers resolve the exact package and output the expected vector, while removing `RPF.Core` produces `NU1101`.

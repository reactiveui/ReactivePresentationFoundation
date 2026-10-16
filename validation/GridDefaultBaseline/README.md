# Grid default baseline — 2026-10-16

The modified `GridTests.ConstraintsAndOwnershipAreValidated` section now checks the canonical default `GridLength` behavior: `IsAuto == true`, `Value == 1D`, and `IsAbsolute == false`. `GridUnitType.Auto` is the zero enum value, and `GridLength.Value` returns 1 for Auto. The previous assertion expected `default(GridLength).IsAbsolute` to be true and was stale.

The [18:45 hourly regression](../../docs/validation/hourly-regression-2026-10-16-1845/report.md) exposed that assertion as its sole failure: 2,821 passed, 1 failed, 0 skipped out of 2,822 tests. That historical failure is retained in the compressed Presentation run log and TRX; the later source correction does not change that receipt.

[GridDefaultBaseline.csproj](GridDefaultBaseline.csproj) links the original [GridTests.cs](../../tests/RPF.Presentation.Tests/GridTests.cs), using the composed product DLLs under `artifacts/font-converters-composed-v6/actor`. Root independently executed only the modified `ConstraintsAndOwnershipAreValidated` case: **1 passed, 0 failed, 0 skipped**, recorded in [focused-run.log.gz](records/focused-run.log.gz). This focused result verifies the corrected section, including its existing constraints and ownership assertions.

[inputs-before.sha256](records/inputs-before.sha256) records 29 runtime DLL inputs; [inputs-after-check.txt](records/inputs-after-check.txt) contains 29/29 OK checks. These input guards identify the focused runtime without retaining build outputs. The focused test is separate from the hourly suites and does not establish a successful full-suite run after the correction. The next execution of existing suites/examples must be no earlier than **2026-10-16 19:45:42 UTC**.

Documentation preparation ran no builds, tests, or samples and changed no product or test sources.

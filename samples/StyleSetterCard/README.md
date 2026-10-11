# Style setter card

`StyleSetterView` uses ordinary WPF Style, Setter and Trigger markup. Its width is 42 until Height becomes 24, when the trigger makes Width 84. Restoring Height clears the trigger's width contribution.

Run the [Operations Dashboard](../OperationsDashboard/README.md) and choose **Style setter card** to try the view in the showcase.

The view and code-behind are unchanged between the portable and WindowsWpf backends. Resolve the application's real `ReactiveUI.RPF.Sdk` package version, then build this library with `-p:RPFBackend=Portable` or `-p:RPFBackend=WindowsWpf`. The historical StyleSetters validation sources are catalogued in [validation/COHORTS.md](../../validation/COHORTS.md).

The applied style is sealed. Replace its definition by assigning another Style rather than editing the applied setters. See the [setter guide](../../docs/style-setters.md) for supported behavior and remaining gaps.

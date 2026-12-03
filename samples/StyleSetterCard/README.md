# Style setter card

`StyleSetterView` uses ordinary WPF Style, Setter and Trigger markup. Its width is 42 until Height becomes 24, when the trigger makes Width 84. Restoring Height clears the trigger's width contribution.

The view and code-behind are unchanged between the portable and WindowsWpf backends. Resolve the application's real `RPF.Sdk` package version, then build this library with `-p:RPFBackend=Portable` or `-p:RPFBackend=WindowsWpf`. The repository's `validation/COHORTS.md (cohort StyleSetters); license: third-party/dotnet-wpf/LICENSE.TXT` project runs the same files through the actual source SDK, using local portable project references in place of packaged runtime references.

The applied style is sealed. Replace its definition by assigning another Style rather than editing the applied setters. See the [setter guide](../../docs/style-setters.md) for supported behavior and remaining gaps.

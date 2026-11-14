# Calendar and DatePicker language behavior

The native WPF and portable projects compile the same TUnit tests from
`tests/RPF.Presentation.Tests/CalendarLanguageTests.cs` and
`tests/RPF.Presentation.Tests/FrameworkLanguageInheritanceTests.cs`.

The tests cover explicit, inherited and styled language selection, default-language
current-culture fallback, language changes, application first-day precedence,
Gregorian formatting for Persian language, and inherited language notifications
on previously unobserved framework elements and content elements.

Calendar header, weekday and month-tile labels are not covered by this suite;
the current portable presentation still uses the process culture for those labels.
Custom inherited-property tests also verify attachment and removal histories,
local-value precedence, and promotion to self-owned inherited storage during an
earlier property callback in the same attachment.

Run the native oracle on Windows with:

```powershell
dotnet run --project validation/CalendarLanguage/WpfOracle.csproj -- --report-trx --coverage --coverage-output-format cobertura
```

Run the portable tests on each supported host with:

```powershell
dotnet run --project validation/CalendarLanguage/Rpf.csproj -- --report-trx --coverage --coverage-output-format cobertura
```

For a net10 build, restore and run with `-p:TargetFramework=net10.0`. The two
projects share an intermediate directory, so run them sequentially and restore
when switching projects or target frameworks.

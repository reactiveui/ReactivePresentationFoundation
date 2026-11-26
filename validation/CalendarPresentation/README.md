# Calendar default presentation

On 26 November 2026, shared calendar tests were expanded around the minimum and
maximum supported dates, range-bound cells, active-view refresh, content and
style bindings, and property-notification order. Genuine WPF 11 passed 35
cases on Windows; RPF passed 40 cases on Windows and Fedora 45. The RPF
presentation assembly was freshly built on each platform with no warnings or
errors. Fedora used the same Windows-built managed test runner with its fresh
Fedora presentation assembly. These detached-control tests do not establish
physical input, complete hover or reentrant visual-state behavior, pixel-level
parity, macOS behavior, or Native AOT support.

On 26 November 2026, six shared `CalendarVisualLanguageTests` passed against
genuine WPF 11 on Windows and RPF on Windows and Fedora 45, using .NET 11.0.0.
The added cases verify that a calendar item's own language controls weekday,
month-header and month-tile text after a refresh, and that a right-to-left item
reverses the decade-header endpoints. The tests use detached controls and do not
establish pixel-level parity or physical keyboard behavior. The WPF host trace
in `C:/Temp/rpf-calendar-wpf-oracle-ga/host-trace.txt` records the pinned core
and Windows Desktop 11.0.0 runtimes.

`CalendarPresentationTests.cs` is compiled unchanged against genuine Windows WPF 11 and RPF. The tests initialize each control explicitly, then exercise public template parts and routed button clicks. They do not require a native window or WinForms.

The fifteen shared calendar cases cover:

- Deferred template activation and forty-two day cells with seven weekday headings.
- Month navigation without selection changes, day clicks, and inactive-day navigation.
- Pointer selection before mouse release and a centered natural-width template root.
- Blackout insertion, range edits and clearing.
- Display bounds, hidden dates and disabled page buttons.
- Month/year/decade headers, tiles and drill navigation.
- CalendarItemStyle, CalendarDayButtonStyle and CalendarButtonStyle propagation.
- Local day-property precedence through selection and style changes.
- Stable public day brushes through selection and blackout changes, including custom styles.
- SelectionMode.None, today state and replacement of multiple selections.
- Local template precedence, clearing local templates, and retired-part interaction.

Two additional portable-only tests check that the first layout already shows selected and blackout state colors without creating local brush values, and that blackout overlays track range edits and clearing. A scoped test executor supplies deterministic portable text measurement and restores the previous measurer afterward. Separate intermediate directories keep the native and portable projects' restore assets independent.

Three additional shared `FrameworkElementTemplateStyleTests` isolate the underlying style contract: parent-template style bindings and their setters beat implicit styles, local styles and null mask them until cleared, and a template-supplied null masks implicit styles. These tests avoid first-party themes and native text measurement.

Run the native oracle on Windows:

```powershell
dotnet run --project validation/CalendarPresentation/WpfOracle.csproj -- --coverage --coverage-output-format cobertura --results-directory validation/local-results/calendar-wpf
```

Run the RPF candidate:

```powershell
dotnet run --project validation/CalendarPresentation/Rpf.csproj -- --coverage --coverage-output-format cobertura --results-directory validation/local-results/calendar-rpf
```

To test a prebuilt .NET 10 candidate without rebuilding product references:

```powershell
dotnet restore validation/CalendarPresentation/Rpf.csproj -p:TargetFramework=net10.0 -p:RestoreRecursive=false
dotnet run --no-restore --project validation/CalendarPresentation/Rpf.csproj -p:TargetFramework=net10.0 -p:BuildProjectReferences=false -- --progress off --coverage --coverage-output-format cobertura --results-directory validation/local-results/calendar-rpf10-verified
```

Verification on Windows, 14 November 2026: genuine WPF 11 passed **18/18** shared tests; the RPF .NET 10 candidate passed **20/20**, including both portable visual tests. The candidate test project and combined product build had zero warnings and errors. Mtpunittest MCP found no missed coverage in `CalendarDayButton.DefaultTemplate.cs`. Interaction coverage remains partial around modifier selection, extreme dates, missing/custom template parts and keyboard forwarding. The blackout regression records actual stroked geometry commands and checks that removing the range removes that drawing.

These results cover the focused Windows run. Portable .NET 11 execution, Linux, macOS and Native AOT require their respective verification runs.

The default presentation uses portable text buttons, a six-week day grid and twelve period tiles. Its colors and spacing are portable theme choices. It does not reproduce platform-specific WPF theme artwork. Drag selection, hover-range highlighting, custom weekday-title templates, complete keyboard/RTL behavior and Native AOT verification are outside these tests. The separate DatePicker presentation tests cover the host's day-mouse-release and preview-key close behavior. Passing these focused tests does not establish full Calendar parity.

`CalendarVisualLanguageTests` additionally checks inherited French month headers,
weekday headings and month tiles, German month tiles after navigation, and dynamic
language changes with default or explicit week starts. Native WPF retains existing
labels after a language change when the week start was set explicitly; changing
the display date refreshes them using the new language. The portable implementation
preserves that behavior and uses the existing Gregorian culture resolver for labels.
On Windows, 14 November 2026, the WPF 11 project passed **21/21** tests and the RPF
.NET 11 project passed **23/23**, with zero build warnings or errors. Before the
label fix all three added tests failed against RPF. These cases do not establish
exhaustive formatting parity across every culture.

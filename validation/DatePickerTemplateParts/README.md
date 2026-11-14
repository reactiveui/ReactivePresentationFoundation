# DatePicker custom template parts

This batch connects custom `PART_Button` and `PART_Popup` parts, moves the
persistent calendar between replacement templates, synchronizes calendar
selection/navigation, and defers a parented popup's opening until after `Loaded`.
It does not install a Calendar or DatePicker default template.

The shared TUnit tests run against genuine Windows WPF 11 through
`Oracle/Oracle.csproj` and against candidate RPF assemblies through
`FocusedTests/FocusedTests.csproj`. The latter also includes the existing Popup
and CalendarDatePicker tests. `CandidateDir` can override the candidate assembly
directory; its default is the framework's Debug output for each target runtime.
The native-only `NATIVE_WPF` constant enables the oracle's STA executor; portable
tests do not require Windows COM apartments.

```powershell
dotnet test --project validation/DatePickerTemplateParts/Oracle/Oracle.csproj
dotnet test --project validation/DatePickerTemplateParts/FocusedTests/FocusedTests.csproj
```

For coverage, select one framework per invocation and give each output a unique
name. The coverage extension cannot concurrently write two frameworks to one
explicit output file.

```powershell
dotnet test --project validation/DatePickerTemplateParts/FocusedTests/FocusedTests.csproj --framework net10.0 -- --coverage --coverage-output-format cobertura --coverage-output datepicker-net10.cobertura.xml
dotnet test --project validation/DatePickerTemplateParts/FocusedTests/FocusedTests.csproj --framework net11.0 -- --coverage --coverage-output-format cobertura --coverage-output datepicker-net11.cobertura.xml
```

Native WPF observations preserved by the tests:

- Changing `IsDropDownOpen` without a popup raises no calendar presentation events.
- A parented, unloaded popup retains local `IsOpen=true` while its effective value
  is coerced to false. Its opening occurs at Input priority after `Loaded`.
- Opening and then closing a DatePicker before load retains that popup request;
  genuine WPF opens it on load and restores the picker's open state. Replacement
  templates transfer the calendar and open only the current popup.
- Picker-originated selection produces two selection notifications during native
  coercion; calendar-originated selection produces one. Reentrant replacements
  preserve the same removed/added payloads and published picker/calendar state.
- Clearing selection without `PART_TextBox` retains the previous text. A template
  with the editor clears it. Selecting another date in the displayed month retains
  the existing display-date anchor.

The oracle verifies custom-template lifecycle and the covered selection behavior.
Default styles, complete calendar presentation, keyboard/focus and pointer
gestures, accessibility fallback content, and complete DatePicker property/API
parity remain outside this batch. This does not establish Native AOT support or
full WPF parity.

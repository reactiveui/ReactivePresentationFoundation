# DatePicker default presentation

The genuine Windows WPF 11 oracle links the same TUnit tests used by the portable
presentation suite. It checks deferred theme chrome and template activation,
canonical editor/button/popup parts, popup placement, selection and formatting,
local and application-style template precedence, independent instances and layout.
It also covers live calendar presentation properties, day mouse-release closing,
keyboard acceptance/cancellation, and native FlowDirection binding materialization
during framework tree attachment and removal. Programmatic calendar selection and
raised button click events retain the open request.

The popup ownership cases cover closed logical membership, replacement, clearing,
live inherited context, replacement during child initialization, and retaining the
same visual parent through close/reopen. The existing deterministic-host Popup
suite additionally checks failed host creation, disposal, focus restoration,
placement rollback, nested surfaces and owner shutdown.

Run the native reference on Windows:

```powershell
dotnet run --project validation/DatePickerDefaultPresentation/Oracle/Oracle.csproj -- --report-trx --results-directory validation/local-results/datepicker-default-oracle
```

After building the candidate framework, run the same tests against its prebuilt
portable assemblies. The optional regression group adds existing binding ownership,
local-value, subscription, context and inheritance tests without rebuilding products:

```powershell
dotnet run --project validation/DatePickerDefaultPresentation/FocusedTests/FocusedTests.csproj -f net10.0 -p:IncludeFrameworkRegressions=true -p:EnableProjectAnalyzers=true -- --coverage --coverage-output-format cobertura
```

The theme activates Short date formatting, today highlighting, a one-unit border
and a two-unit inset at initialization. Detached controls retain WPF's preceding
Long format, disabled today highlighting and zero border/inset. Application values
and styles keep their precedence over these theme defaults.

DatePickerTextBox has a deferred `PART_Watermark` ContentControl. Inside a picker it
shows `Select a date`; standalone it shows `<Enter text here>`. The watermark is
not editable text or a pointer target. It contributes width while transparent,
so clearing or selecting a date does not collapse the editor to its button width.
The default template controls its opacity without replacing application template
state definitions.

Popup retains a private ContentPresenter root between presentations. Popup owns
its Child logically; each transient Window hosts the reusable root visually.
Closing disposes that Window and unloads the root, while clearing Child releases
its logical and visual ownership. Native WPF's private root implementation is
different; the tested ownership and reopening behavior matches the reference.

On 2026-11-14, the Windows WPF 11 oracle passed **53/53** cases. The Windows .NET 10
candidate passed **165/165** cases with the regression group and all four project
analyzer packages enabled, with zero build warnings/errors. Automated pointer
checks use native routed mouse events and the portable pointer-dispatch API,
including repeated shown-popup lifetimes with two-way bindings and the planner's
synchronous Calendar/ListBox/DatePicker coordination pattern. Desktop automation
is checked separately in the dashboard; physical input delivery remains unverified.

The portable template uses a solid gray border and a compact calendar glyph rather
than the Windows theme's gradient border and calendar artwork. These are portable
theme visuals; this validation does not establish pixel parity or full DatePicker
behavioral parity. The canonical template parts continue to own editor, button and
popup behavior, and application styles and local templates take precedence.
This validation does not establish complete focus/keyboard/input parity or an
end-to-end Native AOT publishing result.

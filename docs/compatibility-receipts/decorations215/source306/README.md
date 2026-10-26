# Completed local-expression publication certificates

Follow-up: [source307](../source307/README.md) captures actual selected producer
identities through ordinary resolution and adds native inherited-current controls.

This C# increment extends source305's internal inspection path to ordinary
completed local binding transfers. A sparse property-identity set records that
the most recent actual Core storage acceptance belonged to a local-expression
publication. It is updated beside accepted metadata-coercion state, before owner
storage callbacks and reactive delivery. Equal writes update it too.

The certificate contains no expression, value, owner, phase or candidate
references. Detached frozen storage copies copy the set independently. Runtime
`AcceptedEntries`, modifier reservations and source adjudication are unchanged.
Inspection prefers an existing retained accepted entry; otherwise a completed
local-expression certificate supplies local expression provenance. Uncertified
effective writes remove the certificate. No raw expression getter, coercer,
comparer or theme lookup is called by inspection.

This remains an internal partial path. A publication-kind certificate cannot
classify ordinary refreshes that select an expression through a nonexpression
phase. Such writes deliberately return unavailable unless an accepted entry
independently certifies local ownership. Capturing the actual selected source
during preparation and certifying all lower/default/template producers remains
necessary before exposing the canonical public helpers. Template instance and
dynamic-definition membership also remain outstanding.

## Validation (Windows, 2026-10-26)

Using the isolated pinned SDK described in source305:

```text
dotnet build tests/RPF.WindowsBase.Tests/RPF.WindowsBase.Tests.csproj -c Release -f <TFM> --nologo
dotnet tests/RPF.WindowsBase.Tests/bin/Release/<TFM>/RPF.WindowsBase.Tests.dll --coverage --coverage-output-format cobertura --results-directory <results> --report-trx
dotnet build tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj -c Release -f <TFM> --nologo
dotnet tests/RPF.Presentation.Tests/bin/Release/<TFM>/RPF.Presentation.Tests.dll --results-directory <results> --report-trx
```

Both WindowsBase Release builds: zero warnings/errors. Both full TUnit modules:
**981 passed, zero failed, zero skipped**, on net10.0 and net11.0. The completed
binding test no longer inserts `SetCurrentValue` before its final inspection.
Four additional cases cover equal binding retransfers and clear, rejected literal
preparation preserving the accepted binding, nested observer replacement, and
postacceptance observer failure. Pending binding getter inspection, callback
counters, retained modifier and literal replacement cases remain covered.

Both Presentation Release builds: zero warnings/errors. Each full TUnit module:
**5886 passed, 1 failed, 1 skipped, 5888 total**. The failure is the existing
`FileDialogTests.SymbolicLinksRespectDereferenceOption`: Windows reports
`A required privilege is not held by the client` when creating a symbolic link.
The skip is the existing isolated Linux native file-dialog check. The symlink
test was not modified or suppressed; the user was asked which environment option
to use. These runs are not represented as fully passing presentation acceptance.

MTP MCP inspected source306 net10 coverage:
`C:/Temp/rpf-source306-final10/426e7835-b2ef-42ae-a148-74681d4087af.cobertura.xml`.
`DependencyObject.AcceptedStorage.cs` has no missed coverage. The source-inspection
file's missed lines and partial branches are in existing unrelated methods.
Logs, TRX and raw reports remain under `C:/Temp/rpf-source306-*`.

Initial source/test builds caught member ordering, a Boolean simplification,
static lambda and line-length diagnostics; all were fixed without suppressions.
No new native WPF, Linux, full-solution, or Native AOT certification is claimed.

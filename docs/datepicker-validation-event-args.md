# Date-picker validation event arguments

`System.Windows.Controls.DatePickerDateValidationErrorEventArgs` is a public, unsealed `EventArgs` subclass in PresentationFramework. Its constructor stores the supplied `Exception` and `Text` references unchanged. Both payloads accept null; empty or unusual text is retained without parsing or normalization. The payload properties have private setters.

`ThrowException` starts as `false`. Its public setter unconditionally stores the requested value, including `true` when `Exception` is null. Changing the flag does not alter either payload, parse text, or throw the stored exception. This class supplies event data only; it does not establish DatePicker control integration or event dispatch.

```csharp
var error = new FormatException("Invalid date");
var args = new System.Windows.Controls.DatePickerDateValidationErrorEventArgs(error, "invalid");
args.ThrowException = true; // Records a flag; no exception is thrown here.
```

The implementation follows the [complete retained dotnet/wpf v10.0.0 source](../validation/DatePickerDateValidationErrorParityV1259/Guidance/DatePickerDateValidationErrorEventArgs.cs.txt), with its MIT license and SHA-256 pins in the same Guidance directory. It uses oblivious nullable annotations and explicit accessors to preserve the intended SDK public accessor metadata without compiler-generated accessor attributes.

Accepted on .NET 10 in the [2026-10-17 evidence seal](validation/datepicker-validation-event-args-2026-10-17/README.md): five focused tests passed; the official-reference caller passed against the six physical candidate assemblies; whole-file coverage reached 10/10 executable lines (100%), with no executable branches (N/A). Raw and semantic public/protected metadata both match Microsoft.WindowsDesktop.App.Ref 10.0.13, with 179 leaf mutation controls rejected. Strict framework-third and net10 facade builds each reported zero warnings/errors. Six-module PDB identity and all 1,051 source documents were verified.

The [validation harness](../validation/DatePickerDateValidationErrorParityV1259/README.md) and sealed source/hash receipts support this primitive-only acceptance. Historical failed builds remain in the dossier. This does not establish DatePicker control integration, whole-WPF parity, acceptance on other target frameworks or Windows-runtime replay.

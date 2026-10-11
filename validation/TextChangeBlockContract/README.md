# Text editor change-block contract

`Shared/TextChangeBlockTests.cs` runs against genuine WPF 11.0.0 and RPF with TUnit assertions. It creates no native windows. The WPF history cases install and measure a minimal `PART_ContentHost` template to initialize the native undo manager; unattached WPF editors otherwise report no available history.

The fixture covers nested event deferral, the deferred `Text` dependency property, current selection content, binding synchronization and source/property callback reentrancy, event and property callback exceptions, bounded history, open-block history guards, and grouped undo/redo. Exact `TextChangedEventArgs.UndoAction` and `Changes` transcripts cover insertions, deletions, overlapping and adjacent replacements, edits that restore the original text, separated edits, direct assignments, and multiline append.

The presentation test project also links the shared fixture. The dedicated projects allow focused verification without compiling unrelated test fixtures.

## Windows

Use an installed .NET 11 GA host and pin the nested generator runtime as well as the parent build:

```powershell
$env:DOTNET_HOST_PATH = 'C:/Temp/rpf-dotnet-11-ga/dotnet.exe'
$env:RuntimeFrameworkVersion = '11.0.0'
$env:RollForward = 'Disable'
$env:MinVerVersionOverride = '11.0.0'
$env:DOTNET_PROCESSOR_COUNT = '4'
& $env:DOTNET_HOST_PATH run --project validation/TextChangeBlockContract/Wpf/Wpf.csproj -p:UseSharedCompilation=false -- --output Detailed
& $env:DOTNET_HOST_PATH build validation/TextChangeBlockContract/Rpf/Rpf.csproj --artifacts-path C:/Temp/rpf-change-block-artifacts -p:UseSharedCompilation=false -m:4
& $env:DOTNET_HOST_PATH C:/Temp/rpf-change-block-artifacts/bin/Rpf/debug/Rpf.dll --output Detailed --coverage --coverage-output-format cobertura
```

## Linux

The RPF fixture is portable `net11.0`. Use the same pinned runtime variables and a Linux artifact directory. The genuine WPF oracle requires Windows.

```bash
export DOTNET_HOST_PATH=/opt/rpf/dotnet/dotnet
export RuntimeFrameworkVersion=11.0.0 RollForward=Disable MinVerVersionOverride=11.0.0 DOTNET_PROCESSOR_COUNT=4
"$DOTNET_HOST_PATH" build validation/TextChangeBlockContract/Rpf/Rpf.csproj --artifacts-path /home/rpf/textchangeblock-artifacts -p:UseSharedCompilation=false -m:4
"$DOTNET_HOST_PATH" /home/rpf/textchangeblock-artifacts/bin/Rpf/debug/Rpf.dll --output Detailed --coverage --coverage-output-format cobertura
```

Inspect the resulting Cobertura report with `Mtpunittestmcp` for `TextBoxBase`, `TextChangeAccumulator`, `TextBox`, `RichTextBox`, and `FlowDocument`. These focused observations do not establish full public API parity or Native AOT verification.

## Existing editor regressions

`Regression/Regression.csproj` links the existing `TextBoxTests`, `TextBoxParityTests`, `TextBoxTextChangedOrderTests`, and `RichTextBoxTests` fixtures, including the Aero2 theme used by their geometry assertions. These 48 existing cases can run independently of the wider presentation test suite.

The corrected native contract keeps programmatically inserted `SelectedText` selected, resets selection for explicit `Text` assignments, and preserves selection during `AppendText`. Older order/navigation fixtures now use those native semantics rather than relying on the previous caret collapse or append-to-end behavior.

Append uses local insertion and exact-type paragraph splitting, preserving unrelated paragraphs and original inline identities. Native cases cover single-line and multiline standard/derived `Run`, `Span`, and final `Hyperlink` scopes, including the exact new inline types. The topology-rebuilding range fallback is not used for append.

`RegisteredOnly/RegisteredOnly.csproj` runs with reflection fallback disabled and automatic application registrations disabled. It verifies an explicitly registered custom run splits with its exact type and formatting, while an unknown custom split type is rejected before any document mutation, event, or history entry. Applications normally receive generated registrations; dynamically supplied types must use the existing `TextElementSplitTypeRegistry.Register(typeof(T))` contract. This checks the registered-only managed path and does not claim a Native AOT publish verification.

## Exception recovery oracle and verified snapshots

On 2026-11-26 the shared genuine WPF 11.0.0 oracle passed 55/55 cases. `ThrowingReentrantPropertySynchronization` verifies that a callback which appends `c` and throws while publishing `ab` leaves both `Text` and selected content at `abc`, and that a later append produces `abcd` in both views. `ThrowingRecoveryPropertySynchronization` also arms a second callback for `abc` which would append `d` and throw. WPF retains the original `first` exception, resolves the accepted content as `abc` without invoking that second callback, and accepts a later append as `abce`. Its exact transcript is `first|abc:abc|abce:abce`.

RPF recovery uses the existing accepted deferred current-value reference to expose the edited content without another property-change publication. Repeating an ordinary property write during recovery instead produced `second|abc:abcd|abcde:abcd`, replacing the original exception and splitting the property from editable content.

The final Windows and Fedora .NET 11.0.0 runs each passed the shared contract 55/55, registered-only tests 2/2, existing TextBox/RichTextBox tests 346/346, FlowDocument tests 49/49, and TextChangedEventArgs tests 8/8. Core and Framework were compiled from source on each platform; final Framework and test leaf builds had zero warnings and errors. The broader fixtures were linked into the regression project through an external MSBuild targets file, with existing helper fixtures and class filters. The original four-fixture regression project had separately passed 48/48 before the exception-recovery changes; those cases are included in the final 346 editor cases.

These are the exact tested dependency SHA256 snapshots:

| Platform | Assembly | SHA256 |
| --- | --- | --- |
| Windows x64 | PresentationCore.dll | `2FED06AAA75B3328B144DF4E25A2A8E508B75DCF5BDFA67B79BC39B7616FFCFC` |
| Windows x64 | PresentationFramework.dll | `D938B355ECE949EC176EECEB91D62FC00343172E5BFAFC7D5D28552F3F4A129B` |
| Fedora x64 | PresentationCore.dll | `aab31e0c8483f900631e7f9d5ea087c94ef0da811fa9763cfe740de42936e3ef` |
| Fedora x64 | PresentationFramework.dll | `1f9f5ea4f911e4307e8fc8fc271c3350f83232cebc9145d0b3835eb22a966280` |

The tested text source hashes are `C650F1FED788FAD22A8161FBDFC8E4076FB999863C93F1CC52B44110DF006596` for `TextBox.ChangeBlocks.cs` and `8421436191AA3843B272BF1954DE1770A669448921AEAD1666682F7C609CCCAD` for `Shared/TextChangeBlockTests.cs`. Detailed local logs use `C:/Temp/rpf-change-block-recovery-*.log` on Windows and `/home/rpf/textchangeblock-recovery-*.log` on Fedora. The 34-file source hash manifest is `C:/Temp/rpf-change-block-recovery-source-hashes.json`.

These dependency snapshots precede the pointer work's final 3D capture-ancestry helper; these text results do not verify that later Core source change. The final text and Framework recovery source is included. The shared contract opens no native windows. macOS execution/compilation, Native AOT publication, full-suite verification, and full WPF public API parity are not established by these results. Fresh focused coverage inspected through Mtpunittestmcp reported no missed lines in `TextBox.ChangeBlocks.cs`, with two unrelated partially covered branches.

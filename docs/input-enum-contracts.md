# Input enum contracts

PresentationCore now declares 21 `System.Windows.Input` enums that describe input-related values: pointer capture and cursor choices, keyboard and mouse state, text and speech input hints, stylus and tablet capabilities, touch actions, and manipulation options. They provide names and numeric values that APIs can exchange. Declaring these enums does not itself read an input device or deliver keyboard, mouse, stylus, touch, IME, speech, or gesture events.

The declarations match the pinned WindowsDesktop 10.0.13 `PresentationCore` reference metadata exactly: 21 types and 189 public field rows, consisting of 168 named constants and one underlying-value field per enum. All use `Int32` storage except `KeyStates`, which uses `Byte`. The authoritative values are shown below; hexadecimal values are included for bit masks where they make the masks easier to recognize.

| Enum | Values | Meaning and notes |
|---|---|---|
| `CaptureMode` | `None=0`, `Element=1`, `SubTree=2` | Capture scope choices. |
| `CursorType` | `None=0`, `No=1`, `Arrow=2`, `AppStarting=3`, `Cross=4`, `Help=5`, `IBeam=6`, `SizeAll=7`, `SizeNESW=8`, `SizeNS=9`, `SizeNWSE=10`, `SizeWE=11`, `UpArrow=12`, `Wait=13`, `Hand=14`, `Pen=15`, `ScrollNS=16`, `ScrollWE=17`, `ScrollAll=18`, `ScrollN=19`, `ScrollS=20`, `ScrollW=21`, `ScrollE=22`, `ScrollNW=23`, `ScrollNE=24`, `ScrollSW=25`, `ScrollSE=26`, `ArrowCD=27` | Cursor identifiers. |
| `ImeConversionModeValues` `[Flags]` | `DoNotCare=-2147483648 (0x80000000)`, `Native=1`, `Katakana=2`, `FullShape=4`, `Roman=8`, `CharCode=16`, `NoConversion=32`, `Eudc=64`, `Symbol=128`, `Fixed=256`, `Alphanumeric=512` | Mode bits are powers of two. The signed `DoNotCare` sentinel is `Int32.MinValue`; this enum intentionally has no zero-valued named member. |
| `ImeSentenceModeValues` `[Flags]` | `DoNotCare=-2147483648 (0x80000000)`, `None=0`, `PluralClause=1`, `SingleConversion=2`, `Automatic=4`, `PhrasePrediction=8`, `Conversation=16` | Sentence-mode bits plus the signed `DoNotCare` sentinel. |
| `InputMethodState` | `Off=0`, `On=1`, `DoNotCare=2` | Input-method state labels. |
| `InputMode` | `Foreground=0`, `Sink=1` | Input mode labels. |
| `InputScopeNameValue` | `Xml=-4`, `Srgs=-3`, `RegularExpression=-2`, `PhraseList=-1`, `Default=0`, `Url=1`, `FullFilePath=2`, `FileName=3`, `EmailUserName=4`, `EmailSmtpAddress=5`, `LogOnName=6`, `PersonalFullName=7`, `PersonalNamePrefix=8`, `PersonalGivenName=9`, `PersonalMiddleName=10`, `PersonalSurname=11`, `PersonalNameSuffix=12`, `PostalAddress=13`, `PostalCode=14`, `AddressStreet=15`, `AddressStateOrProvince=16`, `AddressCity=17`, `AddressCountryName=18`, `AddressCountryShortName=19`, `CurrencyAmountAndSymbol=20`, `CurrencyAmount=21`, `Date=22`, `DateMonth=23`, `DateDay=24`, `DateYear=25`, `DateMonthName=26`, `DateDayName=27`, `Digits=28`, `Number=29`, `OneChar=30`, `Password=31`, `TelephoneNumber=32`, `TelephoneCountryCode=33`, `TelephoneAreaCode=34`, `TelephoneLocalNumber=35`, `Time=36`, `TimeHour=37`, `TimeMinorSec=38`, `NumberFullWidth=39`, `AlphanumericHalfWidth=40`, `AlphanumericFullWidth=41`, `CurrencyChinese=42`, `Bopomofo=43`, `Hiragana=44`, `KatakanaHalfWidth=45`, `KatakanaFullWidth=46`, `Hanja=47` | Input-scope labels, including the four negative values. |
| `InputType` | `Keyboard=0`, `Mouse=1`, `Stylus=2`, `Hid=3`, `Text=4`, `Command=5` | Input category labels. |
| `KeyStates` `[Flags]`, `Byte` | `None=0x00`, `Down=0x01`, `Toggled=0x02` | Two independent state bits. |
| `ManipulationModes` `[Flags]` | `None=0x0000`, `TranslateX=0x0001`, `TranslateY=0x0002`, `Translate=0x0003`, `Rotate=0x0004`, `Scale=0x0008`, `All=0x000F` | `Translate` is `TranslateX | TranslateY`; `All` is `Translate | Rotate | Scale`. |
| `MouseButton` | `Left=0`, `Middle=1`, `Right=2`, `XButton1=3`, `XButton2=4` | Mouse button identifiers. |
| `MouseButtonState` | `Released=0`, `Pressed=1` | Button state labels. |
| `RestoreFocusMode` | `Auto=0`, `None=1` | Focus restoration choices. |
| `SpeechMode` | `Dictation=0`, `Command=1`, `Indeterminate=2` | Speech mode labels. |
| `StylusButtonState` | `Up=0`, `Down=1` | Stylus button state labels. |
| `StylusPointPropertyUnit` | `None=0`, `Inches=1`, `Centimeters=2`, `Degrees=3`, `Radians=4`, `Seconds=5`, `Pounds=6`, `Grams=7` | Units associated with stylus point properties. |
| `SystemGesture` | `None=0`, `Tap=16`, `RightTap=18`, `Drag=19`, `RightDrag=20`, `HoldEnter=21`, `HoldLeave=22`, `HoverEnter=23`, `HoverLeave=24`, `Flick=31`, `TwoFingerTap=4352` | Gesture identifiers; values are protocol constants, not a promise that a platform recognizes or raises each gesture. |
| `TabletDeviceType` | `Stylus=0`, `Touch=1` | Tablet device category labels. |
| `TabletHardwareCapabilities` `[Flags]` | `None=0x00000000`, `Integrated=0x00000001`, `StylusMustTouch=0x00000002`, `HardProximity=0x00000004`, `StylusHasPhysicalIds=0x00000008`, `SupportsPressure=0x40000000` | Capability bits, including the high `SupportsPressure` bit. |
| `TextCompositionAutoComplete` | `Off=0`, `On=1` | Text-composition autocomplete labels. |
| `TouchAction` | `Down=0`, `Move=1`, `Up=2` | Touch action labels. |

`[Flags]` marks values intended to be combined as bit masks. For example, `ManipulationModes.Translate` has value `0x0003`, the OR of bits `0x0001` and `0x0002`. `ImeConversionModeValues.DoNotCare` is a special signed sentinel, not a mask of ordinary mode options. The missing zero member in that enum and the negative `DoNotCare` values are intentional parts of the metadata contract.

## What was verified

The strict PresentationCore v127 Release gate passed with 32.40 seconds, 0 warnings, and 0 errors. Its actual assembly metadata matches all 21 canonical enum declarations and all 189 public field rows with no owner exemptions. Source, dependency, build-input, and inventory guards passed. Conditional scoped `SuppressMessage` attributes used to satisfy analyzers are absent from the Release metadata.

This is declaration-only coverage, not executable behavior coverage. The produced PE has zero method definitions on these enum types, and its matching portable PDB (same full GUID, stamp, and age) has zero source sequence points for the 21 source files. The proof is retained in `validation/InputEnumContractsParity/records-root-v127/declaration-proof.json` for MVID `dae87b65-37f4-436c-b683-ea7df9dbeefb`; coverage is therefore N/A for this precisely proven cohort. This does not assign any runtime or test coverage percentage to PresentationCore as a whole.

The canonical comparison was independently reproduced, passed its self-check, and rejected all 19 retained negative controls. Canonical evidence describes the WindowsDesktop 10.0.13 reference metadata only; no Microsoft code was executed. See [the parity gate README](../validation/InputEnumContractsParity/README.md) and its retained comparison records for the detailed method and artifacts.

## Current runtime metadata note — 18 October 2026

`TabletHardwareCapabilities` now follows the genuine WPF runtime's
`Serializable` flag. WPF's generated reference assembly omits that flag, so
the earlier exact-REF result above remains a historical result for its recorded
actor. See the [current contract guide](serializable-enum-contracts.md) and
[four-target validation record](validation/serializable-enums-2026-10-18/README.md).

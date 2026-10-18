# WPF enum definition baseline

The 2026-10-18 compiled metadata inventory found all **310 of 310 in-scope genuine public top-level enum definitions in their expected assembly owners**: zero missing from the expected owner and zero missing everywhere. This closes the original 62-definition worklist below in the pinned candidate set. It does not certify every constant, attribute, runtime behavior or Windows backend, and is not an overall WPF completion percentage.

The [validation packet](validation/enum-compiled-baseline-2026-10-18/README.md) retains the manifest, input hashes, compressed raw report, tool source and actual execution receipts. The candidate is a mixed reviewed set: fresh SDK graph outputs, an older Ribbon output, UIAutomationTypes interface-build output and ten owner package payloads. It is not a claim that all assemblies were rebuilt from one current commit. Seventeen of nineteen candidate owners have inputs; PresentationUI and System.Windows.Presentation are explicitly absent. Another 31 genuine owners containing 442 public top-level enums are outside this denominator.

The raw report retains `WrongOwnerNames = 5` and `DuplicateCandidateNames = 1`. These are legitimate observations of the five physically distinct `Microsoft.Windows.Themes.ScrollGlyph` definitions, each also present in its correct genuine owner. They must not be normalized to zero.

## Full declaration and constant audit

The subsequent [full metadata audit](validation/enum-full-metadata-audit-2026-10-18/README.md) completed **930 extractions with zero extraction errors and 620 exact comparisons** against the same mixed candidate snapshot: **REF 284 equal / 26 different; runtime 294 equal / 16 different**. The actual v3514 run exited 1 because all 42 differences remain failures. Every changed path is a type attribute or type flag. No declared field, literal name/value/type/flag/attribute, underlying type, or raw Constant type-code/blob difference was observed within this scope. The packet retains the complete compressed raw output, final tool source, four manifests, actual receipts and a readable [42-row inventory](validation/enum-full-metadata-audit-2026-10-18/differences.md).

The 26 REF differences comprise 25 COM-attribute rows (21 UIAutomationTypes, NavigateDirection, and three ReachFramework enums) plus WindowsBase TextFormattingMode's `TypeForwardedFromAttribute`. These candidate declarations match genuine runtime metadata but differ from genuine REF. The 16 runtime differences comprise 14 System.Printing `BeforeFieldInit` flags and two missing `Serializable` flags: PresentationCore TabletHardwareCapabilities and PresentationFramework JournalOwnership. Both new Serializable cases match REF. REF and runtime inherently disagree on these metadata declarations; no normalization or subtraction converts them to passes. A proposed source fix does not change the retained mixed-candidate baseline.

The later [Serializable enum validation](validation/serializable-enums-2026-10-18/README.md)
records the accepted runtime-authoritative correction. It preserves this mixed
candidate as historical evidence while showing runtime 310/310 equality on
`net8.0`, `net9.0`, and `net10.0`, plus the explicit framework-identity boundary
for `net11.0`.

The earlier v3511 attempt failed bootstrap with 930 extraction errors and is retained only as failed evidence. Root fixed the metadata context's core assembly identity and rebuilt v3513 before the completed run. The packet separately retains root's official-runtime package preflight stdout and [passing actual-helper controls](validation/enum-full-metadata-audit-2026-10-18/controls/README.md): two narrow baselines, eleven actual PE mutants and three structured preflight rejections across 16 isolated workers. These one-target controls do not replace the full batch or change its comparison totals. This is neither a fresh unified current-HEAD audit nor a Windows behavior or overall platform completion claim.

## Remaining passive contract inventory

The retained audit found matching enum literals, values and underlying types for all 310 scoped definitions in its mixed candidate snapshot. The 42 full-metadata differences above remain failures. The [follow-up inventory](validation/passive-contract-inventory-2026-10-18/README.md) classifies all 442 excluded enums: 317 belong to Windows Forms, Visual Basic or desktop drawing/design APIs, and 125 to shared .NET ancillary dependencies. The three excluded WPF/UIA ancillary or integration owners contain zero enums. No additional eligible WPF-owned enum was identified; dependency ownership must remain genuine.

The structure discovery snapshot at main `8c5fb9ea`, before root integrated six previously untracked BCL payload types, found **zero additional independent passive structs ready for implementation**. It prioritized seven dependent structures: RoutedEventHandlerInfo, DataGridClipboardCellContent, DataGridCellInfo, StylusPoint, HwndSourceParameters, System.Printing.ValidationResult and PixelFormat. Their dispatch, missing payload, validation, windowing, printing or imaging dependencies require real implementation work. It also identified sixteen nested UIAutomationClient information structures requiring live or cached automation state. The [retained structure inventory](validation/passive-contract-inventory-2026-10-18/structs/inspection.md) records the snapshot's exact owners, dependencies and source coordinates. Existing declarations are discovery exclusions, not fresh parity certifications; subsequent carrier work requires reassessment and this inventory does not close the implementation backlog.

## Original 62-definition worklist

Namespace prefixes apply to every name in the corresponding row.

| Assembly owner | Count | Namespace and enum names | Contract guide |
| --- | ---: | --- | --- |
| WindowsBase | 1 | `System.Security.RightsManagement`: RightsManagementFailureCode | [Rights management](wpf-rights-management-failure-code.md) |
| UIAutomationTypes | 8 | `System.Windows.Automation.Text`: AnimationStyle, BulletStyle, CapStyle, FlowDirections, HorizontalTextAlignment, OutlineStyles, TextDecorationLineStyle; `System.Windows.Automation.Provider`: ProviderOptions | [UI Automation types](wpf-uiautomation-enum-contracts.md) |
| UIAutomationClient | 3 | `System.Windows.Automation`: AutomationElementMode, ClientSideProviderMatchIndicator, PropertyConditionFlags | [Client/provider](wpf-uiautomation-client-provider-enums.md) |
| UIAutomationProvider | 1 | `System.Windows.Automation.Provider`: NavigateDirection | [Client/provider](wpf-uiautomation-client-provider-enums.md) |
| ReachFramework | 28 | `System.Printing`: Collation, ConflictStatus, DeviceFontSubstitution, Duplexing, InputBin, OutputColor, OutputQuality, PageBorderless, PageMediaSizeName, PageMediaType, PageOrder, PageOrientation, PageQualitativeResolution, PagesPerSheetDirection, PhotoPrintingIntent, PrintTicketScope, Stapling, TrueTypeFontMode; `System.Printing.Interop`: BaseDevModeType; `System.Windows.Xps.Packaging`: PackageInterleavingOrder, PackagingAction, XpsDigSigPartAlteringRestrictions, XpsImageType, XpsResourceSharing; `System.Windows.Xps.Serialization`: FontSubsetterCommitPolicies, PrintTicketLevel, SerializationState, XpsWritingProgressChangeLevel | [Reach contracts](wpf-reach-enum-contracts.md) |
| System.Printing | 14 | `System.Printing`: EnumeratedPrintQueueTypes, LocalPrintServerIndexedProperty, PrintJobPriority, PrintJobStatus, PrintJobType, PrintQueueAttributes, PrintQueueIndexedProperty, PrintQueueStatus, PrintQueueStringPropertyType, PrintServerEventLoggingTypes, PrintServerIndexedProperty, PrintSystemDesiredAccess, PrintSystemObjectLoadMode; `System.Windows.Xps`: XpsDocumentNotificationLevel | [Printing contracts](wpf-printing-enum-contracts.md) |
| PresentationFramework.Aero | 1 | `Microsoft.Windows.Themes`: ScrollGlyph | [Themes](wpf-theme-enum-contracts.md) |
| PresentationFramework.Aero2 | 1 | `Microsoft.Windows.Themes`: ScrollGlyph | [Themes](wpf-theme-enum-contracts.md) |
| PresentationFramework.AeroLite | 1 | `Microsoft.Windows.Themes`: ScrollGlyph | [Themes](wpf-theme-enum-contracts.md) |
| PresentationFramework.Classic | 1 | `Microsoft.Windows.Themes`: ClassicBorderStyle | [Themes](wpf-theme-enum-contracts.md) |
| PresentationFramework.Luna | 2 | `Microsoft.Windows.Themes`: ScrollGlyph, ThemeColor | [Themes](wpf-theme-enum-contracts.md) |
| PresentationFramework.Royale | 1 | `Microsoft.Windows.Themes`: ScrollGlyph | [Themes](wpf-theme-enum-contracts.md) |
| Total | 62 | 1 + 8 + 46 + 7 | |

## Remaining limits

All 14 System.Printing reference comparisons passed, but all 14 genuine runtime comparisons failed because runtime enums additionally carry `BeforeFieldInit`; these failures remain unresolved. The complete 25-type UIAutomationTypes runtime comparison passed, while 21 of its REF rows differ in COM attributes. NavigateDirection and three ReachFramework REF rows likewise differ in COM attributes. TextFormattingMode's forwarded-from REF difference and the two Serializable runtime differences are now explicit in the full audit above. Definition presence does not clear these differences. Enum executable line and branch coverage is N/A for zero executable denominators.

The six theme owners supply seven declarations and 51 named literals. The [33-package SDK admission record](validation/theme-sdk-admission-2026-10-18/README.md) retains passing SDK evaluations, actual-package and loader tests, and genuine-reference caller binding. This baseline makes no blanket claim that every WPF enum is fully implemented or that all theme behavior is supplied.

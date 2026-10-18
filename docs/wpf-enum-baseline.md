# WPF enum definition baseline

The 2026-10-18 compiled metadata inventory found all **310 of 310 in-scope genuine public top-level enum definitions in their expected assembly owners**: zero missing from the expected owner and zero missing everywhere. This closes the original 62-definition worklist below in the pinned candidate set. It does not certify every constant, attribute, runtime behavior or Windows backend, and is not an overall WPF completion percentage.

The [validation packet](validation/enum-compiled-baseline-2026-10-18/README.md) retains the manifest, input hashes, compressed raw report, tool source and actual execution receipts. The candidate is a mixed reviewed set: fresh SDK graph outputs, an older Ribbon output, UIAutomationTypes interface-build output and ten owner package payloads. It is not a claim that all assemblies were rebuilt from one current commit. Seventeen of nineteen candidate owners have inputs; PresentationUI and System.Windows.Presentation are explicitly absent. Another 31 genuine owners containing 442 public top-level enums are outside this denominator.

The raw report retains `WrongOwnerNames = 5` and `DuplicateCandidateNames = 1`. These are legitimate observations of the five physically distinct `Microsoft.Windows.Themes.ScrollGlyph` definitions, each also present in its correct genuine owner. They must not be normalized to zero.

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

All 14 System.Printing reference comparisons passed, but all 14 genuine runtime comparisons failed because runtime enums additionally carry `BeforeFieldInit`; these failures remain unresolved. Reference/runtime COM-attribute differences also remain explicit for seven added UIAutomationTypes text enums, NavigateDirection and three ReachFramework enums. The complete 25-type UIAutomationTypes runtime comparison passed, while its aggregate reference comparison is an expected failure. Consult the linked contract evidence for these distinctions; definition presence does not clear them. Enum executable line and branch coverage is N/A for zero executable denominators.

The six theme owners supply seven declarations and 51 named literals. Theme SDK33 admission and genuine consumer verification remain pending separate acceptance; [SDK/package evidence](validation/enum-sdk-admission-2026-10-18/README.md) and the theme guide delimit availability. This baseline makes no blanket claim that every WPF enum is fully implemented or that all theme behavior is supplied.

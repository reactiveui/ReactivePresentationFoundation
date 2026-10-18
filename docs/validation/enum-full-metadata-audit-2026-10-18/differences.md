# All 42 raw comparison differences

`Expected` means the named genuine authority; `actual` means the pinned mixed candidate. Each row has exactly one changed path. All other extracted paths, including all fields and raw Constant storage, compare equal. The complete expected/actual JSON is retained in [differences.json](differences.json) and the full raw archive.

| Authority | Owner | Enum | Changed path | Expected → actual |
| --- | --- | --- | --- | --- |
| runtime | PresentationCore | `System.Windows.Input.TabletHardwareCapabilities` | `/contract/flags` | `Public, Sealed, Serializable` → `Public, Sealed` |
| runtime | PresentationFramework | `System.Windows.Navigation.JournalOwnership` | `/contract/flags` | `Public, Sealed, Serializable` → `Public, Sealed` |
| reference | ReachFramework | `System.Printing.ConflictStatus` | `/contract/attributes` | REF lacks ComVisibleAttribute(false) |
| reference | ReachFramework | `System.Printing.PrintTicketScope` | `/contract/attributes` | REF lacks ComVisibleAttribute(false) |
| reference | ReachFramework | `System.Printing.Interop.BaseDevModeType` | `/contract/attributes` | REF lacks ComVisibleAttribute(false) |
| runtime | System.Printing | `System.Windows.Xps.XpsDocumentNotificationLevel` | `/contract/flags` | `Public, Sealed, BeforeFieldInit` → `Public, Sealed` |
| runtime | System.Printing | `System.Printing.EnumeratedPrintQueueTypes` | `/contract/flags` | `Public, Sealed, BeforeFieldInit` → `Public, Sealed` |
| runtime | System.Printing | `System.Printing.LocalPrintServerIndexedProperty` | `/contract/flags` | `Public, Sealed, BeforeFieldInit` → `Public, Sealed` |
| runtime | System.Printing | `System.Printing.PrintJobPriority` | `/contract/flags` | `Public, Sealed, BeforeFieldInit` → `Public, Sealed` |
| runtime | System.Printing | `System.Printing.PrintJobStatus` | `/contract/flags` | `Public, Sealed, BeforeFieldInit` → `Public, Sealed` |
| runtime | System.Printing | `System.Printing.PrintJobType` | `/contract/flags` | `Public, Sealed, BeforeFieldInit` → `Public, Sealed` |
| runtime | System.Printing | `System.Printing.PrintQueueAttributes` | `/contract/flags` | `Public, Sealed, BeforeFieldInit` → `Public, Sealed` |
| runtime | System.Printing | `System.Printing.PrintQueueIndexedProperty` | `/contract/flags` | `Public, Sealed, BeforeFieldInit` → `Public, Sealed` |
| runtime | System.Printing | `System.Printing.PrintQueueStatus` | `/contract/flags` | `Public, Sealed, BeforeFieldInit` → `Public, Sealed` |
| runtime | System.Printing | `System.Printing.PrintQueueStringPropertyType` | `/contract/flags` | `Public, Sealed, BeforeFieldInit` → `Public, Sealed` |
| runtime | System.Printing | `System.Printing.PrintServerEventLoggingTypes` | `/contract/flags` | `Public, Sealed, BeforeFieldInit` → `Public, Sealed` |
| runtime | System.Printing | `System.Printing.PrintServerIndexedProperty` | `/contract/flags` | `Public, Sealed, BeforeFieldInit` → `Public, Sealed` |
| runtime | System.Printing | `System.Printing.PrintSystemDesiredAccess` | `/contract/flags` | `Public, Sealed, BeforeFieldInit` → `Public, Sealed` |
| runtime | System.Printing | `System.Printing.PrintSystemObjectLoadMode` | `/contract/flags` | `Public, Sealed, BeforeFieldInit` → `Public, Sealed` |
| reference | UIAutomationProvider | `System.Windows.Automation.Provider.NavigateDirection` | `/contract/attributes` | REF lacks ComVisibleAttribute(true); GuidAttribute("670c3006-bf4c-428b-8534-e1848f645122") |
| reference | UIAutomationTypes | `System.Windows.Automation.AsyncContentLoadedState` | `/contract/attributes` | REF lacks ComVisibleAttribute(true); GuidAttribute("d8e55844-7043-4edc-979d-593cc6b4775e") |
| reference | UIAutomationTypes | `System.Windows.Automation.DockPosition` | `/contract/attributes` | REF lacks ComVisibleAttribute(true); GuidAttribute("70d46e77-e3a8-449d-913c-e30eb2afecdb") |
| reference | UIAutomationTypes | `System.Windows.Automation.ExpandCollapseState` | `/contract/attributes` | REF lacks ComVisibleAttribute(true); GuidAttribute("76d12d7e-b227-4417-9ce2-42642ffa896a") |
| reference | UIAutomationTypes | `System.Windows.Automation.OrientationType` | `/contract/attributes` | REF lacks ComVisibleAttribute(true); GuidAttribute("5F8A77B4-E685-48c1-94D0-8BB6AFA43DF9") |
| reference | UIAutomationTypes | `System.Windows.Automation.RowOrColumnMajor` | `/contract/attributes` | REF lacks ComVisibleAttribute(true); GuidAttribute("15fdf2e2-9847-41cd-95dd-510612a025ea") |
| reference | UIAutomationTypes | `System.Windows.Automation.ScrollAmount` | `/contract/attributes` | REF lacks ComVisibleAttribute(true); GuidAttribute("bd52d3c7-f990-4c52-9ae3-5c377e9eb772") |
| reference | UIAutomationTypes | `System.Windows.Automation.StructureChangeType` | `/contract/attributes` | REF lacks ComVisibleAttribute(true); GuidAttribute("e4cfef41-071d-472c-a65c-c14f59ea81eb") |
| reference | UIAutomationTypes | `System.Windows.Automation.SupportedTextSelection` | `/contract/attributes` | REF lacks ComVisibleAttribute(true); GuidAttribute("3d9e3d8f-bfb0-484f-84ab-93ff4280cbc4") |
| reference | UIAutomationTypes | `System.Windows.Automation.SynchronizedInputType` | `/contract/attributes` | REF lacks ComVisibleAttribute(true); GuidAttribute("fdc8f176-aed2-477a-8c89-5604c66f278d") |
| reference | UIAutomationTypes | `System.Windows.Automation.ToggleState` | `/contract/attributes` | REF lacks ComVisibleAttribute(true); GuidAttribute("ad7db4af-7166-4478-a402-ad5b77eab2fa") |
| reference | UIAutomationTypes | `System.Windows.Automation.WindowInteractionState` | `/contract/attributes` | REF lacks ComVisibleAttribute(true); GuidAttribute("65101cc7-7904-408e-87a7-8c6dbd83a18b") |
| reference | UIAutomationTypes | `System.Windows.Automation.WindowVisualState` | `/contract/attributes` | REF lacks ComVisibleAttribute(true); GuidAttribute("fdc8f176-aed2-477a-8c89-ea04cc5f278d") |
| reference | UIAutomationTypes | `System.Windows.Automation.Text.AnimationStyle` | `/contract/attributes` | REF lacks ComVisibleAttribute(true); GuidAttribute("B6C08F15-AA5E-4754-9E4C-AA279D3F36D4") |
| reference | UIAutomationTypes | `System.Windows.Automation.Text.BulletStyle` | `/contract/attributes` | REF lacks ComVisibleAttribute(true); GuidAttribute("814FAC6C-F8DE-4682-AF5F-37C4F720990C") |
| reference | UIAutomationTypes | `System.Windows.Automation.Text.CapStyle` | `/contract/attributes` | REF lacks ComVisibleAttribute(true); GuidAttribute("4E33C74B-7848-4f1e-B819-A0D866C2EA1F") |
| reference | UIAutomationTypes | `System.Windows.Automation.Text.FlowDirections` | `/contract/attributes` | REF lacks ComVisibleAttribute(true); GuidAttribute("2E22CC6B-7C34-4002-91AA-E103A09D1027") |
| reference | UIAutomationTypes | `System.Windows.Automation.Text.HorizontalTextAlignment` | `/contract/attributes` | REF lacks ComVisibleAttribute(true); GuidAttribute("1FBE7021-A1E4-4e9b-BE94-2C7DFA59D5DD") |
| reference | UIAutomationTypes | `System.Windows.Automation.Text.OutlineStyles` | `/contract/attributes` | REF lacks ComVisibleAttribute(true); GuidAttribute("1F57B37D-CB59-43f4-95E0-7C9E40DB427E") |
| reference | UIAutomationTypes | `System.Windows.Automation.Text.TextDecorationLineStyle` | `/contract/attributes` | REF lacks ComVisibleAttribute(true); GuidAttribute("909D8633-2941-428e-A549-C752E2FC078C") |
| reference | UIAutomationTypes | `System.Windows.Automation.Text.TextPatternRangeEndpoint` | `/contract/attributes` | REF lacks ComVisibleAttribute(true); GuidAttribute("62242CAC-9CD0-4364-813D-4F0A36DD842D") |
| reference | UIAutomationTypes | `System.Windows.Automation.Text.TextUnit` | `/contract/attributes` | REF lacks ComVisibleAttribute(true); GuidAttribute("A044E5C8-FC20-4747-8CC8-1487F9CBB680") |
| reference | WindowsBase | `System.Windows.Media.TextFormattingMode` | `/contract/attributes` | REF lacks TypeForwardedFromAttribute("PresentationCore, PublicKey=0024000004800000940000000602000000240000525341310004000001000100b5fc90e7027f67871e773a8fde8938c81dd402ba65b9201d60593e96c492651e889cc13f1415ebb53fac1131ae0bd333c5ee6021672d9718ea31a8aebd0da0072f25d87dba6fc90ffd598ed4da35e44c398c454307e8e33b8426143daec9f596836f97c8f74750e5975c64e2189f45def46b2a2b1247adc3652bf5c308055da9") |

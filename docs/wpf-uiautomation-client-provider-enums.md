# UI Automation client and provider enum contracts

Four enum declarations preserve WPF's canonical CLR owners. Each uses `System.Int32` as its underlying type.

| CLR owner | Type | Members |
|---|---|---|
| `UIAutomationClient` | `System.Windows.Automation.AutomationElementMode` | `None=0`, `Full=1` |
| `UIAutomationClient` | `System.Windows.Automation.ClientSideProviderMatchIndicator` | `None=0`, `AllowSubstringMatch=1`, `DisallowBaseClassNameMatch=2`; `[Flags]` |
| `UIAutomationClient` | `System.Windows.Automation.PropertyConditionFlags` | `None=0`, `IgnoreCase=1`; `[Flags]` |
| `UIAutomationProvider` | `System.Windows.Automation.Provider.NavigateDirection` | `Parent=0`, `NextSibling=1`, `PreviousSibling=2`, `FirstChild=3`, `LastChild=4` |

The physical owners are `UIAutomationClient.dll` and `UIAutomationProvider.dll`; their project/package identifiers are `RPF.UIAutomationClient` and `RPF.UIAutomationProvider`. These identifiers do not imply SDK registration or package-consumer verification. The SDK's proposed 27-owner registration has not been applied in this evidence set.

Root's retained strict Release builds passed for `net8.0`, `net9.0`, `net10.0`, and `net11.0` with zero warnings and errors. Exact, unnormalized metadata comparisons passed against genuine WPF 10.0.13 runtime owners for all four enums. All three client comparisons also passed against reference metadata. `NavigateDirection` intentionally differs from the reference: the reference strips `ComVisible(true)` and GUID attributes retained by the genuine runtime and candidate. This expected failure remains recorded as a failure, without normalization.

The candidate assemblies contain three and one enum types respectively, zero PE method definitions, and zero executable bodies. Executable line and branch coverage is N/A. These results establish declaration contracts only: no client/backend operations, provider navigation, COM activation, Windows execution, typed caller, packaging, or SDK consumption is established. Four separately proposed interfaces are outside this scope.

See the [client evidence](validation/uiautomation-client-enums-2026-10-18/README.md) and [provider evidence](validation/uiautomation-provider-enums-2026-10-18/README.md) for actual raw results, current source snapshots, provenance, and licenses.

Later SDK source integration and its actual selection-test results are tracked in the [common SDK/package admission record](validation/enum-sdk-admission-2026-10-18/README.md). The pending statements above describe this owner metadata evidence set; consult the common record for later gates. Its measured changed-scope coverage passes; none of that integration changes the metadata failures or behavioral boundaries recorded here.

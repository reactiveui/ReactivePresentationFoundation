# LocalizabilityAttribute defaults and validation

Canonical source: dotnet/wpf `4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
PresentationCore/System/Windows/LocalizabilityAttribute.cs, SHA256
`080e069a2150ad393add734d89e6ce66174b1e155eeff85e7442e665f7143251`.
Constructor lines 35–49 validate Category and initialize Readable/Modifiable;
setter lines 67–99 reject undefined values before storing. AttributeUsage and
declared member shape were already correct and are retained.

RPF previously initialized both writable settings to Inherit and accepted any
integer enum value. Defaults now match WPF. Category accepts the inclusive None
through NeverLocalize range; Readability and Modifiability accept all three named
values, including explicit Inherit. Invalid values throw InvalidEnumArgumentException
with canonical parameter names and preserve prior settings. BCL-generated expected
diagnostics make the tests independent of execution culture.

Reference declaration evidence for the attribute and three enums accompanies
this document. It was extracted from the existing inventory's PresentationCore
reference DLL (SHA256 `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5`).
Related enum names and values match the pinned source and inventory.

Four new tests cover public shape, usage and assembly ownership; all categories;
boundary and extreme constructor failures; every valid writable pair; and invalid
assignments with state preservation. Existing attribute consumers and XAML schema
tests also pass: 102 cases in 15 groups. PresentationCore and presentation tests
build with strict analyzers, zero warnings and errors. See
[receipts](../../docs/compatibility-receipts/localization77/README.md).

This bounded attribute repair does not certify the localization subsystem or
complete WPF compatibility.

# Loaded and Unloaded routed-event metadata

FrameworkElement now registers LoadedEvent and UnloadedEvent through EventManager
with Direct routing, RoutedEventHandler and FrameworkElement ownership. The public
fields retain WPF's oblivious annotations. Existing CLR wrappers are generated in
WpfEventApi.g.cs and are unchanged; duplicate handwritten wrappers are not added.

Canonical dotnet/wpf source pin: `4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
FrameworkElement's LoadedAndUnloadedEvents region. A read-only metadata inspection
of genuine Windows Desktop 10.0.13 PresentationFramework.dll records the public
static readonly fields and delegate accessor signatures in the accompanying log.
The reference inspection does not execute Windows framework code on Linux.

Local Linux/net10.0 strict product and test builds passed with zero warnings or
errors. All ten selected lifecycle and template-lifetime groups passed. The three
new tests check registration visibility, names, routing, owner/handler types,
delegate signatures, stable identifiers, handled-event delivery and field
nullability metadata. Individual logs and the JSON total accompany this receipt.

FrameworkContentElement lifecycle APIs, full event routing parity and native
window lifecycle behavior are outside this section's compatibility claim.

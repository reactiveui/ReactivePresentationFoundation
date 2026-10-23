# Style markup and target contract

Reference: dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
`PresentationFramework/System/Windows/Style.cs` and `XamlSerializerUtil.cs`.

This section adds Style's content, dictionary-key and localization metadata,
the IAddChild and INameScope contracts, and public name registration methods.
Name lookup remains explicit through INameScope. Names are independent of
BasedOn and remain mutable after Style sealing. Child validation accepts
SetterBase objects and ignores null or Unicode whitespace text.

The default TargetType is IFrameworkInputElement. Assignment and constructors
immediately reject null and unsupported types, preserving WPF's parameter-name
and exception-message contracts. BasedOn rejects self-reference on assignment.
FrameworkElement and FrameworkContentElement target families remain supported.

Focused tests and the local net10.0 build log accompany this receipt. This is a
scoped contract correction, not evidence of complete Style or WPF parity.
Style.Resources, IQueryAmbient, sequential sealing failure behavior and the
underlying NameScope exception-message differences remain outstanding.
Unqualified setter property resolution through ambient Style.TargetType also
remains outstanding; the content-loading test uses a qualified property name.
Setter value conversion from XAML text also remains outstanding; the test
checks child routing and dependency-property identity without a text value.

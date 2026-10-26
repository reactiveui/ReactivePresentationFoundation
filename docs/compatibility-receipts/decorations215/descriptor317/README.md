# AddOwner discovery and lazy property classification

This C# increment separates property classification from attached getter presence.
An added owner without a CLR wrapper is not an attached validity candidate when
the original owner is outside its inheritance tree. Its public registration can
still appear in the extended view when a selected local-value category admits it.
Original owners, their descendants and unrelated targets retain native attachment
rules, with direct properties taking precedence.

The implementation composes a cached classification object from the DP identity
and actual target type. Packed state tracks each direct/attached/internal decision
and whether it has been observed. Decisions remain lazy: SetValues-only discovery
observes direct/internal state without evaluating attached state. Unset properties
are skipped before creating classification entries on that path. No application
reflection/provider callback executes under the classification dictionary gate.

## Native evidence

The same C# probe produces **90 identical rows** on native WPF and RPF, each on
net10/net11. No output normalization is applied. The probe covers eight filters,
observation before AddOwner, local default assignment and clearing, original and
added-owner descendants, unrelated targets, descriptor lookup, refresh and a
SetValues-only observation before ownership changes.

Native output SHA256:
`8DA4DA80F951F301BC189EECD1ED593F1CAD62DB84B62F1F201495D42DB952E8`.

`rpf-before.txt` runs the same final probe against the retained descriptor316
WindowsBase binary, SHA256
`E59A7FB386BEAC5FAC6C5CAA0A6D06C33DA6AC0F6DEEA31F0502CA73EAEF77EB`.
Eleven rows differ before the correction.

The binary controls establish an observable history detail: classification
discovered before AddOwner survives that ownership registration. Calling
TypeDescriptor.Refresh on a type without ordinary component metadata cached does
not announce the relevant refresh. Once ordinary metadata is populated, its type
refresh invalidates classifications. RPF clears this cache on the actual
dependency-object type refresh event, independently of DP metadata-only descriptor
invalidation. Eager recomputation after every AddOwner would fail these controls.

To reproduce, copy Program.cs and the selected project into separate scratch
directories outside this checkout. Use the pinned SDK and matching native
WindowsDesktop runtimes from source305. Native targets are net10.0-windows and
net11.0-windows; RPF targets are net10.0 and net11.0. Adjust the absolute paths in
Rpf.csproj for another checkout.

Primary sources:

- [Native classification decisions](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/ComponentModel/DependencyPropertyKind.cs)
- [Native extended enumeration](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/ComponentModel/APCustomTypeDescriptor.cs)
- [Native classification cache and refresh](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/ComponentModel/DependencyObjectProvider.cs)

## Verification and limits

Two stateful TUnit regressions cover warm/fresh classification, original-owner
inheritance, explicit local default values, clearing, actual metadata refresh and
the independent lazy decisions. MTP finds no missed coverage in the new
DependencyObjectProvider.Kind.cs file in the full net10 WindowsBase report.

Release module builds and full TUnit runs for each net10.0/net11.0:

| Module | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: |
| WindowsBase | 1064 | 0 | 0 |
| Presentation | 5886 | 1 | 1 |
| Media | 112 | 0 | 0 |

All six builds have zero warnings/errors. Commands match descriptor316. The
Presentation failure remains Windows symbolic-link privilege; the native Linux
dialog check remains skipped. Neither test was changed or suppressed.

This does not certify all component behavior or full WPF parity. Children315
still awaits the user decision on the native mutable-hash analyzer exception.
Special-method caching, lazy metadata demand, editor/children, callback reentry/
exceptions/lifetime, allocation/trimming and broader API/Linux/AOT work remain.

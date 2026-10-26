# Native descriptor selection and reflection indirection

This C# increment fixes four native binary discrepancies:

- An ignore-property-type direct lookup whose target lacks the CLR wrapper now
  composes the attached component adapter. This preserves native read-only and
  attribute metadata while the outer descriptor retains its direct identity and
  first-requested target cache behavior.
- Attached setter selection accepts parameter subtypes using native assignability
  direction. An object-valued DP with a string setter is writable to descriptor
  storage; the CLR setter is not invoked even for a non-string DP assignment.
- Direct/internal classification examines the actual target/owner CLR properties.
  A substituted reflection shape cannot promote a mismatched wrapper to direct.
- Attached method selection honors substituted reflection types for the owner,
  DependencyObject parameter and setter value type. Removing a provider refreshes
  selection. Getter return types remain deliberately unrestricted, matching WPF.

The initial review suggested normal mismatched CLR wrappers might be direct.
Current native .NET 10/11 controls disproved that inference: they remain absent.
No change was made to weaken the native exact-property-type classification.

## Binary evidence

`Program.cs` is identical for native and RPF. All **23 rows** match exactly across
both native and both RPF targets, without output normalization. Controls include
wrong getter return type, object/subtype target parameters, setter-only and
inherited getters, hidden and mismatched CLR wrappers, ignore-type lookup caches,
storage writes and reflection-type providers.

Native raw-output SHA256:
`5328D570F66E51823749BD263F05D71B2E60FFCE8C60712D98B555013DDFF264`.

`rpf-before.txt` runs the same final compiled probe against the retained
descriptor314 WindowsBase binary, SHA256
`D91CADF059C95491D90FB5C86952EF16660F82585A57EAF8BABB5C75FEF50E19`.
Its six differing rows establish the four discrepancies above. The final
WindowsBase net10 binary SHA256 was
`E59A7FB386BEAC5FAC6C5CAA0A6D06C33DA6AC0F6DEEA31F0502CA73EAEF77EB`.

Reproduce by copying Program.cs plus the selected project file into separate
scratch directories outside this checkout. Build Release with the source305
pinned SDK. Native targets are net10.0-windows/net11.0-windows with matching
Microsoft WindowsDesktop runtimes; RPF targets are net10.0/net11.0. Adjust the
absolute checkout paths in Rpf.csproj for another workstation.

Primary sources:

- [WPF descriptor classification](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/ComponentModel/DependencyPropertyKind.cs)
- [WPF attached method selector](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/ComponentModel/AttachedPropertyMethodSelector.cs)
- [WPF component adapter](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/ComponentModel/DependencyObjectPropertyDescriptor.cs)

## Repository verification

Release builds and full TUnit runs for each of net10.0/net11.0:

| Module | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: |
| WindowsBase | 1062 | 0 | 0 |
| Presentation | 5886 | 1 | 1 |
| Media | 112 | 0 | 0 |

Four new TUnit cases pass. MTP reports 100% lines and branches for the changed
GetAttachedAccessor, GetDirect, IsDirectProperty and HasPublicOwnerProperty
helpers in the final net10 WindowsBase report; this does not assert complete
descriptor coverage. The module build/test commands are the same as descriptor314.

The unchanged Presentation failure is symbolic-link creation without the required
Windows privilege. The native Linux dialog check remains skipped. No test was
suppressed or modified to accommodate either environment condition.

## Remaining work

Children browsability remains pending the SST1482 native mutable-hash decision;
its unshipped C# work and 27 native controls are retained in children315. Further
component work includes AddOwner attachment category controls, special-method
cache/provider refresh and lazy-demand timing, editor/children, callback
exception/reentry/lifetime/allocation and trimming. Full WPF API, Linux and native
AOT parity remain unproven and incomplete.

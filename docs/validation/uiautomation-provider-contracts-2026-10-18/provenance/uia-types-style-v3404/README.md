# UIAutomationTypes interface style proposal v3404

Private source-only replacements under `proposal/src/RPF.UIAutomationTypes/Automation/Provider/`. No live writes, managed execution, build, test, Git operation, or authored-script execution was performed. Ready for root review and root-managed strict build and metadata comparison; success is not claimed.

Two interfaces retain 20 ordinary methods and two get-only properties (22 CLR methods including getters), declaration order, exact parameter names/types, COM attributes, explicit return/parameter MarshalAs attributes, and `#nullable disable`. No implementations or executable bodies were added. Source inspection expects zero line/branch denominators; root measurement is pending.

Changes are repository headers while retaining upstream MIT attribution, file-scoped namespace, alphabetical imports, removal of regions/obsolete comments, concise XML documentation with periods, array whitespace, and two member-scoped SuppressMessage attributes. HostRawElementProvider stays after GetPropertyValue: SST1201 is suppressed only on that property to preserve canonical COM/member order. Select retains its canonical name: CA1716 is suppressed only on that method. SuppressMessageAttribute has Conditional("CODE_ANALYSIS"); it is omitted from emitted metadata when CODE_ANALYSIS is undefined. No CODE_ANALYSIS or DefineConstants entries were found in the inspected repository Directory* files or UIAutomationTypes project tree. Root must verify actual compilation symbols and emitted metadata. No blanket analyzer disabling is proposed. These files contain no array properties, so CA1819 does not apply.

## Source-only declaration assertions

Ordinary-shell normalized declaration comparisons produced empty `IRawElementProviderSimple.declarations.diff` and `ITextRangeProvider.declarations.diff` (0 bytes each). Comparison removed comments, imports, namespace wrappers, preprocessor lines, standalone braces, whitespace, and the two newly introduced conditional SuppressMessage attributes; all remaining declaration/attribute tokens matched in order against the live inputs. Source inspection separately confirms unchanged namespace, imports' identities, and `#nullable disable`. This is source evidence only, not compiled metadata verification.

## SHA-256

| File | Live input | Proposed replacement |
|---|---|---|
| IRawElementProviderSimple.cs | 24ec9c48576b49b7d0ef4997a962760be577584f79a379585b64960f3659d536 | 6c9818043d60407ce08f5f4e9826fb7d5fec0a02db54dfa8239bf730899c45c6 |
| ITextRangeProvider.cs | 7120c89034f4771d4d46f21093fe15fff4c274780582b8ff406518c66b6c991c | b1293c1ad94e2f68bfb8ffcfd87ea0f3547def995f9795946791606fbf4f857b |

Pinned genuine WPF 10.0.13 source is available at `/workspace/scratch/enum-struct-discovery-v3108/wpf-4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationTypes/System/Windows/Automation/Provider/`:

- IRawElementProviderSimple.cs: `44ceeb878a62d1b35ee7d88a67a2cac26fa5a21bc8da54504d4054c97ad6d8d3`.
- ITextRangeProvider.cs: `90384d96d27a53fe77da5e1a0c512dd80b0c1d766cf32ba55a86dff686ca7f60`.

Licensing remains the retained .NET Foundation MIT attribution plus repository header. Upstream provenance/license artifacts remain in the existing integration pack; this style proposal does not replace them.

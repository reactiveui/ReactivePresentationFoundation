# Markup-extension receiver dispatch prerequisite V1172

Product scope: `src/RPF.System.Xaml/XamlObjectWriter.Completion.cs` and `XamlObjectWriter.MarkupExtensions.cs`. No public API changes and no PresentationFramework edits. This prerequisite does not establish Setter, DataTrigger, style, or template activation parity.

Canonical guidance retained verbatim from .NET WPF tag `v10.0.0`:
- https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/System.Xaml/System/Xaml/InfosetObjects/XamlObjectWriter.cs
- SHA256 `a9a44b626762e4355e85e74db53a41ddac29a45fe014dc9d8731543012ac1262`
- https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/LICENSE.TXT
- license SHA256 `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b`

`Logic_ProvideValue` dispatches known destination members before ProvideValue, selecting the attachable member declaring type or the actual parent XamlType. It initializes callback hierarchy/target state, preserves the service provider, honors Handled, and invokes the callback directly (receiver exceptions are not wrapped as ProvideValue failures).

`Genuine/Genuine.csproj` compiles consumer calls against official WindowsDesktop reference package 10.0.13, never candidate reference assemblies. `CallerHost` runs that caller using an isolated load context, explicitly loads all six physical closure actors from exact CandidateDir paths, rejects missing actor fallback and reports loaded identity/path/SHA256/MVID. Invoke with exact CandidateDir and genuine caller DLL. `FocusedTests` invokes the same consumer scenarios with TUnit and actual candidate references; its CandidateDir check requires all six physical actors.

Cases: ordinary handled/unhandled counts and EndMember sequencing, actual owner/member/provider, inherited receiver, explicit CallBase, attachable declaring-type receiver, null handler, direct receiver exception, root skip/evaluation, independent writer reentry, Clear/reuse across multiple objects, wrapped ProvideValue failure with line information, direct/indirect forward references, and root self-reference resolution at completion.

The receiver-exception caller asserts the direct exception and absence of evaluation/assignment before calling public `Clear()`. Canonical `Clear` resets the context (retained guidance line 939); canonical `Dispose` otherwise closes outstanding nodes (line 953). Clearing the failed frame prevents disposal from invoking the same failing receiver again after the assertion. This does not change or suppress the first exception contract.

Canonical `Logic_ProvideValue` explicitly guards unknown destination members (line 1693) and null declaring types (line 1706). Both product guards remain. `MissingDeclaringType` uses the public virtual schema lookup to make only an attached accessor's declaring type unavailable. A public member subclass supplies a name-based hash so the descriptor remains usable in member sets. The case checks known/attachable metadata and actual assignment through the CLR setter after ProvideValue fallback. It uses no private state mutation or product guard removal.

No builds, tests, or Git commands were run by the worker. Root must compile the official caller, build/run host against actual closure, and run focused coverage. Whole changed methods requiring the requested 98% line/branch gate: CompleteObject, ProvideValue, ReceiveMarkupExtension. The focused suite now includes legacy completion/fixup/error paths in those methods. Unreachable defensive receiver-type guards must be assessed explicitly; no coverage percentage is claimed here. Metadata surface changes: none (only a private method added and a private signature changed).

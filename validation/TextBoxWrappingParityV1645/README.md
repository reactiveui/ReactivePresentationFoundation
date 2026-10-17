# TextBox wrapping validation v1645

Portable fixture for the bounded `TextBox.TextWrapping` contract. This directory contains no product build output. All candidate execution requires `CandidateDir`, an absolute directory containing physical `PresentationFramework`, `PresentationCore`, `WindowsBase`, `RPF.WindowsBase`, `RPF.Core`, and `System.Xaml` assemblies. Normal third-party dependencies resolve through central NuGet versions.

`FocusedTests` links the repository `TextBoxTests.cs` and `Observer.cs` without changing them, alongside the copied closure guard and six supplemental public-contract cases. Set `TestsSourceRoot` to an absolute retained `tests` snapshot when replaying frozen sources; its default is the repository tests directory. It retains the `RPF.Presentation.Tests` assembly identity. Only the two Skia-using executables set `linux-x64`; the genuine caller library has no RID.

All projects target .NET 10, runtime 10.0.13, with `RollForward=Disable`. Supply genuine WindowsDesktop 10.0.13 `ref/net10.0` files as `OfficialReferenceDirectory` when compiling `GenuineCaller`. That library binds the real WPF field and accessors. `CallerHost` runs its default, all-three-values, shared TextBlock dependency-property identity, and invalid-enum assertions against the candidate closure after checking loaded assembly locations and printing hashes. A successful Linux replay is an official-reference call compatibility result, not a Windows runtime behavioral oracle.

Example commands from this directory (substitute absolute paths):

```sh
dotnet build GenuineCaller/GenuineCaller.csproj -c Release -p:OfficialReferenceDirectory=/absolute/windowsdesktop/10.0.13/ref/net10.0
dotnet build CallerHost/CallerHost.csproj -c Release -p:CandidateDir=/absolute/candidate
dotnet CallerHost/bin/Release/net10.0/linux-x64/CallerHost.dll
dotnet build FocusedTests/FocusedTests.csproj -c Release -p:CandidateDir=/absolute/candidate -p:TestsSourceRoot=/absolute/snapshot/tests
dotnet FocusedTests/bin/Release/net10.0/linux-x64/RPF.Presentation.Tests.dll
dotnet build Metadata/Metadata.csproj -c Release
export OFFICIAL_DESKTOP_REF=/absolute/windowsdesktop/10.0.13/ref/net10.0
export OFFICIAL_CORE_REF=/absolute/netcore/10.0.13/ref/net10.0
dotnet Metadata/bin/Release/net10.0/Metadata.dll extract "$OFFICIAL_DESKTOP_REF/PresentationFramework.dll" System.Windows.Controls.TextBox > official.json
dotnet Metadata/bin/Release/net10.0/Metadata.dll extract /absolute/candidate/PresentationFramework.dll System.Windows.Controls.TextBox > candidate.json
dotnet Metadata/bin/Release/net10.0/Metadata.dll compare official.json candidate.json
```

The raw metadata projection reuses `GenericRoutedPropertyOwnershipParityV1340/Metadata/FullMetadata.cs`. It requires exactly one `TextWrappingProperty` field, one `TextWrapping` property, and the two declared `get_TextWrapping`/`set_TextWrapping` methods. It preserves their complete emitted attributes, modifiers, signatures, and nullable encodings, including the property accessor records. Enclosing TextBox attributes remain diagnostic outside this bounded contract. The shared comparator requires raw equality and rejects mutations at every contract leaf; no nullable normalization is applied.

`changed-lines.json` retains the complete four-production-file scope. The authoritative C# source audit retains 31 complete TextBox ranges, eight TextBlock ranges, both entire new files, initializers, and all three remaining defensive branch gaps. Final actor1642 replay passes 26 tests with zero failures or skips on actual .NET 10.0.13. Coverage is 262/264 executable lines (99.24%) and 155/158 branches (98.10%), passing the 98% gate. Final raw metadata matches official WPF 10.0.13 and rejects all 107 mutations; the genuine-reference caller passes. The initial 20-case execution and failed coverage, the second 26-case execution against actor1627, and the initial nullable-field metadata failure remain historical evidence, not additional unique tests. See the [accepted validation dossier](../../docs/validation/textbox-wrapping-2026-10-17/README.md).

Canonical WPF declarations/reference metadata guide the public property contract. These checks do not establish full WPF text-engine, native rendering, or IME fidelity. The product's documented reentrant custom-measurer limitation remains applicable.

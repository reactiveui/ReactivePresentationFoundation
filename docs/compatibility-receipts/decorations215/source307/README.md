# Accepted source resolution and inherited current values

This C# increment replaces source306's publication-kind certificate with a
selected-producer identity captured during actual value resolution. Ordinary
refreshes, initialization, main expressions, captured current candidates, stored
style producer tags, virtual themes, inherited layers, and known metadata or
mentor/document fallbacks feed the exact accepting phase. Only actual Core
storage acceptance publishes the identity beside accepted metadata coercion.
Failed raw admission cannot replace it.

The internal `TryReadAcceptedValueSource` reads that identity and accepted
modifiers without evaluating getters, expressions, coercers, equality, parents,
or theme providers. The existing local-only inspection method delegates to it.
Pending binding entries retain their deliberate admission visibility. Arbitrary
custom fallbacks without a producer certificate remain unavailable, rather than
being guessed to be metadata defaults.

Source resolution uses a disposable value-type scope targeting one lexical
phase; nested reads cannot capture into an unrelated attempt. Persistent source
records contain only an enum and expression bit. Detached frozen storage copies
copy the dictionary independently. A template scalar expression promotes only
its template raw dictionary to retain producer tags; literal replacement and
removal retire those tags. Existing candidate/current source authority and
expression lifetime rules remain separate from the passive certificate.

## Native-discovered inheritance correction

The native controls found a real runtime mismatch, retained as a failing TUnit
regression before fixing it. A child still delegating inherited storage does not
retain `SetCurrentValue` on the inherited property. With inherited input `7` and
requested current input `9`, native WPF reports prepared notification `9` while
`GetValue` inside the callback and afterward returns `7`. Its source remains
Inherited with current/coercion flags false.

Once any accepted local inheritable property promotes the child to owning
inherited storage, that promotion is sticky, including after clearing the local
property. The same operation then retains `9`, with both current and coercion
flags true. RPF now records this accepted promotion state and distinguishes the
actual stored inherited base from the prepared notification value. Both cases
have TUnit controls inspecting source before the effective read and checking the
value inside the metadata notification. Raw RPF inherited layers without a real
framework parent remain a distinct extension protocol.

The authority for this distinction is the storage decision and sticky promotion
in [WPF DependencyObject.UpdateEffectiveValue and SetEffectiveValue](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/DependencyObject.cs).
The binary observations below, on both installed target runtimes, establish the
specific behavior tested here.

## Reproduction and validation (Windows, 2026-10-26)

Use the isolated pinned SDK at `C:/Temp/rpf-dotnet-11-rc3` described in source305.
For each of `net10.0` and `net11.0`:

```text
dotnet build tests/RPF.WindowsBase.Tests/RPF.WindowsBase.Tests.csproj -c Release -f <TFM> --nologo
dotnet tests/RPF.WindowsBase.Tests/bin/Release/<TFM>/RPF.WindowsBase.Tests.dll --coverage --coverage-output-format cobertura --results-directory <results> --report-trx
dotnet build tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj -c Release -f <TFM> --nologo
dotnet tests/RPF.Presentation.Tests/bin/Release/<TFM>/RPF.Presentation.Tests.dll --results-directory <results> --report-trx
dotnet build tests/RPF.Media.Tests/RPF.Media.Tests.csproj -c Release -f <TFM> --nologo
dotnet tests/RPF.Media.Tests/bin/Release/<TFM>/RPF.Media.Tests.dll --results-directory <results> --report-trx
```

All six final module builds: **zero warnings/errors**. Full TUnit results per
target:

| Module | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: |
| WindowsBase | 1004 | 0 | 0 |
| Presentation | 5886 | 1 | 1 |
| Media | 112 | 0 | 0 |

The Presentation failure is unchanged:
`FileDialogTests.SymbolicLinksRespectDereferenceOption` cannot create a Windows
symbolic link because this process lacks the required privilege. The existing
native Linux file-dialog check is skipped. Neither test was modified or
suppressed. The user environment-choice question remains pending; these results
are not represented as full presentation acceptance.

There are 23 new WindowsBase cases: twelve stored/default/virtual producer cases
through current composition; rejected raw replacement followed by successful
refresh; ordinary binding refresh and hidden style; nested accepted replacement;
two masked/unmasked template expression cases; real document fallback,
hyperlink virtual theme, and Freezable mentor/frozen-thread reads; two real tree
promotion controls; and uncertified fallback inspection. All assertions use
TUnit. Initial member-order, complexity, line-length and test style diagnostics
were fixed in code without suppressions.

Native oracle: copy `Native.csproj.txt` to `Native.csproj` and
`NativeSourceProbe.cs.txt` to `Program.cs` in a scratch directory outside repository
imports, then build each `net10.0-windows` and `net11.0-windows` target. Run the
resulting DLL with its matching installed runtime. The fixture has no RPF
references. Native property inheritance uses `RegisterAttached` so the unrelated
StackPanel ancestor receives the inheritance metadata too; the callback handles
that ancestor without assuming the descendant type.

Ten source observations and two notification observations are byte-identical
between the target runtimes. Retained outputs are `native-net10-output.txt` and
`native-net11-output.txt`; SHA-256:
`8CDC6F98C0388582E27AFDE62EFAFF3D85A730E1F4B3B999CD47C3DE89AC2E34`.
This digest describes the raw Windows CRLF observations; Git normalizes tracked
text to LF.
Source inspection invokes zero native coercers in every observation.

MTP MCP inspected the changed source/acceptance/storage files. Final net10 raw
coverage is
`C:/Temp/rpf-source307-final-net10.0/c99fb8f5-9c2b-42af-a3e4-84696b8af93e.cobertura.xml`.
The acceptance file has no missed executable lines, with one partial guard
branch. Broader file coverage has remaining branches; it is not claimed as full
coverage. Exact build/test logs and raw reports remain under
`C:/Temp/rpf-source307-*`.

## Remaining acceptance

Source308 supplies a fresh native correction to the earlier Freezable mentor
assumption: a direct Freezable property retains its own metadata default, while
bindings can use the mentor's context. Its fixture replaces that RPF-specific
expectation and preserves the frozen source-copy control using the native
Default source. See `../source308/README.md` for retained native observations.

No public `DependencyPropertyHelper` methods are added yet. Uninitialized source
inspection, actual ancestor-default contribution versus inherited raw caches,
physical and descriptor-backed values, additional inherited modifier/callback
ordering, and allocation measurements need further controls. Parsed/factory
template instance/definition membership and dynamic value kinds still require
producer tracking; a raw template expression tag does not certify those public
template semantics. Preserve the distinction that native dynamic template
resources can be dynamic without `IsExpression` being true. Native Linux and
Native AOT acceptance are not established by this Windows cohort. The durable
item and overall parity goal remain partial.

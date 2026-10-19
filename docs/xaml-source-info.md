# XAML source information

> **Status:** The passive managed `XamlSourceInfo` carrier is bounded accepted. The retained validation record covers its selected WPF 10.0.13 declarations, compiled implementation profile, direct storage behavior, four target frameworks, callers, package assets, resources, mutations, and whole-file coverage.

`System.Windows.Diagnostics.XamlSourceInfo` is a passive carrier in `PresentationCore.dll`. It keeps a source URI reference with a line number and a position on that line.

```csharp
using System.Windows.Diagnostics;

var source = new Uri("views/orders.xaml", UriKind.Relative);
var location = new XamlSourceInfo(source, lineNumber: 42, linePosition: 9);

Console.WriteLine(ReferenceEquals(source, location.SourceUri)); // True
Console.WriteLine(location.LineNumber);                        // 42
Console.WriteLine(location.LinePosition);                      // 9
```

## Stored values

| Input | Stored result |
| --- | --- |
| `sourceUri` | The same `Uri` object reference. The constructor does not copy, normalize, resolve, open, or otherwise inspect it. |
| `lineNumber` | The supplied `Int32`, including zero, negative values, `Int32.MinValue`, and `Int32.MaxValue`. |
| `linePosition` | The supplied `Int32`, with the same unrestricted range. |

The WPF contract is nullable-oblivious. At runtime the constructor accepts a null URI and `SourceUri` returns null. This behavior describes compatibility; it is not a recommendation to use null.

The type does not decide whether a URI or coordinate identifies a real document location. It only returns the values supplied to its constructor.

## Public and debugger shape

The class is public, concrete, unsealed, nongeneric, and derives directly from `System.Object`. `SourceUri`, `LineNumber`, and `LinePosition` have public getters. Their setters are private, so ordinary callers cannot change the stored values after construction.

The WPF 10.0.13 source and runtime use private auto-setters, mutable compiler-generated backing fields, and this debugger display:

```text
{line={LineNumber}, offset={LinePosition}, uri={SourceUri}}
```

The WPF 10.0.13 reference assembly exposes the seven selected public rows but omits those private implementation details. RPF matches the reference declaration view and the source/runtime implementation view under separate gates. The retained comparison does not claim byte-for-byte equality between complete assemblies.

## Retained managed evidence

Strict Release builds of `RPF.PresentationCore`, the focused fixture, the canonical presentation test host, and the source caller passed for `net8.0`, `net9.0`, `net10.0`, and `net11.0` with zero warnings and zero errors. Each target passed the same seven focused cases in both the fixture and canonical host, for 56 selected case executions with no failures or skips.

The complete product file reached 8/8 executable lines (100%); it has no branches, recorded as N/A. The three complete retained C# tools reached 275/275 lines and 116/116 branches (100%). Coherent zero-hit, missing-file, and corrupt-condition negatives were rejected.

The caller compiled once against the pinned WPF 10.0.13 reference assembly and replayed successfully against all four retained matrix actors and all four extracted package actors. All four matrix source callers also ran successfully. Four isolated package callers restored from the fresh 45-package local feed, built, and ran successfully. Selected public metadata matched the official reference assembly, and selected private metadata plus ordered symbolic IL matched the official runtime for all eight candidate actors under the documented complete-assembly identity, resource, and MVID exclusions. All thirteen declared mutations were rejected between passing canonical controls.

One fresh normal package contains eight primary DLL/XML assets plus 52 unchanged satellite resource assemblies across 13 cultures per target. Every primary pair is byte-identical to the clean downstream source actor. The carrier adds no new manifest resource, satellite, resource lookup, or native call.

## Scope

This slice supplies the carrier only. It does not parse XAML or BAML, produce or attach source information, inspect an object tree, look up an object from markup, resolve or open a URI, read a file, use a resource or satellite, or call native code. It does not implement or extend `VisualDiagnostics.GetXamlSourceInfo`, `VisualDiagnostics.IsXamlSourceInfoEnabled`, compiler line records, or a diagnostics service.

The [validation dossier](validation/xaml-source-info-2026-10-19/README.md) gives the exact authority, gate results, corrections, and claim boundary. [Exact pins](validation/xaml-source-info-2026-10-19/PINS.md) identify the source, reference assembly, runtime assembly, final integration base, source files, tools, and retained evidence.

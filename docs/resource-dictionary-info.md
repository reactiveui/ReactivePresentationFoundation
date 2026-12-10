# ResourceDictionaryInfo

> **Validation status:** SCOPED PASS on 18 October 2026. The 149-file evidence manifest is independently hash-verified; publication remains gated by tracked-row and final allowed-diff checks.

`System.Windows.Diagnostics.ResourceDictionaryInfo` is a passive data carrier that describes a resource dictionary and its assembly context. Its physical owner is `PresentationFramework.dll`, supplied to portable consumers by `RPF.PresentationFramework`.

## WPF 10.0.13 public contract

`ResourceDictionaryInfo` is a public, unsealed, nonabstract, nongeneric class. It derives directly from `object` and adds no interface, nested type, event, or public or protected constructor. Its public reference surface is exactly four properties and their four public nonvirtual getters:

| Publicly readable property | Property type |
| --- | --- |
| `Assembly` | `System.Reflection.Assembly` |
| `ResourceDictionaryAssembly` | `System.Reflection.Assembly` |
| `ResourceDictionary` | `System.Windows.ResourceDictionary` |
| `SourceUri` | `System.Uri` |

Consumers cannot replace stored values because the implementation setters are private. The WPF contract is nullable-oblivious. The implementation accepts null for every constructor reference and returns the same null through the matching getter.

## Construction and stored values

Normal consuming assemblies cannot instantiate this type. Its genuine implementation constructor is internal to `PresentationFramework`:

```csharp
internal ResourceDictionaryInfo(
    Assembly assembly,
    Assembly resourceDictionaryAssembly,
    ResourceDictionary resourceDictionary,
    Uri sourceUri);
```

The constructor stores each input directly and preserves reference identity and null. The carrier does not validate relationships, normalize or dereference a URI, load an assembly, inspect or query a dictionary, register diagnostics, invoke callbacks, access a dispatcher, or call native services.

`Assembly` identifies the assembly using the dictionary. `ResourceDictionaryAssembly` identifies the assembly containing the dictionary. `ResourceDictionary` is the dictionary instance, and `SourceUri` is its reported source URI. These descriptive references are not checked for consistency.

The canonical debugger display is:

```text
Assembly = {Assembly?.GetName()?.Name}, ResourceDictionary SourceUri = {SourceUri?.AbsoluteUri}
```

## Reading a supplied value

A consumer can inspect an instance received from a separately available producer:

```csharp
using System;
using System.Windows.Diagnostics;

static void Describe(ResourceDictionaryInfo info)
{
    if (info is null)
    {
        Console.WriteLine("No information reference was supplied.");
        return;
    }

    string userAssembly = info.Assembly?.GetName().Name ?? "(null)";
    string dictionaryAssembly = info.ResourceDictionaryAssembly?.GetName().Name ?? "(null)";
    string source = info.SourceUri?.OriginalString ?? "(null)";

    Console.WriteLine($"{userAssembly} uses {dictionaryAssembly}: {source}");
    Console.WriteLine(info.ResourceDictionary is null
        ? "No dictionary reference was supplied."
        : "A dictionary reference was supplied.");
}
```

This cohort adds no producer API, event payload, subscription, enumeration, or public construction path. It does not add `ResourceDictionaryDiagnostics`, `ResourceDictionaryLoadedEventArgs`, or `ResourceDictionaryUnloadedEventArgs`. Reflection used by focused validation to reach the internal constructor is test machinery, not a supported consumer pattern.

## Internal and private shape authority

The official `Microsoft.WindowsDesktop.App.Ref` 10.0.13 reference assembly defines the public contract. Its generated C# has an internal parameterless constructor used only as a reference-compilation placeholder.

The pinned WPF 10.0.13 runtime and source define implementation-only shape: one internal four-parameter constructor, four mutable private auto-property backing fields, public compiler-generated getters, private compiler-generated setters, and no type initializer. Each canonical backing field carries only `CompilerGeneratedAttribute`; no selected field carries `DebuggerBrowsableAttribute`. Only the type carries the debugger-display attribute.

The retained selected metadata and IL profiles for all four candidate targets are identical to the pinned runtime profile after removing the assembly and MVID header. The focused matrix passed 12/12 cases across `net8.0`, `net9.0`, `net10.0`, and `net11.0`. Whole-file coverage passed at 10/10 executable lines with a genuine 0/0 branch denominator; the negative control cleared all 20 duplicated target line nodes, recorded `ResourceDictionaryInfo` at 0/10, and was rejected. The existing complete PresentationFramework suite was not repeated under the user's hourly repeat policy, so this record makes no new complete-suite claim.

## Package and dependency boundary

The physical owner remains signed `PresentationFramework, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`. The cohort adds no project or package dependency. `ResourceDictionary` already belongs to the same owner; `Assembly` and `Uri` are platform-library types.

The inspected `RPF.PresentationFramework` package is version `0.1.0-preview.0.820`, 2,198,953 bytes, SHA-256 `f1276885e5ae90029c778bdff5c90b9c9563b798f461e936aee680d94d457782`. Each of its `net8.0`, `net9.0`, `net10.0`, and `net11.0` assets has an empty normalized runtime metadata/IL diff. The embedded README is byte-identical to the live package README, contains 12 consumer-documentation links and one `ResourceDictionaryInfo` link, and the archive has no test or validation entry. The repository license and retained WPF MIT notice are present in the evidence record.

Portable applications normally obtain `RPF.PresentationFramework` through `ReactiveUI.RPF.Sdk` with `<UseWPF>true</UseWPF>`. Projects selecting packages directly must keep the complete RPF package set aligned.

## Portability boundary

The selected body is passive managed reference storage and contains no platform dispatch. The evidence does not establish resource-dictionary discovery, loading, unloading, lookup, lifetime management, generic or themed dictionary tracking, BAML or pack-URI resolution, assembly loading, dispatcher, application, theme, style, template, rendering, native integration, genuine Windows WPF execution, or whole-WPF compatibility.

The [validation dossier](validation/resource-dictionary-info-2026-10-18/README.md) records the exact WPF 10.0.13 authority, executed results, retained evidence, scoped waivers, and bounded disposition.

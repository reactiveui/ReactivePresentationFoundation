# DisableDpiAwarenessAttribute assembly marker

> **Status:** `System.Windows.Media.DisableDpiAwarenessAttribute` is a bounded accepted assembly marker. It is available from canonical `WindowsBase`; RPF does not currently implement a startup consumer that changes DPI behavior because of the marker.

Apply the attribute once to the application assembly, normally in an assembly-information source file:

```csharp
using System.Windows.Media;

[assembly: DisableDpiAwareness]
```

For SDK-style projects, the declaration can be in any compiled `.cs` file. Put it in the executable startup project. Genuine WPF's consumer checks `Assembly.GetEntryAssembly()`, so placing the attribute only on a referenced library does not mark the entry assembly.

## Managed contract

The attribute is a public sealed `System.Attribute` in namespace `System.Windows.Media`, physically owned by strong-named `WindowsBase, Version=10.0.0.0`. RPF supplies it through `RPF.WindowsBase.Canonical`; applications using the portable stack should normally select the complete matching package graph through `ReactiveUI.RPF.Sdk`.

Its usage is equivalent to:

```csharp
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false)]
```

Only assemblies are valid targets, and an assembly can carry at most one declaration. `Inherited` is not encoded, so reflection reports the `AttributeUsageAttribute` default of `true`; assemblies do not inherit attributes from other assemblies.

The type has one public parameterless constructor and no declared fields, properties, events, interfaces, nested types, generic parameters, or other methods. Constructing or reflecting the stateless marker performs no DPI operation and provides no configuration value or DPI state to read.

## What genuine WPF does with it

The pinned WPF 10.0.13 source separates the passive `WindowsBase` declaration from its Windows-specific consumer in PresentationCore. During genuine WPF module initialization, that consumer:

1. obtains the process entry assembly with `Assembly.GetEntryAssembly()`;
2. checks that assembly for `DisableDpiAwarenessAttribute`; and
3. calls the legacy `user32!SetProcessDPIAware` function only when the marker is absent.

The attribute therefore suppresses that one WPF startup opt-in call. It does not actively make a process DPI-unaware, undo DPI awareness already selected by a manifest, host, runtime, or native API, or control a thread or window DPI-awareness context. Its final effect depends on the complete Windows startup configuration and call order.

## RPF and cross-platform boundary

RPF currently has no production code that reads this marker. On RPF and on non-Windows systems, applying, constructing, or reflecting it is managed metadata behavior only. It does not call a native API or change scaling, layout, rendering, monitor selection, input coordinates, process state, thread state, or window state.

Applications that depend on a DPI-awareness policy must configure and test that policy in their actual Windows host. The accepted evidence verifies the declaration, reflection behavior, package delivery, and ordinary candidate callers on .NET 8 through .NET 11. It does not execute genuine Windows PresentationCore startup, validate a manifest interaction, or establish a portable DPI opt-out feature.

The [dated validation dossier](validation/disable-dpi-awareness-attribute-2026-10-19/README.md) records the exact authorities, metadata, builds, tests, coverage, mutation controls, callers, packages, guarded current-base composition, and evidence limits.

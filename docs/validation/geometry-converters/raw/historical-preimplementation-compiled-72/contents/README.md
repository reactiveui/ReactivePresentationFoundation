# Genuine converter baseline and string-discovery loader control

Both isolated builds passed with zero warnings/errors under the named temporary slot1, 512 MiB GC cap, one MSBuild node and no shared compiler. The genuine fixture resolves the actual PresentationFramework reference from Microsoft.WindowsDesktop.App.Ref 10.0.13, SHA256 bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8. No converter product classes or product attributes have been implemented. The compiler slot was explicitly released after these two builds.

The genuine fixture retains the earlier five functional and three observational cases and adds two separately prepared owner/discovery cases. Before any converter implementation, nine cases report TypeLoadException for missing canonical PF converter classes. ConverterDiscoveryIdentity reports NotSupportedException from the generic TypeConverter fallback. These are baseline classifications, not successful converter behavior and not observations of actual Microsoft WPF execution. The original previously frozen four genuine negatives remain unchanged.

The separate loader control is a genuinely functional scalar/string converter in its own assembly. Its value assembly names that converter with a string TypeConverterAttribute and has no compile dependency on the converter assembly. It is a loader control, not substitute geometry product classes or a claim of WPF converter parity. A pass requires the exact named converter, matching value/converter load context and an actual invariant 3.5 scalar roundtrip. A generic fallback cannot pass.

| Executed loader control | Result |
| --- | --- |
| Default context, delayed discovery | Pass, actual conversion and exact context/type |
| Default context, explicit converter preload | Pass |
| Default context, contextual reflection | Pass |
| Existing WpfCompatibilityHost, isolated delayed discovery | Marker0; generic TypeConverter fallback, NotSupportedException |
| Existing WpfCompatibilityHost, explicit preload in value context | Marker0; same fallback despite verified converter load |
| Existing WpfCompatibilityHost, explicit contextual reflection | Marker31; real converter loaded into the value context and actual conversion passes |

All processes were separate. The isolated context has no display name; success additionally uses ReferenceEquals on actual AssemblyLoadContext objects and requires the converted object's exact ScalarValue type, so matching simple assembly names alone cannot hide a wrong-context conversion.

The control's helper assemblies are present in its fixture dependencies but absent from the outer FrameworkName host's default dependency manifest. Actual PresentationFramework is listed in the outer host's dependencies. Therefore the control establishes an isolated string-discovery limitation and a successful contextual-reflection path; it does not establish the exact failure family or context chosen for the future real PF converters. Those must be tested through the unchanged genuine fixture once real functional classes and their attributes exist. No compatibility-host implementation changes are included here.

The baseline runtime is the completed mutable-geometry host from the 7967-plus-final-geometry source gate. The published d085 feature has those exact product sources. Runtime, all fixture outputs and frozen source guards pass before/after checks. The control and genuine sources were compiled before candidate converter classes, and all compiled source copies are compared to the frozen preparation inputs. Public metadata/docs and our own RPF loader source were examined; no Microsoft implementation bodies were read.

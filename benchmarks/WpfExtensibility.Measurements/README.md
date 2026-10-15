# WPF extensibility measurements

These standalone C# observers measure ResourceDictionary and the FontFamily/DrawingContext paths affected by the inheritance corrections. They use existing public behavior, exact per-thread allocation counts and real coherence/lifetime checks. They do not establish performance for every corrected type or compare execution speed with native WPF.

Build the normal managed products first, or set `ReferenceDirectory` to an immutable directory containing the six managed assemblies. The local build policy uses compiler warnings as errors and excludes repository product analyzers. The genuine helper/factory projects compile against the installed Microsoft WindowsDesktop 10.0.13 public reference pack; they execute on RPF through the observers, not on a Microsoft runtime. The body wrapper targets `net10.0-windows` to honor the genuine helper's platform annotation, with `EnableWindowsTargeting` and without `UseWPF`. Its runtime configuration requires only Microsoft.NETCore.App, and all seven cases have also run successfully on Linux with RPF. This is not a native Windows execution claim.

From the repository root, using .NET SDK 11 RC2 selected by global.json:

```text
dotnet build benchmarks/WpfExtensibility.Measurements/Genuine/CanonicalFontBinding.csproj -c Release -m:1 -p:UseSharedCompilation=false
dotnet run --project benchmarks/WpfExtensibility.Measurements/ExtensibilityBodies.Measurements.csproj -c Release -p:ReferenceDirectory=/absolute/managed/runtime -- /absolute/managed/runtime font-canonical-source-binding

dotnet build benchmarks/WpfExtensibility.Measurements/ResourceDictionary/Genuine/GenuineFactory.csproj -c Release -m:1 -p:UseSharedCompilation=false
dotnet run --project benchmarks/WpfExtensibility.Measurements/ResourceDictionary/ResourceDictionary.Measurements.csproj -c Release -p:ReferenceDirectory=/absolute/managed/runtime -- /absolute/managed/runtime /absolute/repository/benchmarks/WpfExtensibility.Measurements/ResourceDictionary/Genuine/bin/Release/net10.0-windows/GenuineFactory.dll derived-construction
```

For a comparison, build each observer and genuine helper once, preserve their DLL/deps/runtimeconfig files, then invoke that exact observer DLL separately against each immutable runtime directory. The body project copies `CanonicalFontBinding.dll` beside its executable; preserve that same helper too. Do not rebuild the actors between before/after runs. The executable takes the explicit runtime path before entering code that resolves product types. All referenced managed dependencies must be available there. No Python or shell script is required.

The seven body cases are `font-construction`, `font-canonical-source-binding`, `font-object-equality`, `font-default-comparer`, `drawing-open-empty-dispose`, `drawing-retained-commit-replay`, and `allocation-gc-positive-control`. The genuine font helper's `f.Equals(otherFont)` emits `System.Object.Equals(object)`, verified from its actual MemberRef signature `2001021c`. It never calls the removed RPF-only typed overload. The default comparer is discovered before measurement and actually changes from GenericEqualityComparer to ObjectEqualityComparer on the corrected runtime.

The ten dictionary cases are `base-construction`, `local-read`, `merged-read`, `key-replace`, `key-add-remove`, `derived-construction`, `derived-key-replace`, `weak-owner`, `derived-weak-owner`, and `allocation-gc-positive-control`. The factory is genuinely compiled against WPF and returns object, keeping ordinary creation independent of loading the derived class. Before unsealing, the three derived cases explicitly report actual TypeLoadException and `supported:false`; after correction they must be supported and return result 31. The bool-returning RPF Remove workload does not prove canonical void-returning signature compatibility.

Each small workload warms 128 operations and measures 4,096. Keys, values, families, brushes, visuals and delegates are set up beforehand where appropriate. Output includes exact bytes, GC deltas, thread ID, coherence and a result marker. Construction allocates fresh escaping objects. The empty drawing case includes RenderOpen, an empty retained commit and repeated Dispose; it is not a pure constructor measurement. The rectangle/replay case includes two real contexts and commits, with command/brush/bounds checks. Weak cases use bounded explicit GC outside allocation measurements and check resource retirement while the owner lives, followed by whole-owner release. Elapsed ticks are diagnostic, not a CPU ranking.

The actual baseline was published `b85db399` and the final products were final-007. The exact comparison actors were dictionary `589b4fa3…`, body `55d15f4e…`, genuine dictionary factory `1b1bcbb8…`, and font helper `229e4a57…`. These Source.cs files are byte-identical to those compiled actors; packaging project paths differ. Their full hashes, source/runtime guards and raw observations are in [the allocation evidence](../../docs/validation/api-extensibility/allocations/README.md).

| Workload | Before B/op | Final B/op |
| --- | ---: | ---: |
| Ordinary dictionary construction | 256 | 256 |
| Dictionary local/merged read, replacement, add/remove | 0 | 0 |
| Derived dictionary construction | unsupported | 256 |
| Derived dictionary replacement | unsupported | 0 |
| FontFamily construction | 24 | 24 |
| Canonical/object/default-comparer font equality | 0 | 0 |
| Empty RenderOpen/commit/dispose | 480 | 480 |
| Rectangle retained commit and replay | 1,744 | 1,744 |

Both dictionary weak-lifetime cases pass on the final products; the ordinary case also passed before. Each positive allocation control reports 65,560 B/op and six Gen0 collections. These are allocated bytes, not retained instance sizes or universal performance claims.

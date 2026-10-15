# Event-args source compatibility

The genuine and portable SDK projects compile the same physical `Shared/Caller.cs`
file with nullable warnings treated as errors. `Run` constructs real change
arguments, performs ordinary WPF value casts and checks property identity. Its
success marker is `31`. Other methods check canonical constructor and equality
inputs at compile time; the null-property constructor method is not invoked.

```sh
dotnet build validation/PropertyChangeArgsContracts/Genuine/PropertyChangeArgs.Genuine.csproj -c Release -warnaserror
dotnet build validation/PropertyChangeArgsContracts/SourceSdk/PropertyChangeArgs.SourceSdk.csproj -c Release -warnaserror -p:RpfRuntimeDirectory=/absolute/coherent-products -p:RPFCompilerPath=/absolute/RPF.Xaml.Compiler.dll
```

Microsoft WPF reference assemblies supply compile-time declarations only. The
portable project imports the actual RPF SDK and uses explicit local references
to one coherent six-family build. No application warnings are disabled and the
caller contains no null-forgiving operators or compatibility adapters.

The frozen baseline compiles genuinely but reports two `CS8605` value-cast errors
and one `CS8625` constructor-input error through RPF. The corrected SDK builds the
same source with zero warnings/errors. The unchanged genuine binary returns `31`
on both private RPF runtimes, demonstrating existing runtime behavior is retained.

Replay the genuine binary through the repository's portable compatibility host,
which maps its WPF assembly identities to actual RPF products. Never execute a
Microsoft reference assembly. Existing WindowsBase and presentation suites check
the property protocol and real change delivery separately.

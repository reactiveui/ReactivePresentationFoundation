# Serialization-hook callers

`Shared/PublicCalls.cs` is ordinary WPF source compiled unchanged against genuine
Microsoft reference assemblies and through the actual portable RPF SDK. It
includes an external protected override, a nullable forwarded parameter and
the canonical `dp` named argument without diagnostic suppressions.

```sh
dotnet build validation/DependencyObjectSerialization/Genuine/Serialization.Genuine.csproj -c Release -warnaserror
dotnet build validation/DependencyObjectSerialization/SourceSdk/Serialization.SourceSdk.csproj -c Release -warnaserror -p:RpfRuntimeDirectory=/absolute/rpf/runtime -p:RPFCompilerPath=/absolute/RPF.Xaml.Compiler.dll
dotnet run --project validation/DependencyObjectSerialization/Observer/Serialization.Observer.csproj -c Release -- /absolute/rpf/runtime /absolute/Serialization.Genuine.dll BaseLocalSerialization
```

The private-context observer executes the actual caller. Entries are
`ExistingLocalSnapshot`, `BaseLocalSerialization`, `OverrideDispatch`,
`BindingOrigins` and `DynamicResourceOrigin`. Success is marker 31 with process
exit 0. Run each in a separate process. Reference compilation is not execution
of native Microsoft WPF.

Pass `Measure` and one of `construction`, `get-value`, `enumeration`,
`serialization` or `allocation-control` for the frozen allocation observation.
Unavailable baseline calls remain errors, not zero-cost measurements.

`Contracts` uses metadata-only loading to compare canonical visibility, virtual
flags, CLR types, parameter names and nullable states with the reference. The
audit targets .NET 11 to use the installed SDK's metadata-load tooling; product
and ordinary caller execution target .NET 10. No Microsoft implementation body
is read.

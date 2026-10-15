# Dispatcher Result compatibility probes

`Shared/Calls.cs` compiles unchanged against public WPF references and the actual
RPF SDK. The same genuine-reference binary can then run over selected RPF products;
Microsoft reference assemblies supply declarations and are not executed.

For the SDK probe, bind both the fixture's explicit references and the SDK runtime
selection to the same complete product directory:

```sh
dotnet build validation/DispatcherBaseResult/SourceSdk/SourceSdk.csproj -c Release \
  -p:ProductDirectory=/absolute/products \
  -p:RpfRuntimeDirectory=/absolute/products \
  -p:RPFCompilerPath=/absolute/RPF.Xaml.Compiler.dll
```

Use the compiler DLL path. The product directory must contain all six assembly
families and matching DLL/PDB/XML products. Strict nullable
checking and warnings-as-errors remain enabled. The original missing-member
baseline has two CS1061 errors; reference-resolution errors are not that baseline.

`Observer` measures warmed queue/pump allocation, Result reads and raw operation
layout. `RetentionObserver` distinguishes required result/exception ownership from
unwanted callback retention. Build and run these C# probes with the selected RPF
closure; the [current integration commands](../../docs/validation/dispatcher-result-root/run.sh.txt)
and [independent replay](../../docs/validation/dispatcher-result-root-independent/REPORT.md)
retain exact guarded inputs. The [user guide](../../docs/dispatcher-operation-result.md)
explains behavior, measured costs and remaining native-platform questions.

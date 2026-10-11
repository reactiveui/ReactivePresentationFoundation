# Designer temporary path benchmark

`DesignerRenderBenchmarks.Render` measures the real `DesignerSession.Handle` entry point with a synthetic project and a one or sixteen element XAML page. Project and request setup are outside the measured operation. The operation includes project discovery, compilation, scratch directory creation and cleanup, and rendering.

Run the same filter in Release on `net10.0` and `net11.0` for the unchanged baseline and candidate, on the same host with unchanged GC settings:

```powershell
dotnet run --project benchmarks/RPF.Designer.Benchmarks/RPF.Designer.Benchmarks.csproj -c Release -f net10.0 -- --filter '*DesignerRenderBenchmarks*' --inProcess
dotnet run --project benchmarks/RPF.Designer.Benchmarks/RPF.Designer.Benchmarks.csproj -c Release -f net11.0 -- --filter '*DesignerRenderBenchmarks*' --inProcess
```

The benchmark is a workload fixture. Record timing intervals, profiler and allocation trace findings only after baseline and candidate runs complete.

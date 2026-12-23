# Ribbon text box ClearType template

The WPF 11 `Generic.xaml` implicit scroll viewer style is now represented by a content template with a ClearType-enabled grid, a zero-size canvas, ribbon and text box background rectangles, and the text content presenter. High contrast hides the canvas. RPF binds rectangle dimensions to the ancestor scroll viewer because the data template owns a separate name scope; an element-name reference to the outer content host did not resolve. The actual instantiated-template regression checks this wiring after layout and dispatcher processing.

On 23 December 2026, Windows 11 x64 and Fedora 45 x64 (WSL) each passed all 20 RibbonTextBox TUnit tests on net10.0 and net11.0, without failures or skips. Windows Release builds and benchmark builds passed without warnings. macOS and genuine WPF pixel comparison were not run. API inventory totals are unchanged.

## Creation and layout measurements

BenchmarkDotNet 0.15.8 `RibbonTextBoxBenchmarks.CreateAndLayout` creates a text box, applies its default template, measures, arranges and completes layout. It uses deterministic portable text metrics, with 16 and 256 UTF-16 characters prepared outside the measured operation. This measures control creation, not steady-state rendering or font rasterization.

Unchanged source 46bbe1cb and the candidate used the identical benchmark on the same Windows 11 machine (Core Ultra 9 185H), Concurrent Workstation GC, Release, 5 warmup iterations and 10 measurement iterations. InProcessEmitToolchain avoids the installed BenchmarkDotNet runtime-recognition failure on .NET 11. Timing was collected with profilers off. Error is the 99.9% confidence interval half width.

| Runtime | Characters | Baseline ms | Changed ms |
| --- | ---: | ---: | ---: |
| .NET 10.0.15 | 16 | 3.946 ± 0.2606 | 5.719 ± 0.6360 |
| .NET 10.0.15 | 256 | 3.940 ± 0.1166 | 5.012 ± 0.3860 |
| .NET 11.0.0 | 16 | 4.523 ± 0.3616 | 5.005 ± 0.5635 |
| .NET 11.0.0 | 256 | 6.538 ± 1.9932 | 4.600 ± 0.0902 |

The .NET 11 intervals overlap and are inconclusive. The .NET 10 runs show increased creation cost from the additional template elements and binding/event wiring. Concurrent host activity, in-process execution and the synthetic measurer limit generalization; these results do not establish frame performance. Omitting the layers or replacing their live bindings would lose the restored behavior, so those alternatives were not adopted.

## Allocation and sampling audit

Separate net10.0 and net11.0 EventPipe GcVerbose and SampleProfiler traces covered the same full-layout workload. The net11.0 baseline recorded 89,442 samples, 8,218 inclusive and zero self samples at the benchmark entry point; changed recorded 75,244 samples, 6,389 inclusive and zero self samples. These counts include harness/setup activity and do not identify a CPU bottleneck or establish a CPU speedup.

Allocation ticks with a benchmark-operation frame sampled 2,027,100,536 baseline bytes and 1,480,680,448 changed bytes. Adaptive operation counts differed, so totals cannot be compared as allocation rates. The nearest RPF allocation sites include `FrameworkElement.ResourceStyleSelectionCache` (weak-reference tuple arrays), `Binding.CreateExpression` (binding expressions and observers), `BindingValueObserver.RefreshNameScopes` (event handlers), and dependency-property dictionaries. For example, changed trace attributed 46,138,856 sampled bytes to binding-expression creation and 14,489,264 to name-scope event handlers. These are construction and binding costs; no zero-allocation or retained-heap claim is made. The net10.0 trace pair recorded baseline 70,914 total / 8,019 inclusive / zero self samples and changed 74,300 / 6,268 / zero. Operation-associated allocation ticks sampled 2,045,309,056 baseline and 1,505,067,496 changed bytes, with the same construction-related allocation families. These adaptive-run totals likewise do not establish a rate difference. Native frame allocation remains unverified.

Raw logs, trace files and the disposable trace reader remain outside the repository under the user's temporary directory, using the `ribbon165-layout-` prefix. Tests retain the actual-template regression; no separate parity harness was added.

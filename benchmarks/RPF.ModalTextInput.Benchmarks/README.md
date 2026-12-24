# RPF.ModalTextInput.Benchmarks

This measures window work in `RPF.Platform` with a fake native window system: text input while a popup or dialog is open, input method focus changes, window creation and folder dialog selection.

## Run it

```sh
dotnet run --project benchmarks/RPF.ModalTextInput.Benchmarks -c Release -f net11.0 -p:RPFWithoutAppleTargets=true -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`. `Program.cs` also has profiler loops, such as `--trace <suppressed|unsuppressed>`, `--trace-ime <text|rich> <none|start|update|restore>` and `--trace-window <explicit|auto>`.

## What to look for

A regression is more time or allocated bytes per message pump or window.

See [measure performance](../../docs/contribute/measure-performance.md).

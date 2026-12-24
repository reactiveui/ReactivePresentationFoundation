# RPF.TextLayout.Benchmarks

This measures text and document work on the portable backend: wrapped text, glyph outlines, flow and fixed documents, `RichTextBox` editing, bitmap loading and more. Each `*Benchmarks.cs` file covers one area.

## Run it

```sh
dotnet run --project benchmarks/RPF.TextLayout.Benchmarks -c Release -f net11.0 -- --filter "*WrappedTextBenchmarks*" --inProcess
```

The project targets `net10.0` and `net11.0`. Choose a class with `--filter`, because the whole set takes a long time. `Program.cs` also has special modes, such as `--minmax-profile`, `--formatter-paragraph-profile`, `--formatter-control-profile`, `--flow-edit` and `--slice-stall`.

## What to look for

A regression is more time or bytes for the same document size, or a cost that grows faster than the document.

See [measure performance](../../docs/contribute/measure-performance.md).

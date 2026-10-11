# DrawingContext facade and recorder migration

`System.Windows.Media.DrawingContext` is an abstract `DispatcherObject` facade with an internal constructor. Applications obtain it from drawing entry points such as `DrawingVisual.RenderOpen()` and `DrawingGroup.Open()`. Its implemented canonical drawing operations are abstract; `DrawText(FormattedText, Point)` is a nonvirtual entry point that verifies access before treating null text as a no-op. Disposal is exposed through `IDisposable`, with a protected abstract `DisposeCore` hook.

This corrects the facade shape for the implemented subset. It does **not** establish full WPF parity: additional canonical operations remain missing, including operations requiring the currently missing `GlyphRun` and `GlyphTypeface` foundation. Metadata audits and focused tests must be read with that limitation.

## Existing WPF applications

Existing WPF drawing callers continue to use their canonical APIs, including contexts returned from `RenderOpen()` or `Open()` and ordinary `using` statements. Their migration requires the RPF SDK/project settings; this facade change does not require rewriting those drawing calls.

## RPF-specific recording callers

Code that directly constructed `new DrawingContext()` must instead construct `new RPF.Presentation.DrawingRecorder()`. The recorder retains the public `Commands` property, public `Dispose()` method and protected virtual `Dispose(bool)` cleanup hook for RPF recording and extension scenarios.

```csharp
using RPF.Presentation;

using var recorder = new DrawingRecorder();
recorder.DrawRectangle(brush, pen, bounds);
var commands = recorder.Commands;
```

`DrawVisual(Visual)`, `PushClip(Rect)` and `DrawText(string, Brush, double, Point)` are RPF convenience extensions in `RPF.Presentation`. Command inspection also belongs to the RPF recorder/extensions surface. Code using those conveniences must import that namespace. They are not canonical `DrawingContext` instance members.

## Thread ownership and closing

A recorder belongs to the thread that created it. Drawing, `Close()` and interface disposal verify thread access. A rejected foreign-thread operation leaves the context open so the owner can continue drawing and close it successfully. Close publishes retained commands once. Repeated explicit disposal is idempotent; calling `Close()` after closure rejects the call with `ObjectDisposedException`. Drawing after closure also fails, including a null formatted-text call.

`Reset()` is an additive RPF member with no WPF counterpart. It discards the recorded commands and open scopes of a recorder created with `new DrawingRecorder()` and opens it again on its owner thread, so that a renderer can record the drawings of many visuals with one recorder instead of allocating one per visual and frame. A recorder that publishes its drawing when it closes, such as the one `DrawingVisual.RenderOpen()` returns, rejects `Reset()` with `InvalidOperationException`, and a call from another thread fails as drawing does.

The repository caller migration and metadata audits should be verified against the final diff. Native platform rendering has not been verified by the facade tests; these tests exercise managed recording, publication and API shape.

Reference: [WPF v10.0.13 DrawingContext](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/DrawingContext.cs).

Verified on Linux. Not verified on Windows or macOS.

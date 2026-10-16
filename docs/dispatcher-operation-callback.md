# DispatcherOperationCallback

RPF supplies WPF's `System.Windows.Threading.DispatcherOperationCallback` delegate and its `WindowsBase` type forwarder. Existing WPF code can keep its callback declaration and use the RPF SDK:

```csharp
DispatcherOperationCallback callback = arg => arg;
DispatcherOperation operation = Dispatcher.CurrentDispatcher.BeginInvoke(
    method: callback, args: new object[] { model });
```

The canonical delegate accepts and returns `object` with WPF's oblivious nullable contract. Direct calls preserve nulls and object identity. Its compiler-generated constructor, `Invoke`, `BeginInvoke`, and `EndInvoke` match the pinned .NET 10 WPF public reference metadata.

Use `Dispatcher.BeginInvoke` to queue work. A delegate's generated `BeginInvoke`/`EndInvoke` methods are a separate CLR API: the tested .NET 10 runtime throws `PlatformNotSupportedException` for both this delegate and an ordinary C# delegate. This feature does not add an asynchronous delegate runtime or additional dispatcher overloads.

The existing delegate queue preserves its established `DynamicInvoke` exception wrapper: a faulted operation's task contains one `TargetInvocationException`, and that same wrapper reaches the dispatcher exception handler. The original callback exception remains its base exception. Pending abort and dispatcher shutdown cancel the operation without calling the callback.

Local Linux validation covers the unchanged genuine-reference caller and the same source built with the actual RPF SDK, direct and multicast invocation, queue result/task identity, physical-thread abort, shutdown, exceptions, and managed lifetime controls. A cached direct invocation allocates 0 bytes after warm-up; the positive allocation control allocates 24 bytes. Existing unsubscribed action and typed operations retain their 168/200-byte measured allocation, and the result getter remains allocation-free on the available x64 runtime. These are managed measurements, not cross-platform certification or native WPF performance comparisons.

The bounded implementation adds one delegate and one facade forwarder; it changes no existing scheduling algorithms, operation fields, or callback bodies. Windows and macOS runtime verification remains pending. Reproduction and guarded evidence are in [the validation record](validation/dispatcher-operation-callback/README.md).

# Thread-message and initializing-new-item callbacks

Two delegate declarations supply typed managed callbacks in their canonical physical owners:

```csharp
// WindowsBase: System.Windows.Interop
public delegate void ThreadMessageEventHandler(ref MSG msg, ref bool handled);

// PresentationFramework: System.Windows.Controls
public delegate void InitializingNewItemEventHandler(object sender, InitializingNewItemEventArgs e);
```

`ThreadMessageEventHandler` passes both arguments by reference. A direct call lets a handler mutate or replace the caller's `MSG` value and change the caller's `handled` flag. The initial flag value reaches the handler unchanged.

```csharp
using System.Windows.Interop;

ThreadMessageEventHandler callback = (ref MSG msg, ref bool handled) =>
{
    msg.message = 42;
    handled = true;
};
var message = new MSG();
var handled = false;
callback(ref message, ref handled);
```

`MSG` is the existing generated WindowsBase type, produced from the tracked event schema and template. This addition supplies the delegate declaration; the callback example makes no native message or layout guarantee.

`InitializingNewItemEventHandler` passes an object sender and the existing PresentationFramework [event-data object](initializing-new-item-event-args.md). It preserves sender, arguments and `NewItem` reference identity. The public reference parameters retain WPF's oblivious nullable contract; the delegate itself accepts null sender or arguments without inserting validation. A callback that dereferences null arguments can still throw.

```csharp
using System.Windows.Controls;

var item = new object();
object observed = null;
InitializingNewItemEventHandler callback = (sender, e) => observed = e.NewItem;
callback(sender: null, e: new InitializingNewItemEventArgs(item));
bool sameItem = ReferenceEquals(item, observed); // true
```

Normal CLR multicast invocation runs handlers in invocation-list order. Ref changes from one thread-message handler reach later handlers and the caller. A thrown exception propagates unchanged and prevents later handlers from running.

## Validation scope

The [validation record](validation/ready-delegate-contracts-2026-10-18/README.md) records passing builds on four target frameworks, six full metadata extracts, four exact genuine REF/runtime comparisons and actual candidate and genuine-runtime managed data-only replays, each with 34 callback entries. All eight generated methods per actor have Runtime+Managed implementation flags, RVA 0 and no IL bodies; these two declarations therefore have no authored executable methods and coverage is N/A with zero line and branch denominators. Root accepted these two delegate declarations within this measured managed scope.

This contract covers typed managed callback invocation only. It does not establish ComponentDispatcher integration, a message pump, native Windows messages, DataGrid item creation or event production, Windows execution, or asynchronous delegate `BeginInvoke`/`EndInvoke` support. Those generated asynchronous signatures remain part of the required metadata comparison; the caller does not exercise them.

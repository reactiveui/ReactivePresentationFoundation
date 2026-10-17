# UpdateSourceExceptionFilterCallback

RPF supplies WPF's `System.Windows.Data.UpdateSourceExceptionFilterCallback`
as a standalone public delegate. Existing WPF source can retain its typed
callback and named arguments when compiled with the RPF SDK:

```csharp
using System;
using System.Windows.Data;

object expression = new object();
Exception error = new InvalidOperationException("Source update failed.");
UpdateSourceExceptionFilterCallback callback = (bindExpression, exception) => exception;
object result = callback(bindExpression: expression, exception: error);
```

The canonical signature is `object (object bindExpression, Exception exception)`.
Reference-valued positions retain WPF's oblivious nullable metadata. Direct
invocation preserves argument and return identity, including null values.
Multicast invocation runs callbacks in order and returns the last callback's
result. A thrown exception propagates as the original exception and stops the
remaining callbacks.

This declaration supplies the delegate contract only. It does not integrate an
exception filter into the binding source-update pipeline or establish binding
engine behavior for a callback's return value.

Local validation includes a strict PresentationFramework build with zero warnings
and errors and source proof across six modules containing 1,061 source files.
The complete declared public/protected SDK metadata matches the official WPF
reference, including nullable encodings; all 159 metadata mutation controls were
rejected. An unchanged caller compiled against the official SDK passed through
the .NET 10.0.13 caller launcher, covering identity, nulls, multicast last-return
behavior, and original exception propagation. The delegate declaration has no
executable source lines or branches, so ordinary source coverage is metadata-only
with an N/A denominator, not 100% coverage. Both focused tests passed in the
ten-case aggregate run.

See the [shared validation record](validation/data-contracts-2026-10-17/README.md)
for the sealed evidence and aggregate status.

# Typed return data

`System.Windows.Navigation.ReturnEventArgs<T>` is a public, unsealed subclass of `System.EventArgs` owned by `PresentationFramework`. Its companion `ReturnEventHandler<T>` belongs to the same namespace and assembly. Both use an unconstrained, invariant type parameter and preserve the canonical oblivious nullable annotations.

| Member | Data semantics |
| --- | --- |
| `ReturnEventArgs()` | `Result` starts as `default(T)`: for example, `0` for `int`, or `null` for a reference or nullable value type. |
| `ReturnEventArgs(T result)` | Stores the supplied value without validation. |
| `T Result { get; set; }` | Reads or replaces the stored value without validation or notification. |
| `void ReturnEventHandler<T>(object sender, ReturnEventArgs<T> e)` | A callable delegate receiving a sender and the mutable payload. |

Value types are copied when assigned or returned. Reference types retain their reference identity; the carrier performs no cloning. Changing `Result` is visible to subsequent readers of that same payload instance. `null` is permitted where `T` can represent it.

```csharp
using System;
using System.Windows.Navigation;

var data = new ReturnEventArgs<int>(); // Result is 0.
data.Result = 7;
ReturnEventHandler<int> onReturn = (sender, e) => e.Result += 1;
onReturn(new object(), data);
Console.WriteLine(data.Result); // 8
```

This example constructs data and invokes an application-owned callback. These passive contracts do not establish `PageFunction<T>` return events, navigation, journal handling, page lifetime or a structured-navigation lifecycle.

The [validation scope and retained source authority](../validation/return-carrier-2026-10-18/README.md) record passing strict owner builds for net8.0/net9.0/net10.0/net11.0, a strict net10.0 focused build, 5/5 focused tests, 7/7 whole-class executable lines, 0/0 branches (N/A), exact REF/runtime metadata for both types and compiled delegate body checks. Root approved this bounded managed scope. No genuine-reference-compiled typed caller was run for this pair, and these results establish no Windows runtime behavior.

# DependencyObject property calls and RPF extension hooks

WPF declares `DependencyObject.GetValue`, both `SetValue` overloads, both `ClearValue` overloads, and `SetCurrentValue` as nonvirtual. RPF now follows those declarations. Ordinary WPF dependency-property wrappers and inherited calls keep the same names, named arguments, and nullable-oblivious call boundaries; no application change is needed for valid WPF source.

RPF previously allowed four public overrides that WPF rejects. RPF-specific subclasses that used that extension must rebuild and migrate the override to its corresponding protected hook:

| Former RPF-only override | Optional RPF hook |
| --- | --- |
| `GetValue(dp)` | `GetValueCore(dp)` |
| `SetValue(dp, value)` | `SetValueCore(dp, value)` |
| `ClearValue(dp)` | `ClearValueCore(dp)` |
| `SetCurrentValue(dp, value)` | `SetCurrentValueCore(dp, value)` |

For example:

```csharp
protected override object GetValueCore(DependencyProperty dp)
{
    // Optional RPF-specific behavior.
    return base.GetValueCore(dp);
}
```

These hooks extend RPF; they are not WPF APIs. They preserve the original property implementation, including dispatcher and frozen-object rules, resource/style resolution, inherited content formatting, expression/current-value ownership, and validation order. Calling `base.GetValueCore` or another base core deliberately bypasses the current override, as the former explicit base calls did. Calling the public method performs ordinary dynamic core dispatch. An override remains responsible for any behavior it adds.

Key-authorized read-only writes and clears retain their direct authorization path. They do not enter the ordinary `SetValueCore` or `ClearValueCore` override. This prevents a valid key from being rejected by an ordinary read-only-property interceptor.

The migration adds no instance fields or caches. Local Linux validation retains the P2 raw/effective-value authority checks, recompiles all affected extension test helpers, and replays a frozen genuine WPF binary. See the [validation record](validation/dependency-object-nonvirtual/README.md) for the exact source epoch, counts, allocation measurements, and remaining platform limits. Old RPF binaries containing the formerly permitted public overrides must be rebuilt; genuine WPF could not contain those overrides.

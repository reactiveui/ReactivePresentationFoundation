# Dependency-property serialization queries

RPF implements WPF's overridable
`protected internal virtual bool ShouldSerializeProperty(DependencyProperty dp)` hook.
An external WPF-derived class can keep its ordinary `protected override`
declaration and call the base implementation. The parameter name, virtual slot,
visibility and nullable-oblivious reference metadata match the WPF reference.

The base query reports actual local origins. An explicit local value is eligible
even when it equals its metadata default or is null. A FrameworkElement local
binding or dynamic resource remains eligible when its latest lookup returns no value.
Clearing or retiring that origin updates the query immediately. Metadata defaults,
inherited values, style values, template bindings and template resources do not
become local origins solely because they supply an effective value.

The query checks owner-thread access, validates `dp`, and reads existing origin
state without evaluating an effective value, invoking value converters/coercion,
or adding subscriptions. Derived types can override the result for their own
serialization policy. This hook does not supply a complete XAML serializer.

```csharp
public class SerializableElement : FrameworkElement
{
    public bool HasSerializableValue(DependencyProperty property)
        => base.ShouldSerializeProperty(dp: property);

    protected override bool ShouldSerializeProperty(DependencyProperty dp)
        => base.ShouldSerializeProperty(dp);
}
```

`GetLocalValueEnumerator`, `LocalValueEntry` and `LocalValueEnumerator` already
exist and are preserved by this feature. Their actual binding-expression value
projection, nullable annotations and other remaining declaration differences
need a separate parity review. In particular, recognizing a binding as a local
serialization origin does not certify that `ReadLocalValue` and enumeration
return the canonical binding-expression object in every case. `IsSealed` and
`InvalidateProperty` are separate work items.

The current integrated runtime passes 1,809 Linux tests: 162 WindowsBase, 1,488
Presentation and 159 retained Skia rendering checks, with zero failures or skips.
Both edited managed test projects compile strictly. Eight cases are new for this feature. The unchanged
genuine WPF-reference caller and the same source compiled through the actual
portable RPF SDK both pass all five entries, including protected override/base
dispatch, unresolved bindings and missing dynamic resources.

The same frozen C# allocation actor records ordinary object construction at
120 B, warm `GetValue` at 0 B and a one-entry local snapshot at 40 B before and
after. The new query allocates 0 B. No instance fields were added. Elapsed times
are diagnostics from a shared host; native Windows/macOS execution and a native
WPF speed comparison remain pending.

Bindings on non-FrameworkElement dependency objects, including Freezable,
Animatable and FrameworkContentElement, remain a separate binding-engine gap.
The local-origin hook does not make those unsupported bindings operational.

See the [C# callers](../validation/DependencyObjectSerialization/README.md) and
[guarded evidence](validation/dependency-property-serialization/README.md).

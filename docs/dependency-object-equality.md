# DependencyObject identity

RPF matches WPF's two sealed identity methods:

```csharp
public sealed override bool Equals(object obj);
public sealed override int GetHashCode();
```

`Equals` returns true only for the same instance. Distinct dependency objects
remain distinct dictionary keys, even when their dependency properties have the
same values. The hash stays stable for the object's lifetime; its numeric value
is not a persistent identifier or a value to compare between processes.

`DependencyObject` itself remains unsealed with a public constructor. Ordinary
WPF subclasses remain valid. WPF prohibits overriding these two methods on a
dependency-object subclass; RPF previously permitted that unsupported pattern.

If an RPF-only application used such overrides, put domain equality in a separate
value-model object or supply an explicit `IEqualityComparer<T>` to the application's
collection. Retain dependency-object identity for UI ownership and lifecycle.
Do not hide the methods as a replacement for virtual object equality.

The implementation adds no fields, access checks or callbacks. It uses reference
identity and the CLR's default identity-hash service. The public `obj` annotation
matches WPF's nullable-oblivious contract; nullable analysis remains enabled in
the implementation. The existing property, owner and freeze paths are unchanged.

[Validation and migration evidence](validation/dependency-object-equality/README.md)
includes genuine-reference source/binary callers, prohibited override diagnostics,
actual ownership tests and warmed allocation measurements on Linux.

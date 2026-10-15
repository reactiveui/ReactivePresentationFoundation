# DependencyObject sealing state

`DependencyObject.IsSealed` exposes the canonical public, nonvirtual, get-only WPF property. An ordinary `DependencyObject` and a mutable `Freezable` report `false`. A `Freezable` reports `true` after its immutable snapshot publication completes. Frozen clones report their own published state; mutable clones remain unsealed.

```csharp
DependencyObject value = brush;
bool readOnly = value.IsSealed;
```

The query uses an internal virtual state hook and the existing `Freezable.IsFrozen` publication token. It adds no instance fields or separate sealing authority. External subclasses cannot override the internal hook. Sealing is independent of the protected thread-independent-read extension hook.

Freezing continues to enforce existing property mutation and thread rules. Status can be read on another thread. A failed feasibility check leaves the object mutable. During graph preparation, an already published child can be sealed while its parent remains mutable; a later parent preparation failure retains that child's published state. This describes RPF's existing Freezable phase policy, without claiming native WPF phase equivalence.

On the tested Linux/.NET 10 runtime, warmed `IsSealed` reads allocated **0 bytes per call** for mutable and frozen instances. Ordinary object construction remained **120 bytes**, and warmed `GetValue` reads remained **0 bytes**. Timing samples are diagnostic; this is not a WPF speed comparison.

[Validation records](validation/dependency-object-sealing/README.md) cover canonical metadata, unchanged WPF binaries and actual SDK source. The current combined runtime passes 1,816 Linux tests: 169 freshly compiled WindowsBase tests, 1,488 retained Presentation tests and 159 retained Skia checks, with zero failures or skips. Windows and macOS execution remain pending.

Other internal sealing producers must report their actual state as their WPF hierarchies are migrated. This property does not complete those missing hierarchies or the broader property system.

# Freezable resources

The portable `System.Windows.Freezable` foundation provides deep copying, descendant change notification and immutable resources that can be read across threads. Mutable instances belong to their creating dispatcher. Freeze a resource before sharing it with background work, and clone it when you need another editable instance.

This guide describes the portable implementation. Projects using the `WindowsWpf` backend retain Microsoft WPF. Portable cyclic freezing, expression copying and inheritance-context binding resolution remain limited as described below.

## Create and share a resource

A concrete resource supplies a factory that returns a fresh instance of its exact runtime type. Dependency-property access already uses the Freezable mutation guard:

```csharp
using System.Windows;

public sealed class ResourceValue : Freezable
{
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(double), typeof(ResourceValue), new(0.0));

    public double Value
    {
        get => (double)GetValue(ValueProperty)!;
        set => SetValue(ValueProperty, value);
    }

    protected override Freezable CreateInstanceCore() => new ResourceValue();
}
```

Create, edit and freeze mutable resources on their owner thread:

```csharp
var editable = new ResourceValue { Value = 12.0 };
var shared = (ResourceValue)editable.GetCurrentValueAsFrozen();
double amount = await Task.Run(() => shared.Value);

// The clone is mutable and belongs to the thread that creates it.
var copy = (ResourceValue)shared.Clone();
copy.Value = 24.0;
```

`Freeze()` changes the existing instance. `GetCurrentValueAsFrozen()` leaves the original editable and returns a frozen copy. Successful freezing sets `IsFrozen`, releases the creator-dispatcher association and makes `Dispatcher` return null. A frozen resource does not retain its creator dispatcher. Reads and clone operations then work on other threads; writes still throw `InvalidOperationException`, including writes authorized by a readonly dependency-property key.

`CanFreeze` checks eligibility without freezing the graph. It must be queried on the owner thread while the instance is mutable. `Freeze()` throws if the graph cannot become immutable. Custom preparation hooks can fail after successfully freezing a child; those children remain frozen even if their parent does not.

## Choose a copy operation

| Operation | Values copied | Result | Already frozen children |
| --- | --- | --- | --- |
| `Clone()` | Base local assignments | Mutable | Deep copies |
| `CloneCurrentValue()` | Current values with an actual assignment or modifier origin | Mutable | Deep copies |
| `GetAsFrozen()` | Base local assignments | Frozen | Reuses their references |
| `GetCurrentValueAsFrozen()` | Current values with an actual assignment or modifier origin | Frozen | Reuses their references |

Base copies retain the requested local value before coercion; the new instance applies its own metadata and coercion. Current copies use the effective value. Unmodified defaults remain defaults: reading or observing a property does not make its current clone report an explicit local value through `ReadLocalValue`.

For a mutable source, `GetAsFrozen()` creates the copy before freezing it; freeze eligibility is checked on the resulting copy. If the source is already frozen, the method returns that instance. Copying or freezing can fail without returning a copy.

For the tested case of an object-typed property with a one-way binding and a distinct string supplied through `SetCurrentValue`, `Clone()` and `GetAsFrozen()` throw `InvalidCastException`; `CloneCurrentValue()` and `GetCurrentValueAsFrozen()` instead copy the current string. This behavior follows the retained WPF source: its [local-value read](../validation/InheritanceContextParityV1136/source/DependencyObject.cs.txt) projects the current value, while its [base-copy loop](../validation/InheritanceContextParityV1136/source/Freezable.cs.txt) casts that value to an expression when the entry remains expression-backed. The RPF case is tested on Linux; native WPF execution of this particular binding case has not been verified.

Copies preserve shared Freezable children and mutable graph cycles. They do not copy event handlers or reverse owner contexts. Readonly properties are skipped during copying so the new instance's constructor establishes its readonly state. Frozen copies require their resulting graphs to be freezable.

## Immutable values and defaults

Freeze captures effective values, including applicable metadata defaults and observed per-instance fallback values. It also freezes owned Freezable descendants retained by readonly properties and hidden lower-precedence assignments. Frozen getters read the captured values without mutating reactive storage.

Portable registration and metadata override freeze Freezable default values before publishing them. Other dispatcher-associated objects cannot be shared as metadata defaults. A veto or preparation exception prevents that registration or replacement metadata from being published; an existing metadata entry remains unchanged. This publication guarantee cannot undo arbitrary derived `FreezeCore` effects or children already frozen during preparation.

Metadata reference defaults are shared between owners. Use a frozen shared default when sharing is intended. For independent editable collections, establish an instance-specific value and implement its ownership, copying and freezing rules. Valid frozen defaults on later registered attached properties remain readable from existing frozen resources.

An unmodified mutable factory default is not eagerly created and cloned into a copy: mutable owners obtain independent defaults lazily when they first need the value. Frozen owners may use the shared frozen prototype. Once a value is explicitly assigned or promoted from that default, copies use the normal Freezable clone behavior. This matches the local-entry handling visible in the retained WPF source; it is a source-derived comparison, not a claim of full default-factory parity. The behavior is covered by local Linux regression checks; native Windows validation remains pending.

For ordinary local assignment to a factory-backed property, prior-value capture uses raw WPF entry semantics when there is no stored effective value, inherited source, or other known source or modifier. At that boundary, an unused factory default remains deferred; if the default-style provider supplies a value, its exact result supplies the prior value without a second provider call. This narrowly bypasses RPF's virtual getter and fallback hooks for assignment history, including the certified style result. The callback must leave the assignment authority and raw-source checks valid; otherwise the ordinary value-read path determines the winning history. Ordinary reads and assignments outside this boundary retain the extension hooks.

## Changes and subscription lifetime

`Changed` reports changes to a mutable resource and its owned Freezable descendants. Weak reverse ownership lets a live child outlive discarded owners. An exception does not roll back a committed value: the captured Changed handlers and affected owner notifications are attempted, and the first exception is preserved.

Freeze retires existing portable `ObserveValue` and `ObserveChanges` subscriptions by releasing their observer captures. It also releases inactive `Changed` captures. Retirement invokes no `OnCompleted`, `OnError` or caller-owned disposal callback. Existing subscription handles remain safe to dispose repeatedly, including from another thread. New subscriptions are rejected after freezing, even when the observable was obtained earlier. Use a mutable clone to resume editing and observation.

## Custom fields and compatibility limits

For CLR fields, call `ReadPreamble` before reading, `WritePreamble` before changing state, and `WritePostscript` after the change. Use `OnFreezablePropertyChanged` to reconcile owned child fields. Override the four copy hooks when fields need copying, call the corresponding base hook, and copy children with the matching public clone operation so shared graph identity is preserved. Use `FreezeCore(bool)` for genuine eligibility and preparation work; a successful protected `Freeze(child, false)` immediately makes the child immutable.

Forward cycles currently make `CanFreeze` return false and prevent `Freeze` and frozen-copy operations. Mutable clone variants preserve those cycles. Non-Freezable dependency-object payloads also veto freezing. Arbitrary other CLR reference payloads are copied by reference; freezing cannot make untracked external state immutable. Full expression copying, inheritance-context binding resolution and general default-value factories are not supplied by this foundation. Animation clocks and native media resources require their separate implementations.


## Local verification

Strict Release builds passed with zero warnings/errors on Linux for .NET 8–11. Each runtime passed all 755 presentation, 76 WindowsBase and 27 Core tests; the WindowsBase facade also built on all four targets. The Freezable fixtures exercise graph ownership, copy locality, thread access and observer retirement. These checks do not establish Windows/macOS execution or full WPF compatibility.

## Assigned collection defaults during copying and freezing

Graph capture preserves an assigned value without asking its fallback factory for
an unused replacement. This matters when an owned mutable default collection
promotes its first edit to local storage and releases its old fallback cache.
Clone, current-value clone, frozen copies and Freeze retain the assigned collection,
shared child identity and immutable descendants. Observed, unmodified defaults
keep their default origin rather than becoming local values.

Ten regression cases cover all five graph operations for promoted and unmodified
collections. On Linux/.NET 10, the previous implementation fails all five promoted
cases while the five unmodified cases pass; the corrected implementation passes
all ten on each of .NET 8–11. All 94 WindowsBase tests and the integrated 794
presentation and 131 Skia tests also pass per runtime in strict Release builds.
Windows and macOS reference execution remains pending.

## Measured retained-resource allocation

Graph capture now fills its existing local/current assignment snapshots directly,
avoiding two redundant temporary dictionaries. Change propagation allocates the
ordinary-owner list only when such owners exist. Getter evaluation, graph identity,
reservation checks, origin handling and error-safe callback ordering are preserved.

The [retained scene workloads](../benchmarks/RPF.RetainedScene.Benchmarks) preserve
all 70 A/B rows from five fresh processes per variant. Shared mesh updates measured
608→576 bytes per iteration; paint updates 1,216→1,184; aligned-seek invalidation
392→360; clone/freeze setup 109,232→99,184. Frozen reads and cached bounds measured
zero bytes in both variants. These are current-thread managed allocation counts,
not native memory, frame rate or a Microsoft WPF comparison.

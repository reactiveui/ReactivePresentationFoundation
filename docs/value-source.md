# Value source

`System.Windows.ValueSource` is a value container for a dependency property's base source and four modifier flags, including source-derived equality and hashing quirks. Strict builds, eight focused tests, whole-file coverage gates and exact genuine reference/runtime metadata comparisons passed. See the [actual managed results](validation/managed-contracts-2026-10-18/README.md) for receipts and actor boundaries, and the [dated validation record](validation/value-source-2026-10-18/README.md) for source authority.

The public struct has five get-only properties: `BaseValueSource`, `IsExpression`, `IsAnimated`, `IsCoerced` and `IsCurrent`. It also declares `Equals(object o)`, `GetHashCode()`, `==` and `!=`. It is an ordinary struct without readonly metadata or an `IEquatable<ValueSource>` interface. Reference annotations on `Equals` remain nullable-oblivious.

## Construction and reading

Default value construction produces `BaseValueSource.Unknown` and four false flags:

```csharp
using System.Windows;

ValueSource source = default;
BaseValueSource origin = source.BaseValueSource; // Unknown
bool expression = source.IsExpression;          // false
bool current = source.IsCurrent;                // false
```

This is an illustrative contract example, not an executed consumer receipt. `new ValueSource()` also performs ordinary zero-initialization; there is no declared public constructor taking source or flag values, public setter or factory.

The internal constructor stores a base source and all four flags. `IsExpression`, `IsAnimated`, `IsCoerced` and `IsCurrent` describe expression, animation, coercion and current-value state respectively. Reading these fields does not query an object or evaluate a property. This slice adds no `DependencyPropertyHelper` or `GetValueSource` path, so it supplies no public way to obtain populated state from the dependency-property store.

## Equality and hashing

`Equals`, `==` and `!=` compare the base source and the expression, animation and coercion flags. They intentionally ignore `IsCurrent`: two values can compare equal while reporting different current-value flags. `Equals` returns false for null and unrelated boxed types.

`GetHashCode()` returns only the stored `BaseValueSource` hash. Unequal values with the same base source can therefore share a hash, and current-value differences cannot distinguish hash-set keys. Applications needing to distinguish all five properties must compare those properties explicitly.

## Internal scope and validation boundary

The constructor takes the genuine internal `BaseValueSourceInternal` enum, whose underlying type is `Int16`. The added WindowsBase declaration retains its 12 constants; the existing public `BaseValueSource` enum is unchanged. The constructor's enum cast preserves undefined signed values rather than validating them. These internal details support source fidelity and fixture coverage; they add no public construction API.

The eight passing focused tests use reflection only inside tests to invoke the actual internal constructor. They cover defined sources, modifier combinations, signed undefined source values, equality, hashing, copies and contract shape. They do not demonstrate dependency-store integration, precedence resolution, binding/expression evaluation, animation/coercion publication or `SetCurrentValue` integration. The genuine ValueSource oracle passed; genuine Windows WPF runtime behavior remains unverified.

# Mutable Freezable defaults

The internal `PropertyMetadata.CreateFreezableDefault` helper registers a frozen `Freezable` prototype while allowing each mutable `Freezable` owner to obtain its own mutable default. The public metadata `DefaultValue` remains the frozen prototype. Ordinary metadata defaults retain their existing behavior; this helper adds no public factory type or public API.

Reading the property on a mutable owner lazily clones and caches the prototype. Repeated reads return that owner's value; different owners receive independent values. Reading alone does not establish a local value: `ReadLocalValue` still returns `DependencyProperty.UnsetValue`. The first mutation promotes the cached value through the ordinary `SetValue` pipeline, including property callbacks and validation.

Replacing the property retires the old default, including an explicit local assignment of the same object. Clearing a local value allows a fresh per-owner default on the next eligible read. Detached defaults cannot later promote themselves back into the owner. Reentrant callbacks and failed promotion release the retired entry. The default's change listener holds a weak reference to its owner so retaining a default does not retain the owner.

The factory cache participates in the existing Freezable graph operations. Clone modes preserve default origin and graph identity, including shared and cyclic references; freezing checks cached defaults and freezes eligible children. Frozen owners and reads reserved by a graph operation use the immutable prototype when there is no cached value, avoiding creation of a mutable default during that operation. This is validation of the internal factory integration, not certification of every collection clone boundary.

Migration is deliberately limited: `GeneralTransform3DGroup` is the intended first consumer, but its migration and collection behavior require separate validation. The factory evidence does not accept or certify that consumer change.

The [validation record](validation/freezable-default-values-2026-10-17/README.md) retains twelve passing focused tests, changed executable-line and branch coverage, strict builds for four target frameworks, and complete declared public/protected metadata comparisons for `DependencyObject`, `Freezable`, and `PropertyMetadata` against the existing RPF baseline. That baseline is not genuine WPF; no whole-type WPF parity claim follows.

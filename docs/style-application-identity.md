# Style application uses graph identity

Explicit element styles, implicit resource styles, default/theme refresh and framework-content styles identify `BasedOn` nodes by reference. Distinct user-derived `Style` instances can compare equal without becoming an inheritance cycle. A user `GetHashCode` override does not participate in these graph guards.

Base setters still apply before derived setters. Derived triggers retain their existing precedence, local values mask style values, and clearing a local value reveals the current style value. Actual reference cycles and incompatible target types still fail validation before replacing an explicitly applied style.

This correction supplies `ReferenceEqualityComparer.Instance` at the three existing traversal-set construction sites. It adds no fields, public declarations, cache, storage model or validation order. Ordinary dependency-property value equality remains available, including legitimate equality calls on the same Style object. Setter/trigger conditions continue to compare their values normally. Template-trigger validation and the separate sealing context keep their existing behavior.

The public WPF metadata permits deriving from `Style` and overriding its virtual hash method. Public `BasedOn` documentation describes inheritance of values not redefined by the derived style. This work uses those public contracts and independently authored RPF code. It does not claim an exact native WPF hash-callback schedule, full Style parity or native Windows execution.

The [validation record](validation/style-application-identity/README.md) preserves five isolated failures before the correction, the identical observer's five successes afterward, seven application regressions and the full 1,250-case Presentation gate. Two bounded allocation pairs report unchanged ordinary construction, first application, first seal and warm-read allocation; forced resource-refresh allocation and CPU speed were not measured.

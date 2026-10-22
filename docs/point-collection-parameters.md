# PointCollection parameter names

PointCollection now accepts WPF's named arguments: `value` on Add, Insert, Remove,
Contains and IndexOf, and `index` on CopyTo. Four protected clone/freeze overrides
use `source`; the explicit IFormattable.ToString implementation uses `provider`.
These eleven declaration corrections retain the existing operations.

The comparison uses Microsoft's genuine Windows Desktop reference pack 10.0.13.
An ordinary caller using all six public named-argument methods previously produced
six CS1739 errors against RPF while compiling against WPF. The same caller now
compiles against both. See the
[declaration and Linux test receipts](validation/point-collection-parameters-2026-10-22/README.md).

Scoped SST1318 suppressions preserve WPF's names where generic interfaces use
different names. Scoped CA1725/SST1318 suppressions preserve the collection's
`source` overrides where Freezable uses `sourceFreezable`. These exceptions exist
solely to retain the verified WPF API; unrelated diagnostics remain enabled.

The declaration audit excludes most custom attributes and recursive nullable
annotations. This is not complete PointCollection or geometry/platform certification.

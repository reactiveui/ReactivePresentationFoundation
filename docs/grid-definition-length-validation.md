# Grid definition length validation

`RowDefinition.Height` and `ColumnDefinition.Width` register dependency-property validation callbacks that require the assigned `GridLength.Value` to be greater than or equal to zero. Both properties default to `new GridLength(1, GridUnitType.Star)`.

The [GridLength value contract](grid-length.md) permits construction of finite negative Pixel and Star lengths. Assignment to these two properties adds a separate constraint:

| Assigned length | Result |
| --- | --- |
| Negative finite Pixel or Star | Rejected with `ArgumentException` |
| Zero, positive finite Pixel or Star | Accepted |
| Negative zero Pixel or Star | Accepted, preserving the value's sign bit |
| Auto constructed from any finite input | Accepted; construction has already normalized its observable `Value` to one |

The CLR setters, `DependencyObject.SetValue`, and `DependencyObject.SetCurrentValue` enforce this constraint. A rejected write preserves both the effective value and the local value, whether the definition was still using its default or already had a local value. A subsequent valid write succeeds, and clearing an accepted local value restores the one-star default. Row and column instances retain independent values.

NaN and infinity cannot reach these callbacks through ordinary `GridLength` construction: the constructor rejects them first. `DependencyProperty.IsValidValue` rejects null and values of the wrong type before invoking the callback.

The [validation fixture](../validation/GridDefinitionValidation/README.md) retains four focused tests and a canonical-reference-compiled typed caller with 194 observations on the composed RPF candidate: 158 ordinary results and 36 expected rejected-write exceptions. The focused coverage gate passes for the changed registration lines, 12/12 executable lines; the collector reports no branches on those lines. The baseline passes two tests and fails the two tests that require the missing callbacks.

Genuine WPF execution and both dependency-substitution attempts were blocked in this environment. These records establish candidate behavior and reference-call compatibility; they do not establish genuine WPF behavioral equivalence or a passing full presentation test suite.

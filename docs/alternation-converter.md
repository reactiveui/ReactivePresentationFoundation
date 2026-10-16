# AlternationConverter

`System.Windows.Controls.AlternationConverter` maps integer indices to an ordered, repeating collection. It is a public, inheritable `IValueConverter` in `PresentationFramework`, with a public parameterless constructor and `[ContentProperty(nameof(Values))]`. The canonical declaration has no `ValueConversionAttribute`. Its public signatures retain nullable-oblivious metadata and the input parameter name `o`.

`Values` is a getter-only `System.Collections.IList`. Each converter owns its own initially empty, mutable list; repeated property reads return the same list. Add, insert, remove, clear and index assignment operations immediately affect later conversions. Values can include null, duplicates and `DependencyProperty.UnsetValue`.

`Convert` accepts boxed `Int32` values. An empty list or any other input, including null, strings, other numeric types and `UnsetValue`, returns `DependencyProperty.UnsetValue`. For a nonempty list, it uses Euclidean wrapping: take the integer remainder by the count, then add the count if the remainder is negative. With `["A", "B", "C"]`, indices `0`, `3` and `-3` select `"A"`; `-1` selects `"C"`; `-4` selects `"C"`. Both `int.MinValue` and `int.MaxValue` select `"B"` for that three-element list. The selected object is returned directly, preserving reference identity, including null or a stored sentinel.

`ConvertBack` returns the boxed integer result of the list's `IndexOf` operation. It uses ordinary list equality, returns the first matching index for duplicates, can find null, and returns `-1` for an absent value or an empty list. Custom equality participates and exceptions it throws propagate. A stored `UnsetValue` is searchable like any other value: reverse lookup returns its index, or `-1` if absent. This differs from the forward conversion failure result, which is the sentinel itself.

Both methods ignore `targetType`, `parameter` and `culture`, including null arguments. They perform collection conversion directly; this bounded implementation does not establish binding transfer or XAML loading behavior.

The [validation fixture](../validation/AlternationConverter/README.md) retains exact canonical 10.0.13 public metadata comparison, 123 genuine 10.0.12 runtime observations and an unchanged canonical-reference-compiled caller returning marker `41`. Actor and independent root focused runs pass 1/1 tests with whole-file coverage of 9/9 executable lines and 6/6 branches (100% each). The runtime observations establish the measured 10.0.12 behavior, not unmeasured 10.0.13 runtime parity.

# BooleanToVisibilityConverter

`System.Windows.Controls.BooleanToVisibilityConverter` is a public sealed, parameterless converter implementing `System.Windows.Data.IValueConverter` in `PresentationFramework`.

| Method | Input | Result |
| --- | --- | --- |
| `Convert` | Boxed `true`, including a non-null nullable Boolean containing `true` | `Visibility.Visible` |
| `Convert` | Any other value, including `false`, null, numbers, strings and visibility values | `Visibility.Collapsed` |
| `ConvertBack` | A `Visibility` value equal to `Visibility.Visible` | `true` |
| `ConvertBack` | Any other value, including `Hidden`, `Collapsed`, invalid visibility values, other enums, integers and null | `false` |

The converter ignores `targetType`, `parameter` and `culture`, including null or incompatible values. It performs no string parsing, numeric coercion or arbitrary object comparison. A nullable Boolean boxes as its Boolean value or null. Consequently, `Convert` never produces `Hidden`, and a false round trip produces `Collapsed` on the forward leg.

The canonical public contract is from Microsoft.WindowsDesktop.App.Ref **10.0.13** metadata and XML. The type has `[Localizability(LocalizationCategory.NeverLocalize)]` and no `ValueConversionAttribute`. Both methods return `object` and accept, in order, `object value`, `Type targetType`, `object parameter`, and `CultureInfo culture`. They are public final virtual interface implementations with no optional parameters or defaults. Return and parameter nullability is oblivious (`Unknown`), preserved through the source's scoped annotation directive. The complete metadata comparison includes flags, modifiers, custom attributes and parameter names; it passes against the actual product assembly. No Microsoft implementation bodies or private state were inspected.

The focused validation exercises the actual product DLL and an unchanged caller compiled against the Microsoft reference assemblies. Five tests pass, including a real RPF `TwoWay` binding on `UIElement.VisibilityProperty`: source Boolean notifications update a `Border`, and explicit target updates for `Hidden`, `Visible` and `Collapsed` flow through `ConvertBack` to the source. This establishes integration with the current RPF binding implementation. It does not establish XAML parser integration or full native WPF behavior.

Runtime evidence has two distinct scopes. An unmodified official PresentationFramework **10.0.12** converter loaded **with RPF PresentationCore and other RPF dependency substitutions** matches all **144** independently authored public observations. In a separate probe using matching official runtime dependencies, **52 non-Visibility `ConvertBack` observations** succeed and match RPF. The matching-runtime forward calls and construction of official `Visibility` inputs are blocked on Linux by PresentationCore's C++ module initialization and its Windows CRT dependency. The 144 substituted-dependency observations do not establish matching-official-runtime or native equivalence.

The strict PresentationFramework producer build completed in **42.66 seconds**, with **0 warnings and 0 errors**. The frozen product actor is `artifacts/presentation-converters-composed-v5/actor/PresentationFramework.dll`, MVID `c5f4d77c-1cc4-4f1f-962f-207c985eb545`, SHA256 `BDC57D0F575742ADA19DD80A814B1DFA4A059F0B2240750E8598CE13E2952C55`. The independent root rerun records **5/5** passing tests and whole-file coverage of **2/2 executable lines and 6/6 branches (100% each)** from a single unfiltered actual-DLL report, exceeding the 98% gate. These percentages describe this converter file, not the assembly or wider WPF surface.

See the [validation README](../validation/BooleanToVisibilityConverter/README.md) for evidence, provenance and reproduction details.

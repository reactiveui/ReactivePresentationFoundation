# Theme assemblies

[Docs](../README.md) > [API reference](README.md) > Theme assemblies

Each theme is its own assembly, such as `RPF.PresentationFramework.Aero2`. [Themes](../fundamentals/themes.md) explains how to choose one. You do not need anything on this page to use a theme. For members that follow a naming pattern, see [member conventions](member-conventions.md).

The types in `Microsoft.Windows.Themes` are the parts that theme templates draw with. A **chrome** is an element that draws the frame and background of a control. Use these types only if you write a control template that copies a theme's look. They draw state changes, such as mouse over, at once and without animation.

The SDK references all the theme packages.

> [!WARNING]
> **Watch out: same names in several themes.** Several themes define classes with the same name, such as `ButtonChrome`. Naming one of them in C# can cause an "exists in both" build error.

## Register a theme (`RPF.Themes`)

Call `Register` to keep a theme in a [Native AOT](../platform/native-aot-and-trimming.md) app. In other apps, the theme loads by itself. These classes are RPF additions.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Aero2Theme` | class | Keeps the default theme, Aero2. | `Register` |
| `AeroTheme` | class | Keeps the Aero theme. | `Register` |
| `AeroLiteTheme` | class | Keeps the AeroLite theme. | `Register` |
| `ClassicTheme` | class | Keeps the gray Classic theme. | `Register` |
| `LunaTheme` | class | Keeps the Luna theme. | `Register` |
| `RoyaleTheme` | class | Keeps the Royale theme. | `Register` |
| `FluentTheme` | class | Keeps the Fluent theme, including its light, dark and high contrast colors. | `Register` |

## Chrome elements (`Microsoft.Windows.Themes`)

The last column lists the theme assemblies that contain each class.

| Type | Kind | What it is for | Main members | Themes |
| --- | --- | --- | --- | --- |
| `ButtonChrome` | class | Draws a button frame. | `RenderMouseOver`, `RenderPressed`, `RenderDefaulted`. See the note below. | Aero, Aero2, Luna, Royale |
| `BulletChrome` | class | Draws the mark of a check box or radio button. | `IsChecked`, `IsRound`, `RenderMouseOver`, `RenderPressed` | Aero, Aero2, Luna, Royale |
| `ListBoxChrome` | class | Draws the frame of list boxes and text boxes. | `RenderFocused`, `RenderMouseOver`, `BorderThickness` | Aero, Aero2 |
| `ScrollChrome` | class | Draws scroll bar thumbs and arrow buttons. | `RenderMouseOver`, `RenderPressed`, `ScrollGlyph` | Aero, Aero2, AeroLite, Luna, Royale |
| `DataGridHeaderBorder` | class | Draws a `DataGrid` header, with its sort arrow. | `IsHovered`, `IsPressed`, `IsSelected`, `SortDirection`, `SeparatorBrush` | All six themes except Fluent |
| `SystemDropShadowChrome` | class | Draws a soft shadow behind its child. | `Color`, `CornerRadius` | All six themes except Fluent |
| `ClassicBorderDecorator` | class | Draws the raised and sunken borders of the old Windows look. | `BorderStyle`, `BorderThickness`, `ClassicBorderBrush` | Classic |

Some members differ between themes:

- `ButtonChrome` uses `Background` and `RoundCorners` in Aero and Aero2. In Luna and Royale it uses `Fill`. Luna also has `ThemeColor`.
- `DataGridHeaderBorder` also has `ThemeColor` in Luna.
- `ScrollChrome` also has `HasOuterBorder` and `Padding` in Luna and Royale. Luna also has `ThemeColor`.
- `BulletChrome` also has `BorderThickness` in Luna and Royale.

The blocks below list the members once. Each one names the themes that have a member when not all themes do. Setting a property redraws the element.

<details>
<summary><code>ButtonChrome</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Background` | property | `Brush` | Fills the button. The default is `null`. Aero and Aero2. |
| `Fill` | property | `Brush` | Fills an enabled button that is not pressed. The default is `null`. Luna and Royale. |
| `BorderBrush` | property | `Brush` | Draws the border of an enabled button. The default is `null`. |
| `RenderDefaulted` | property | `bool` | Draws the look of the default button. The default is `false`. |
| `RenderMouseOver` | property | `bool` | Draws the look with the pointer over the button. The default is `false`. |
| `RenderPressed` | property | `bool` | Draws the pressed look. The default is `false`. |
| `RoundCorners` | property | `bool` | Rounds the left corners as well as the right ones. The default is `true`. Aero and Aero2. |
| `ThemeColor` | property | `ThemeColor` | Picks blue, olive or silver. The default is `NormalColor`. An invalid value throws `ArgumentException`. Luna. |

</details>

<details>
<summary><code>BulletChrome</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Background` | property | `Brush` | Fills the bullet. The default is `null`. |
| `BorderBrush` | property | `Brush` | Draws the border. The default is `null`. |
| `BorderThickness` | property | `Thickness` | The width of the border. The default is `0`. Luna and Royale. |
| `IsChecked` | property | `bool?` | The state to draw. `null` is the indeterminate state. The default is `false`. |
| `IsRound` | property | `bool` | Draws the round mark of a radio button. The default is `false`. |
| `RenderMouseOver` | property | `bool` | Draws the look with the pointer over it. The default is `false`. |
| `RenderPressed` | property | `bool` | Draws the pressed look. The default is `false`. |

</details>

<details>
<summary><code>ListBoxChrome</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Background` | property | `Brush` | Fills the element. The default is `null`. |
| `BorderBrush` | property | `Brush` | Draws the border. The default is `null`. |
| `BorderThickness` | property | `Thickness` | The width of the border. The default is `1` on every side. |
| `RenderFocused` | property | `bool` | Draws the look with keyboard focus. The default is `false`. |
| `RenderMouseOver` | property | `bool` | Draws the look with the pointer over it. The default is `false`. |

</details>

<details>
<summary><code>ScrollChrome</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `RenderMouseOver` | property | `bool` | Draws the look with the pointer over it. The default is `false`. |
| `RenderPressed` | property | `bool` | Draws the pressed look. The default is `false`. |
| `ScrollGlyphProperty` | static field | `DependencyProperty` | The attached property that stores the picture. The default is `ScrollGlyph.None`. |
| `GetScrollGlyph` | static method | `(DependencyObject element) → ScrollGlyph` | Reads the picture of an element. A `null` element throws `ArgumentNullException`. |
| `SetScrollGlyph` | static method | `(DependencyObject element, ScrollGlyph value) → void` | Sets the picture of an element. A `null` element throws `ArgumentNullException`. |
| `HasOuterBorder` | property | `bool` | Draws the white outer line and the shadow. The default is `true`. The silver scheme always draws the line. Luna and Royale. |
| `Padding` | property | `Thickness` | Space kept free around the frame. It applies only when something sets it. Luna and Royale. The default is `0`. |
| `ThemeColor` | property | `ThemeColor` | Picks blue, olive or silver. The default is `NormalColor`. An invalid value throws `ArgumentException`. Luna. |

</details>

<details>
<summary><code>DataGridHeaderBorder</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `IsClickable` | property | `bool` | Lets the header react to the pointer. The default is `true`. |
| `IsHovered` | property | `bool` | Draws the look with the pointer over it. The default is `false`. |
| `IsPressed` | property | `bool` | Draws the pressed look. The default is `false`. |
| `IsSelected` | property | `bool` | Draws the selected look. The default is `false`. |
| `Orientation` | property | `Orientation` | `Vertical` draws a column header and `Horizontal` a row header. The default is `Vertical`. |
| `SeparatorBrush` | property | `Brush` | Paints the lines between headers. The default is `null`. |
| `SeparatorVisibility` | property | `Visibility` | Shows or hides those lines. The default is `Visible`. |
| `SortDirection` | property | `ListSortDirection?` | Draws the sort arrow. `null` means not sorted and is the default. |
| `ThemeColor` | property | `ThemeColor` | Picks blue, olive or silver. The default is `NormalColor`. An invalid value throws `ArgumentException`. Luna. |

</details>

<details>
<summary><code>SystemDropShadowChrome</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Color` | property | `Color` | The color of the shadow. The default is black with alpha `0x71`. |
| `CornerRadius` | property | `CornerRadius` | Rounds the shadow corners. The default is `0`. |

</details>

<details>
<summary><code>ClassicBorderDecorator</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Background` | property | `Brush` | Fills the area inside the border. A solid color other than the system control color also colors the bevels. The default is `null`. |
| `BorderBrush` | property | `Brush` | Any brush other than `ClassicBorderBrush` draws a plain border, except for tabs and radio buttons. |
| `BorderStyle` | property | `ClassicBorderStyle` | The kind of border. The default is `Raised`. A value outside the enum throws `ArgumentException`. |
| `BorderThickness` | property | `Thickness` | The width of the whole border. The default is `0`. A negative, infinite or `NaN` side throws `ArgumentException`. |
| `ClassicBorderBrush` | static property | `Brush` (get only) | The marker brush that makes the border follow `BorderStyle`. The default is one shared brush. |

</details>

## Enums and converters (`Microsoft.Windows.Themes`)

| Type | Kind | What it is for | Main members | Themes |
| --- | --- | --- | --- | --- |
| `ScrollGlyph` | enum | The picture drawn on a scroll bar part. | `None`, `LeftArrow`, `RightArrow`, `UpArrow`, `DownArrow`, `VerticalGripper`, `HorizontalGripper` | Aero, Aero2, AeroLite, Luna, Royale |
| `ThemeColor` | enum | The Luna color. | Values: `NormalColor`, `Homestead`, `Metallic` | Luna |
| `ClassicBorderStyle` | enum | The kind of Classic border. | Such as `Raised`, `RaisedPressed`, `Sunken`, `Etched`, `HorizontalLine`, `TabTop`, `RadioButton` | Classic |
| `PlatformCulture` | class | Gives the reading direction for theme resources. | `FlowDirection` | All six themes except Fluent |
| `ProgressBarBrushConverter` | class | Builds the block pattern of a progress bar. | `Convert`, `ConvertBack` (returns `null`, so it does not convert back) | AeroLite, Classic, Luna, Royale |
| `ProgressBarHighlightConverter` | class | Builds the moving highlight of a progress bar. | `Convert`, `ConvertBack` (returns `null`, so it does not convert back) | Aero, Aero2 |

<details>
<summary><code>ClassicBorderStyle</code> members</summary>

| Value | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `None` | value | `0` | No border. |
| `Raised` | value | `1` | A button. |
| `RaisedPressed` | value | `2` | A pressed button. |
| `RaisedFocused` | value | `3` | A focused or default button. |
| `Sunken` | value | `4` | A list box, text box or check box. |
| `Etched` | value | `5` | A group box. |
| `HorizontalLine` | value | `6` | A horizontal separator. |
| `VerticalLine` | value | `7` | A vertical separator. |
| `TabRight` | value | `8` | A tab on the right. |
| `TabTop` | value | `9` | A tab at the top. |
| `TabLeft` | value | `10` | A tab on the left. |
| `TabBottom` | value | `11` | A tab at the bottom. |
| `ThinRaised` | value | `12` | A top menu item or toolbar button under the pointer. |
| `ThinPressed` | value | `13` | The same parts when pressed. |
| `AltRaised` | value | `14` | A scroll bar button. |
| `AltPressed` | value | `15` | A pressed scroll bar button. |
| `RadioButton` | value | `16` | A radio button. |

</details>

> [!NOTE]
> **Compare `ScrollGlyph` values by name.** The AeroLite one has only `None`, `VerticalGripper` and `HorizontalGripper`, with different numbers. Compare values by name.

## Reactive members

The `RPF.Reactive.Themes.*` packages add observables for the chrome elements. See [other packages](other-packages.md#reactive-theme-members).

## See also

- [Themes](../fundamentals/themes.md)
- [Control templates](../fundamentals/templates.md)

# System settings types

[Docs](../README.md) > [API reference](README.md) > System settings types

These are the members of `SystemColors`, `SystemFonts` and `SystemParameters`. To learn how to use them, start with [system settings](../platform/system-settings.md). Naming patterns are in [member conventions](member-conventions.md).

The type rows are in [System.Windows (PresentationFramework)](system-windows-framework.md#system-settings-and-themes).

> [!NOTE]
> **Keys and values come in pairs.** A member whose name ends in `Key` is the resource key of the member without it. Use the key with `SetResourceReference` so your element follows changes.

Every property here is static and get only. None of them declares an exception.

## SystemColors

Every color has a `Color` value, a frozen `SolidColorBrush` and a key for each. On Windows, RPF reads the colors from the system. On other systems it uses your `SystemColorSource`, and otherwise the default listed here.

> [!IMPORTANT]
> **Limit: accent brushes in high contrast.** While high contrast is on, the `AccentColor...Brush` properties return the highlight text color.

<details>
<summary><code>SystemColors</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AccentColor`, `AccentColorBrush`, `AccentColorKey`, `AccentColorBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | The accent color the user chose. Default #0078D7. |
| `AccentColorLight1`, `AccentColorLight1Brush`, `AccentColorLight1Key`, `AccentColorLight1BrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | A slightly lighter accent. Default #429CE3. |
| `AccentColorLight2`, `AccentColorLight2Brush`, `AccentColorLight2Key`, `AccentColorLight2BrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | A lighter accent. Default #7AB6EA. |
| `AccentColorLight3`, `AccentColorLight3Brush`, `AccentColorLight3Key`, `AccentColorLight3BrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | The lightest accent. Default #C7E0F4. |
| `AccentColorDark1`, `AccentColorDark1Brush`, `AccentColorDark1Key`, `AccentColorDark1BrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | A slightly darker accent. Default #005A9E. |
| `AccentColorDark2`, `AccentColorDark2Brush`, `AccentColorDark2Key`, `AccentColorDark2BrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | A darker accent. Default #004578. |
| `AccentColorDark3`, `AccentColorDark3Brush`, `AccentColorDark3Key`, `AccentColorDark3BrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | The darkest accent. Default #002A4D. |
| `ActiveBorderColor`, `ActiveBorderBrush`, `ActiveBorderColorKey`, `ActiveBorderBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | The border of the active window. Default #B4B4B4. |
| `ActiveCaptionColor`, `ActiveCaptionBrush`, `ActiveCaptionColorKey`, `ActiveCaptionBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | The title bar of the active window. Default #99B4D1. |
| `ActiveCaptionTextColor`, `ActiveCaptionTextBrush`, `ActiveCaptionTextColorKey`, `ActiveCaptionTextBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | Text in the active title bar. Default #000000. |
| `AppWorkspaceColor`, `AppWorkspaceBrush`, `AppWorkspaceColorKey`, `AppWorkspaceBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | The background behind document windows. Default #ABABAB. |
| `ControlColor`, `ControlBrush`, `ControlColorKey`, `ControlBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | The face of buttons and other controls. Default #F0F0F0. |
| `ControlDarkColor`, `ControlDarkBrush`, `ControlDarkColorKey`, `ControlDarkBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | The shadow of a 3D control. Default #A0A0A0. |
| `ControlDarkDarkColor`, `ControlDarkDarkBrush`, `ControlDarkDarkColorKey`, `ControlDarkDarkBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | The darkest shadow of a 3D control. Default #696969. |
| `ControlLightColor`, `ControlLightBrush`, `ControlLightColorKey`, `ControlLightBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | The highlight of a 3D control. Default #E3E3E3. |
| `ControlLightLightColor`, `ControlLightLightBrush`, `ControlLightLightColorKey`, `ControlLightLightBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | The brightest highlight of a 3D control. Default #FFFFFF. |
| `ControlTextColor`, `ControlTextBrush`, `ControlTextColorKey`, `ControlTextBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | Text on controls. Default #000000. |
| `DesktopColor`, `DesktopBrush`, `DesktopColorKey`, `DesktopBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | The desktop background. Default #000000. |
| `GradientActiveCaptionColor`, `GradientActiveCaptionBrush`, `GradientActiveCaptionColorKey`, `GradientActiveCaptionBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | The second color of an active title bar gradient. Default #B9D1EA. |
| `GradientInactiveCaptionColor`, `GradientInactiveCaptionBrush`, `GradientInactiveCaptionColorKey`, `GradientInactiveCaptionBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | The second color of an inactive title bar gradient. Default #D7E4F2. |
| `GrayTextColor`, `GrayTextBrush`, `GrayTextColorKey`, `GrayTextBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | Disabled text. Default #6D6D6D. |
| `HighlightColor`, `HighlightBrush`, `HighlightColorKey`, `HighlightBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | The background of selected items. Default #0078D7. |
| `HighlightTextColor`, `HighlightTextBrush`, `HighlightTextColorKey`, `HighlightTextBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | Text on selected items. Default #FFFFFF. |
| `HotTrackColor`, `HotTrackBrush`, `HotTrackColorKey`, `HotTrackBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | Links and items under the pointer. Default #0066CC. |
| `InactiveBorderColor`, `InactiveBorderBrush`, `InactiveBorderColorKey`, `InactiveBorderBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | The border of an inactive window. Default #F4F7FC. |
| `InactiveCaptionColor`, `InactiveCaptionBrush`, `InactiveCaptionColorKey`, `InactiveCaptionBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | The title bar of an inactive window. Default #F4F7FC. |
| `InactiveCaptionTextColor`, `InactiveCaptionTextBrush`, `InactiveCaptionTextColorKey`, `InactiveCaptionTextBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | Text in an inactive title bar. Default #434E54. |
| `InactiveSelectionHighlightBrush`, `InactiveSelectionHighlightBrushKey` | property | `SolidColorBrush`, `ResourceKey` | Selected items in a control without focus. Defaults to the control color. |
| `InactiveSelectionHighlightTextBrush`, `InactiveSelectionHighlightTextBrushKey` | property | `SolidColorBrush`, `ResourceKey` | Text on those items. Defaults to the control text color. |
| `InfoColor`, `InfoBrush`, `InfoColorKey`, `InfoBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | The background of tooltips. Default #FFFFE1. |
| `InfoTextColor`, `InfoTextBrush`, `InfoTextColorKey`, `InfoTextBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | Text in tooltips. Default #000000. |
| `MenuBarColor`, `MenuBarBrush`, `MenuBarColorKey`, `MenuBarBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | The menu bar. Default #F0F0F0. |
| `MenuColor`, `MenuBrush`, `MenuColorKey`, `MenuBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | Menus. Default #F0F0F0. |
| `MenuHighlightColor`, `MenuHighlightBrush`, `MenuHighlightColorKey`, `MenuHighlightBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | The menu item under the pointer. Default #0078D7. |
| `MenuTextColor`, `MenuTextBrush`, `MenuTextColorKey`, `MenuTextBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | Text in menus. Default #000000. |
| `ScrollBarColor`, `ScrollBarBrush`, `ScrollBarColorKey`, `ScrollBarBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | The track of a scroll bar. Default #C8C8C8. |
| `WindowColor`, `WindowBrush`, `WindowColorKey`, `WindowBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | The background of a window. Default #FFFFFF. |
| `WindowFrameColor`, `WindowFrameBrush`, `WindowFrameColorKey`, `WindowFrameBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | Thin window frames. Default #646464. |
| `WindowTextColor`, `WindowTextBrush`, `WindowTextColorKey`, `WindowTextBrushKey` | property | `Color`, `SolidColorBrush`, `ResourceKey` | Text in a window. Default #000000. |

</details>

## SystemFonts

There are six desktop fonts. Each has five values and a key for each value. The defaults are Segoe UI, size 12, normal weight, normal style and no decorations. RPF uses Segoe UI too when the desktop names a family that is not installed.

<details>
<summary><code>SystemFonts</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CaptionFontFamily`, `CaptionFontFamilyKey` | property | `FontFamily`, `ResourceKey` | Family of the font for title bars. |
| `CaptionFontSize`, `CaptionFontSizeKey` | property | `double`, `ResourceKey` | Size of the font for title bars. |
| `CaptionFontStyle`, `CaptionFontStyleKey` | property | `FontStyle`, `ResourceKey` | Style, such as italic, of the font for title bars. |
| `CaptionFontWeight`, `CaptionFontWeightKey` | property | `FontWeight`, `ResourceKey` | Weight, such as bold, of the font for title bars. |
| `CaptionFontTextDecorations`, `CaptionFontTextDecorationsKey` | property | `TextDecorationCollection`, `ResourceKey` | Underline and strikethrough of the font for title bars. |
| `SmallCaptionFontFamily`, `SmallCaptionFontFamilyKey` | property | `FontFamily`, `ResourceKey` | Family of the font for small title bars. |
| `SmallCaptionFontSize`, `SmallCaptionFontSizeKey` | property | `double`, `ResourceKey` | Size of the font for small title bars. |
| `SmallCaptionFontStyle`, `SmallCaptionFontStyleKey` | property | `FontStyle`, `ResourceKey` | Style, such as italic, of the font for small title bars. |
| `SmallCaptionFontWeight`, `SmallCaptionFontWeightKey` | property | `FontWeight`, `ResourceKey` | Weight, such as bold, of the font for small title bars. |
| `SmallCaptionFontTextDecorations`, `SmallCaptionFontTextDecorationsKey` | property | `TextDecorationCollection`, `ResourceKey` | Underline and strikethrough of the font for small title bars. |
| `MenuFontFamily`, `MenuFontFamilyKey` | property | `FontFamily`, `ResourceKey` | Family of the font for menus. |
| `MenuFontSize`, `MenuFontSizeKey` | property | `double`, `ResourceKey` | Size of the font for menus. |
| `MenuFontStyle`, `MenuFontStyleKey` | property | `FontStyle`, `ResourceKey` | Style, such as italic, of the font for menus. |
| `MenuFontWeight`, `MenuFontWeightKey` | property | `FontWeight`, `ResourceKey` | Weight, such as bold, of the font for menus. |
| `MenuFontTextDecorations`, `MenuFontTextDecorationsKey` | property | `TextDecorationCollection`, `ResourceKey` | Underline and strikethrough of the font for menus. |
| `MessageFontFamily`, `MessageFontFamilyKey` | property | `FontFamily`, `ResourceKey` | Family of the font for message boxes and, by default, controls. |
| `MessageFontSize`, `MessageFontSizeKey` | property | `double`, `ResourceKey` | Size of the font for message boxes and, by default, controls. |
| `MessageFontStyle`, `MessageFontStyleKey` | property | `FontStyle`, `ResourceKey` | Style, such as italic, of the font for message boxes and, by default, controls. |
| `MessageFontWeight`, `MessageFontWeightKey` | property | `FontWeight`, `ResourceKey` | Weight, such as bold, of the font for message boxes and, by default, controls. |
| `MessageFontTextDecorations`, `MessageFontTextDecorationsKey` | property | `TextDecorationCollection`, `ResourceKey` | Underline and strikethrough of the font for message boxes and, by default, controls. |
| `StatusFontFamily`, `StatusFontFamilyKey` | property | `FontFamily`, `ResourceKey` | Family of the font for status bars. |
| `StatusFontSize`, `StatusFontSizeKey` | property | `double`, `ResourceKey` | Size of the font for status bars. |
| `StatusFontStyle`, `StatusFontStyleKey` | property | `FontStyle`, `ResourceKey` | Style, such as italic, of the font for status bars. |
| `StatusFontWeight`, `StatusFontWeightKey` | property | `FontWeight`, `ResourceKey` | Weight, such as bold, of the font for status bars. |
| `StatusFontTextDecorations`, `StatusFontTextDecorationsKey` | property | `TextDecorationCollection`, `ResourceKey` | Underline and strikethrough of the font for status bars. |
| `IconFontFamily`, `IconFontFamilyKey` | property | `FontFamily`, `ResourceKey` | Family of the font for icon labels. |
| `IconFontSize`, `IconFontSizeKey` | property | `double`, `ResourceKey` | Size of the font for icon labels. |
| `IconFontStyle`, `IconFontStyleKey` | property | `FontStyle`, `ResourceKey` | Style, such as italic, of the font for icon labels. |
| `IconFontWeight`, `IconFontWeightKey` | property | `FontWeight`, `ResourceKey` | Weight, such as bold, of the font for icon labels. |
| `IconFontTextDecorations`, `IconFontTextDecorationsKey` | property | `TextDecorationCollection`, `ResourceKey` | Underline and strikethrough of the font for icon labels. |

</details>

## SystemParameters

"Desktop" means RPF reads the value from the running desktop or your `SystemMetricsSource`, and uses the default when it cannot. "Fixed" means RPF does not read it. Sizes are in device-independent units.

<details>
<summary><code>SystemParameters</code> members: screens and windows</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `PrimaryScreenWidth`, `PrimaryScreenWidthKey` | property | `double`, `ResourceKey` | Width of the main screen. Desktop, default 1920. |
| `PrimaryScreenHeight`, `PrimaryScreenHeightKey` | property | `double`, `ResourceKey` | Height of the main screen. Desktop, default 1080. |
| `VirtualScreenLeft`, `VirtualScreenLeftKey` | property | `double`, `ResourceKey` | Left edge of the area that covers all screens. Desktop, default 0. |
| `VirtualScreenTop`, `VirtualScreenTopKey` | property | `double`, `ResourceKey` | Top edge of that area. Desktop, default 0. |
| `VirtualScreenWidth`, `VirtualScreenWidthKey` | property | `double`, `ResourceKey` | Width of the area that covers all screens. Desktop, default 1920. |
| `VirtualScreenHeight`, `VirtualScreenHeightKey` | property | `double`, `ResourceKey` | Height of that area. Desktop, default 1080. |
| `WorkArea`, `WorkAreaKey` | property | `Rect`, `ResourceKey` | The part of the main screen not used by the taskbar or panels. The default is 1920 by 1040 at 0, 0. Desktop. |
| `FullPrimaryScreenWidth`, `FullPrimaryScreenWidthKey` | property | `double`, `ResourceKey` | Client width of a full-screen window. Desktop, default 1920. |
| `FullPrimaryScreenHeight`, `FullPrimaryScreenHeightKey` | property | `double`, `ResourceKey` | Client height of a full-screen window. Desktop, default 1057. |
| `MaximizedPrimaryScreenWidth`, `MaximizedPrimaryScreenWidthKey` | property | `double`, `ResourceKey` | Width of a maximized window. Desktop, default 1912. |
| `MaximizedPrimaryScreenHeight`, `MaximizedPrimaryScreenHeightKey` | property | `double`, `ResourceKey` | Height of a maximized window. Desktop, default 1040. |
| `MaximumWindowTrackWidth`, `MaximumWindowTrackWidthKey` | property | `double`, `ResourceKey` | Widest a user can drag a window. Fixed at 1920. |
| `MaximumWindowTrackHeight`, `MaximumWindowTrackHeightKey` | property | `double`, `ResourceKey` | Tallest a user can drag a window. Fixed at 1080. |
| `MinimumWindowTrackWidth`, `MinimumWindowTrackWidthKey` | property | `double`, `ResourceKey` | Narrowest a user can drag a window. Fixed at 136. |
| `MinimumWindowTrackHeight`, `MinimumWindowTrackHeightKey` | property | `double`, `ResourceKey` | Shortest a user can drag a window. Fixed at 36. |
| `MinimumWindowWidth`, `MinimumWindowWidthKey` | property | `double`, `ResourceKey` | Smallest window width. Fixed at 136. |
| `MinimumWindowHeight`, `MinimumWindowHeightKey` | property | `double`, `ResourceKey` | Smallest window height. Fixed at 28. |
| `MinimizedWindowWidth`, `MinimizedWindowWidthKey` | property | `double`, `ResourceKey` | Width of a minimized window. Fixed at 160. |
| `MinimizedWindowHeight`, `MinimizedWindowHeightKey` | property | `double`, `ResourceKey` | Height of a minimized window. Fixed at 28. |
| `MinimizedGridWidth`, `MinimizedGridWidthKey` | property | `double`, `ResourceKey` | Width of the grid cell for a minimized window. Fixed at 50. |
| `MinimizedGridHeight`, `MinimizedGridHeightKey` | property | `double`, `ResourceKey` | Height of that cell. Fixed at 50. |

</details>

<details>
<summary><code>SystemParameters</code> members: borders, scroll bars and title bars</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Border`, `BorderKey` | property | `int`, `ResourceKey` | Window border multiplier, used by old Windows themes. Fixed at 1. |
| `BorderWidth`, `BorderWidthKey` | property | `double`, `ResourceKey` | Width of a thin border. Desktop, default 1. |
| `ThinHorizontalBorderHeight`, `ThinHorizontalBorderHeightKey` | property | `double`, `ResourceKey` | Height of a thin horizontal edge. Desktop, default 1. |
| `ThinVerticalBorderWidth`, `ThinVerticalBorderWidthKey` | property | `double`, `ResourceKey` | Width of a thin vertical edge. Desktop, default 1. |
| `ThickHorizontalBorderHeight`, `ThickHorizontalBorderHeightKey` | property | `double`, `ResourceKey` | Height of a thick 3D edge. Desktop, default 5. |
| `ThickVerticalBorderWidth`, `ThickVerticalBorderWidthKey` | property | `double`, `ResourceKey` | Width of a thick 3D edge. Desktop, default 5. |
| `FixedFrameHorizontalBorderHeight`, `FixedFrameHorizontalBorderHeightKey` | property | `double`, `ResourceKey` | Edge height of a window that cannot resize. Desktop, default 3. |
| `FixedFrameVerticalBorderWidth`, `FixedFrameVerticalBorderWidthKey` | property | `double`, `ResourceKey` | Edge width of a window that cannot resize. Desktop, default 3. |
| `ResizeFrameHorizontalBorderHeight`, `ResizeFrameHorizontalBorderHeightKey` | property | `double`, `ResourceKey` | Edge height of a resizable window. Desktop, default 4. |
| `ResizeFrameVerticalBorderWidth`, `ResizeFrameVerticalBorderWidthKey` | property | `double`, `ResourceKey` | Edge width of a resizable window. Desktop, default 4. |
| `FocusBorderWidth`, `FocusBorderWidthKey` | property | `double`, `ResourceKey` | Width of the focus outline. Fixed at 1. |
| `FocusBorderHeight`, `FocusBorderHeightKey` | property | `double`, `ResourceKey` | Height of the focus outline. Fixed at 1. |
| `FocusHorizontalBorderHeight`, `FocusHorizontalBorderHeightKey` | property | `double`, `ResourceKey` | Height of the horizontal focus edge. Fixed at 1. |
| `FocusVerticalBorderWidth`, `FocusVerticalBorderWidthKey` | property | `double`, `ResourceKey` | Width of the vertical focus edge. Fixed at 1. |
| `ScrollWidth`, `ScrollWidthKey` | property | `double`, `ResourceKey` | Width of a scroll bar in the window frame. Desktop, default 17. |
| `ScrollHeight`, `ScrollHeightKey` | property | `double`, `ResourceKey` | Height of a scroll bar in the window frame. Desktop, default 17. |
| `VerticalScrollBarWidth`, `VerticalScrollBarWidthKey` | property | `double`, `ResourceKey` | Width of a vertical scroll bar. Desktop, default 17. |
| `VerticalScrollBarButtonHeight`, `VerticalScrollBarButtonHeightKey` | property | `double`, `ResourceKey` | Height of its arrow buttons. Desktop, default 17. |
| `VerticalScrollBarThumbHeight`, `VerticalScrollBarThumbHeightKey` | property | `double`, `ResourceKey` | Height of its thumb. Desktop, default 17. |
| `HorizontalScrollBarHeight`, `HorizontalScrollBarHeightKey` | property | `double`, `ResourceKey` | Height of a horizontal scroll bar. Desktop, default 17. |
| `HorizontalScrollBarButtonWidth`, `HorizontalScrollBarButtonWidthKey` | property | `double`, `ResourceKey` | Width of its arrow buttons. Desktop, default 17. |
| `HorizontalScrollBarThumbWidth`, `HorizontalScrollBarThumbWidthKey` | property | `double`, `ResourceKey` | Width of its thumb. Desktop, default 17. |
| `CaptionWidth`, `CaptionWidthKey` | property | `double`, `ResourceKey` | Width of the title bar button area. Desktop, default 138. |
| `CaptionHeight`, `CaptionHeightKey` | property | `double`, `ResourceKey` | Height of the title bar button area. Desktop, default 23. |
| `SmallCaptionWidth`, `SmallCaptionWidthKey` | property | `double`, `ResourceKey` | The same width for a small title bar. Desktop, default 138. |
| `SmallCaptionHeight`, `SmallCaptionHeightKey` | property | `double`, `ResourceKey` | The same height for a small title bar. Desktop, default 19. |
| `WindowCaptionHeight`, `WindowCaptionHeightKey` | property | `double`, `ResourceKey` | Height of the title bar. Desktop, default 23. |
| `WindowCaptionButtonWidth`, `WindowCaptionButtonWidthKey` | property | `double`, `ResourceKey` | Width of a title bar button. Desktop, default 30. |
| `WindowCaptionButtonHeight`, `WindowCaptionButtonHeightKey` | property | `double`, `ResourceKey` | Height of a title bar button. Desktop, default 20. |
| `SmallWindowCaptionButtonWidth`, `SmallWindowCaptionButtonWidthKey` | property | `double`, `ResourceKey` | Width of a button on a small title bar. Desktop, default 29. |
| `SmallWindowCaptionButtonHeight`, `SmallWindowCaptionButtonHeightKey` | property | `double`, `ResourceKey` | Height of a button on a small title bar. Desktop, default 19. |
| `KanjiWindowHeight`, `KanjiWindowHeightKey` | property | `double`, `ResourceKey` | Height of the old Japanese input window. Fixed at 0. |

</details>

<details>
<summary><code>SystemParameters</code> members: menus</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `MenuWidth`, `MenuWidthKey` | property | `double`, `ResourceKey` | Width of a menu bar button. Desktop, default 1920. |
| `MenuHeight`, `MenuHeightKey` | property | `double`, `ResourceKey` | Height of a menu bar button. Desktop, default 20. |
| `MenuBarHeight`, `MenuBarHeightKey` | property | `double`, `ResourceKey` | Height of the menu bar. Fixed at 20. |
| `MenuButtonWidth`, `MenuButtonWidthKey` | property | `double`, `ResourceKey` | Width of a button on the menu bar. Fixed at 18. |
| `MenuButtonHeight`, `MenuButtonHeightKey` | property | `double`, `ResourceKey` | Height of that button. Fixed at 18. |
| `MenuCheckmarkWidth`, `MenuCheckmarkWidthKey` | property | `double`, `ResourceKey` | Width of a menu check mark. Fixed at 13. |
| `MenuCheckmarkHeight`, `MenuCheckmarkHeightKey` | property | `double`, `ResourceKey` | Height of a menu check mark. Fixed at 13. |
| `MenuShowDelay`, `MenuShowDelayKey` | property | `int`, `ResourceKey` | Milliseconds before a submenu opens. Desktop, default 400. |
| `MenuDropAlignment`, `MenuDropAlignmentKey` | property | `bool`, `ResourceKey` | Menus line up on the right of their button. Desktop, default false. |
| `IsMenuDropRightAligned`, `IsMenuDropRightAlignedKey` | property | `bool`, `ResourceKey` | Menus drop to the right side. Fixed at false. |
| `FlatMenu`, `FlatMenuKey` | property | `bool`, `ResourceKey` | Menus have a flat look. Fixed at true. |
| `MenuAnimation`, `MenuAnimationKey` | property | `bool`, `ResourceKey` | Menus animate when they open. Desktop, default true. |
| `MenuFade`, `MenuFadeKey` | property | `bool`, `ResourceKey` | Menu animation fades instead of scrolls. Desktop, default true. |
| `MenuPopupAnimation`, `MenuPopupAnimationKey` | property | `PopupAnimation`, `ResourceKey` | Result of the two switches above: `None`, `Fade` or `Scroll`. |

</details>

<details>
<summary><code>SystemParameters</code> members: animation and effects</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ClientAreaAnimation`, `ClientAreaAnimationKey` | property | `bool`, `ResourceKey` | Elements are animated. Desktop, default true. |
| `UIEffects`, `UIEffectsKey` | property | `bool`, `ResourceKey` | Interface effects are on. Desktop, default true. |
| `ComboBoxAnimation`, `ComboBoxAnimationKey` | property | `bool`, `ResourceKey` | Drop-down lists animate. Desktop, default true. |
| `ComboBoxPopupAnimation`, `ComboBoxPopupAnimationKey` | property | `PopupAnimation`, `ResourceKey` | `Slide` when drop-down lists animate, else `None`. |
| `ToolTipAnimation`, `ToolTipAnimationKey` | property | `bool`, `ResourceKey` | Tooltips animate. Desktop, default true. |
| `ToolTipFade`, `ToolTipFadeKey` | property | `bool`, `ResourceKey` | Tooltip animation fades. Desktop, default true. |
| `ToolTipPopupAnimation`, `ToolTipPopupAnimationKey` | property | `PopupAnimation`, `ResourceKey` | `Fade` when both tooltip switches are on, else `None`. |
| `SelectionFade`, `SelectionFadeKey` | property | `bool`, `ResourceKey` | A clicked menu item fades out. Desktop, default true. |
| `ListBoxSmoothScrolling`, `ListBoxSmoothScrollingKey` | property | `bool`, `ResourceKey` | List boxes scroll smoothly. Desktop, default true. |
| `MinimizeAnimation`, `MinimizeAnimationKey` | property | `bool`, `ResourceKey` | Windows animate when minimized. Desktop, default true. |
| `GradientCaptions`, `GradientCaptionsKey` | property | `bool`, `ResourceKey` | Title bars have a gradient. Fixed at true. |
| `HotTracking`, `HotTrackingKey` | property | `bool`, `ResourceKey` | Items light up under the pointer. Fixed at true. |
| `StylusHotTracking`, `StylusHotTrackingKey` | property | `bool`, `ResourceKey` | Items light up under a pen. Fixed at false. |
| `DropShadow`, `DropShadowKey` | property | `bool`, `ResourceKey` | Windows and popups have shadows. Fixed at true. |
| `CursorShadow`, `CursorShadowKey` | property | `bool`, `ResourceKey` | The pointer has a shadow. Fixed at true. |
| `DragFullWindows`, `DragFullWindowsKey` | property | `bool`, `ResourceKey` | A dragged window shows its content. Fixed at true. |

</details>

<details>
<summary><code>SystemParameters</code> members: mouse, keyboard and input</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `MinimumHorizontalDragDistance` | property | `double` | Horizontal movement that starts a drag. Desktop, default 4. |
| `MinimumVerticalDragDistance` | property | `double` | Vertical movement that starts a drag. Desktop, default 4. |
| `MouseHoverTime`, `MouseHoverTimeKey` | property | `TimeSpan`, `ResourceKey` | Time the pointer rests to count as hovering. The default is 400 milliseconds. |
| `MouseHoverWidth`, `MouseHoverWidthKey` | property | `double`, `ResourceKey` | Width the pointer may move while hovering. Desktop, default 4. |
| `MouseHoverHeight`, `MouseHoverHeightKey` | property | `double`, `ResourceKey` | Height the pointer may move while hovering. Desktop, default 4. |
| `WheelScrollLines`, `WheelScrollLinesKey` | property | `int`, `ResourceKey` | Lines scrolled per wheel notch. Desktop, default 3. |
| `IsMousePresent`, `IsMousePresentKey` | property | `bool`, `ResourceKey` | A mouse is connected. Desktop, default true. |
| `IsMouseWheelPresent`, `IsMouseWheelPresentKey` | property | `bool`, `ResourceKey` | The mouse has a wheel. Desktop, default true. |
| `SwapButtons`, `SwapButtonsKey` | property | `bool`, `ResourceKey` | Left and right buttons are swapped. Desktop, default false. |
| `SnapToDefaultButton`, `SnapToDefaultButtonKey` | property | `bool`, `ResourceKey` | The pointer jumps to the default button of a dialog. Fixed at false. |
| `CursorWidth`, `CursorWidthKey` | property | `double`, `ResourceKey` | Width of the pointer. Desktop, default 32. |
| `CursorHeight`, `CursorHeightKey` | property | `double`, `ResourceKey` | Height of the pointer. Desktop, default 32. |
| `CaretWidth`, `CaretWidthKey` | property | `double`, `ResourceKey` | Width of the text caret. Desktop, default 1. |
| `KeyboardCues`, `KeyboardCuesKey` | property | `bool`, `ResourceKey` | Access key underlines and focus outlines always show. Desktop, default false. |
| `KeyboardPreference`, `KeyboardPreferenceKey` | property | `bool`, `ResourceKey` | The user prefers the keyboard over the mouse. Fixed at false. |
| `KeyboardDelay`, `KeyboardDelayKey` | property | `int`, `ResourceKey` | Delay before a held key repeats, from 0 to 3. Desktop, default 1. |
| `KeyboardSpeed`, `KeyboardSpeedKey` | property | `int`, `ResourceKey` | Speed of a repeating key, from 0 to 31. Desktop, default 31. |
| `IsImmEnabled`, `IsImmEnabledKey` | property | `bool`, `ResourceKey` | The old Windows input method manager is on. Fixed at false. |
| `IsMiddleEastEnabled`, `IsMiddleEastEnabledKey` | property | `bool`, `ResourceKey` | Middle East language support is on. Fixed at false. |

</details>

<details>
<summary><code>SystemParameters</code> members: icons</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `IconWidth`, `IconWidthKey` | property | `double`, `ResourceKey` | Width of a normal icon. Desktop, default 32. |
| `IconHeight`, `IconHeightKey` | property | `double`, `ResourceKey` | Height of a normal icon. Desktop, default 32. |
| `SmallIconWidth`, `SmallIconWidthKey` | property | `double`, `ResourceKey` | Width of a title bar icon. Desktop, default 16. |
| `SmallIconHeight`, `SmallIconHeightKey` | property | `double`, `ResourceKey` | Height of a title bar icon. Desktop, default 16. |
| `IconGridWidth`, `IconGridWidthKey` | property | `double`, `ResourceKey` | Width of a cell in an icon view. Fixed at 75. |
| `IconGridHeight`, `IconGridHeightKey` | property | `double`, `ResourceKey` | Height of a cell in an icon view. Fixed at 75. |
| `IconHorizontalSpacing`, `IconHorizontalSpacingKey` | property | `double`, `ResourceKey` | Horizontal space between icons. Fixed at 75. |
| `IconVerticalSpacing`, `IconVerticalSpacingKey` | property | `double`, `ResourceKey` | Vertical space between icons. Fixed at 75. |
| `IconTitleWrap`, `IconTitleWrapKey` | property | `bool`, `ResourceKey` | Icon labels wrap. Fixed at true. |

</details>

<details>
<summary><code>SystemParameters</code> members: computer and session</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `HighContrast`, `HighContrastKey` | property | `bool`, `ResourceKey` | The user asked for high contrast. |
| `PowerLineStatus`, `PowerLineStatusKey` | property | `PowerLineStatus`, `ResourceKey` | Mains power state. Limit: always `Online`. |
| `IsRemoteSession`, `IsRemoteSessionKey` | property | `bool`, `ResourceKey` | The app runs in a remote session. Limit: always `false`. |
| `IsRemotelyControlled`, `IsRemotelyControlledKey` | property | `bool`, `ResourceKey` | Someone controls the session remotely. Limit: always `false`. |
| `IsSlowMachine`, `IsSlowMachineKey` | property | `bool`, `ResourceKey` | The computer is slow. Limit: always `false`. |
| `IsTabletPC`, `IsTabletPCKey` | property | `bool`, `ResourceKey` | The computer is a tablet. Desktop, default false. |
| `IsPenWindows`, `IsPenWindowsKey` | property | `bool`, `ResourceKey` | An old pen system is installed. Desktop, default false. |
| `IsMediaCenter`, `IsMediaCenterKey` | property | `bool`, `ResourceKey` | Windows Media Center is present. Limit: always `false`. |
| `ShowSounds`, `ShowSoundsKey` | property | `bool`, `ResourceKey` | The user wants sounds shown visually. Limit: always `false`. |
| `ForegroundFlashCount`, `ForegroundFlashCountKey` | property | `int`, `ResourceKey` | Times the taskbar button flashes. Fixed at 3. |

</details>

<details>
<summary><code>SystemParameters</code> members: window frame and theme</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `IsGlassEnabled` | property | `bool` | Glass window frames are on. Limit: always `false`. |
| `WindowGlassColor` | property | `Color` | The glass color. Limit: always the same blue, #6495ED. |
| `WindowGlassBrush` | property | `Brush` | A frozen brush of that color. |
| `WindowCornerRadius` | property | `CornerRadius` | Corner radius of a window. The default is 8. |
| `WindowNonClientFrameThickness` | property | `Thickness` | Resize borders with the caption height added to the top edge. The default is 4, 27, 4, 4. |
| `WindowResizeBorderThickness` | property | `Thickness` | Uses the vertical border width on the sides and horizontal border height above and below. The default is 4 on each edge. |
| `UxThemeName` | property | `string` | Name of the Windows visual style. |
| `UxThemeColor` | property | `string` | Color scheme of the Windows visual style. |

</details>

<details>
<summary><code>SystemParameters</code> members: style keys and change event</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `FocusVisualStyleKey` | property | `ResourceKey`, get only | Key of the focus outline style. |
| `NavigationChromeStyleKey` | property | `ResourceKey`, get only | Key of the style for navigation buttons in a frame. |
| `NavigationChromeDownLevelStyleKey` | property | `ResourceKey`, get only | Key of the older look for those buttons. |
| `StaticPropertyChanged` | event | `PropertyChangedEventHandler?` | Raised with the name of a setting that changed. |

</details>

## See also

- [System settings](../platform/system-settings.md)
- [Themes](../fundamentals/themes.md)
- [Resources](../fundamentals/resources.md)

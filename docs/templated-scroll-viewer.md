# Scroll viewers with a control template

A `ScrollViewer` without a control template draws its own scroll bars. With a control template it scrolls as in WPF:

- The `ScrollContentPresenter` in the template becomes the `ScrollInfo` of the viewer when it is first measured. It needs no name.
- The viewer takes `ExtentWidth`, `ExtentHeight`, `ViewportWidth`, `ViewportHeight`, the offsets and the scrollable lengths from that presenter, computes `ComputedHorizontalScrollBarVisibility` and `ComputedVerticalScrollBarVisibility` from them and from the scroll bar visibilities, and raises `ScrollChanged`.
- `ScrollToVerticalOffset`, `LineDown`, `PageUp`, `ScrollToEnd` and the other scroll methods drive the presenter. Offsets are kept inside the scrollable range, and an axis whose scroll bar visibility is `Disabled` does not scroll.
- The template is measured again when a scroll bar or a scroll button appears or goes, so the content gets the room that is left.

## Scroll commands

A scroll viewer, with or without a template, answers the `ScrollBar` commands (`LineUpCommand`, `LineDownCommand`, `LineLeftCommand`, `LineRightCommand`, the page commands, `ScrollToHomeCommand`, `ScrollToEndCommand`, `ScrollToTopCommand`, `ScrollToBottomCommand`, `ScrollToLeftEndCommand`, `ScrollToRightEndCommand`, `ScrollToHorizontalOffsetCommand`, `ScrollToVerticalOffsetCommand` and their deferred forms) and `ComponentCommands.ScrollPageUp`, `ScrollPageDown`, `ScrollPageLeft` and `ScrollPageRight`. A part of a template scrolls its viewer by naming one of them as its command and the viewer as the command target.

## The menu scroll viewer style

`{DynamicResource {ComponentResourceKey TypeInTargetAssembly={x:Type FrameworkElement}, ResourceId=MenuScrollViewer}}` finds the style WPF keeps in its theme: no scroll bars, and a button above and below the content that scrolls a line while the mouse is over it and is shown only while there is something to scroll to in its direction. RPF builds the style in code from the Aero2 theme. Theme resources of this kind are found after the resources of the tree and of the application, so an application can replace one under the same key.

## Template ownership

Content a template gives a content control of its own, such as the content of a scroll viewer inside the template of a menu, is a part of that template: its `TemplatedParent` is the templated control, also when the content control has a template that presents the content later. A binding of such content finds the other parts of its template by `ElementName` across the parts of the inner template.

## Scrolling through an items panel

When the presenter has `CanContentScroll` set and its content is an `ItemsPresenter`, the panel that hosts the items becomes
the scrolling component if it implements `IScrollInfo`, as in WPF: the panel gets the scroll viewer as its `ScrollOwner`, and
the viewer reports the extent, viewport and offsets of the panel. With `CanContentScroll` off the presenter scrolls the items
presenter by pixels as before.

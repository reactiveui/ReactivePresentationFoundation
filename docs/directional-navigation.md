# Directional focus prediction

`PredictFocus` and `MoveFocus` with `Left`, `Right`, `Up` or `Down` search the elements of the nearest container whose
`KeyboardNavigation.DirectionalNavigation` is `Cycle` or `Contained`, or the whole tree when there is none:

| Mode of the container | Edge of the container |
| --- | --- |
| `Continue`, `Once`, `Local` | the search goes on in the enclosing container, and ends with null at the root |
| `Contained` | null; focus can still enter the container from outside |
| `Cycle` | the element at the opposite edge |
| `None` | the content is not a candidate, and an element inside it gets null |

The window of an open `Popup` has `Continue`, not the `Cycle` of a `Window`: as in WPF the root of a popup is no window, so
`PredictFocus` on the last element of a popup returns null instead of an element at the other edge.

Verified on Linux. Not verified on Windows or macOS.

## Scroll viewers

As in WPF, a `ScrollViewer` is no tab stop by default (`IsTabStop` is false) and its directional navigation mode is `Local`.
Moving the focus into a scroll viewer (`MoveFocus` with `First` or `Last`) therefore reaches an element of its content instead
of the scroll viewer itself.

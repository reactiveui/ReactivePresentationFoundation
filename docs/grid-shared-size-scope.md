# Grid shared size scopes

`Grid.IsSharedSizeScope` and `DefinitionBase.SharedSizeGroup` work as in WPF: the rows or columns that name the same group inside a scope get the same size, even when they belong to different grids. A menu uses this to line up the icons, the texts and the shortcut keys of its items.

## Scope

Setting `Grid.IsSharedSizeScope` on an element starts a scope for the element and everything below it. The scope travels down the tree through an inherited property, so a grid uses the nearest scope above it, and a scope inside a scope keeps its groups to itself. A grid outside every scope ignores `SharedSizeGroup`.

A track joins its group when it is added to a grid, when it names a group, and when its grid enters a scope. It leaves when it is removed from its grid, when it names no group or another one, and when its grid leaves the scope or the tree. The tracks that stay are laid out again without it.

## Size

| Lengths in the group | Size of every track of the group |
| --- | --- |
| Only automatic and proportional lengths | The largest size any of the tracks needs for its content |
| At least one fixed length | The largest fixed length, whatever the content needs |

A proportional track that names a group is sized to its content and takes no share of the remaining space. The minimum and the maximum of a track still apply to what the track itself needs, but a track is never smaller than its group.

## When the sizes settle

Each grid first measures its tracks on its own. Once the layout has settled, the group compares its tracks. The largest one sets the size of the group, and every grid whose track used another size is measured again. A grid whose measurement is still right is left alone, which keeps the layout from running in circles.

In RPF the grids that have to be measured again are laid out in the next layout pass, which the layout queue schedules before the next frame is drawn. Code that reads the size of a shared track right after `UpdateLayout` may therefore have to call `UpdateLayout` once more; WPF finishes the same work inside one `UpdateLayout` call.

## Verification

`tests/RPF.Presentation.Tests/GridSharedSizeScopeTests.cs` covers columns and rows, scopes that are added and taken away, nested scopes, tracks and grids that leave, fixed lengths and proportional tracks. The behavior was ported from the WPF sources and has not been compared with WPF running on Windows.

# MenuItem `PART_Popup`

A `MenuItem` without a control template shows its submenu in a popup of its own. A `MenuItem` with a control template can supply
the popup itself, as in WPF: a `Popup` named `PART_Popup` in the template becomes the popup of the submenu.

```csharp
var template = new ControlTemplate(typeof(MenuItem))
{
    Factory = static owner =>
    {
        var popup = new Popup { Name = "PART_Popup", Child = new Border { Child = new ItemsPresenter() } };
        var root = new Grid();
        root.Children.Add(new ContentPresenter());
        root.Children.Add(popup);
        return root;
    },
};
```

## Behaviour

- `IsSubmenuOpen` opens and closes the popup of the template. The template does not need to bind `Popup.IsOpen`; a template
  binding to `IsSubmenuOpen` is harmless.
- When the popup closes by itself, `IsSubmenuOpen` becomes false.
- `SubmenuOpened` and `SubmenuClosed` are raised for the popup of the template.
- The items are shown where the template puts its `ItemsPresenter`, normally inside the child of the popup, so the template
  decides the chrome, the scrolling and anything else around the items.
- The child of the popup is a part of the template: its `TemplatedParent` is the menu item, template bindings inside it read
  the menu item, and `GetTemplateChild` finds names inside it.
- `Popup.StaysOpen` of the part is set to false as a current value unless the template set it, so input outside the submenu
  closes it as it does for the built-in submenu.
- Placement is up to the template (`Placement`, `PlacementTarget`, offsets). Without a placement target the popup is placed
  relative to itself, that is, to its position in the template.
- A template without `PART_Popup`, or no template, keeps the built-in submenu. Replacing or removing the template closes an
  open submenu and returns to the built-in popup until the next template is applied.

## Limits

- The built-in placement choice (below a top-level header, to the right of a submenu header) only applies to the built-in
  popup.
- Verified on Linux. Not verified on Windows or macOS.

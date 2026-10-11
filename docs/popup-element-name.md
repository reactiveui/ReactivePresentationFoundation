# `ElementName` bindings inside a popup

A binding with `ElementName` on an element that is, or is inside, the child of a `Popup` finds the names of the tree that holds the
popup, as in WPF: the lookup follows the logical tree, so it continues from the child of the popup to the popup and on to the name
scope of the template or window that holds the popup.

- It works while the popup is closed as well as while it is open, because the child of a popup stays the logical child of the popup.
- Inside a control template, a name of the template is found from the child of a popup of that template.
- The ribbon relies on it: the trigger of the template of a minimized ribbon sets the content of the popup to the groups border by name.

Verified on Linux. Not verified on Windows or macOS.

# Templated parent of presented content

An element that an application supplies as the `Content` of a content control (a `Button`, an item container, a `ContentControl`)
has no templated parent, as in WPF, although the content presenter of the control template shows it and is its visual parent.

- A tree a `DataTemplate` creates for a content presenter has that presenter as templated parent.
- Content a template declares itself for a content control or the child of a popup (see [MenuItem PART_Popup](menu-item-popup-part.md))
  keeps the template owner as templated parent.
- A presenter that copies the content of the control it presents for does not give that content the owner of the template.

Verified on Linux. Not verified on Windows or macOS.

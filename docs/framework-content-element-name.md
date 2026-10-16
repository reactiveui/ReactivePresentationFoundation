# FrameworkContentElement names

`FrameworkContentElement.NameProperty` exposes the canonical public dependency
property field. RPF shares the existing `FrameworkElement.NameProperty` identity
and its name validation, empty-string default, and animation prohibition.
`FrameworkContentElement.Name` now reads and writes that dependency property.
The property carries the canonical `MergableProperty(false)` and
`Localizability(NeverLocalize)` attributes.

```csharp
var run = new Run { Name = "FirstRun" };
run.SetValue(FrameworkContentElement.NameProperty, "UpdatedRun");
// run.Name is now "UpdatedRun".
run.ClearValue(FrameworkContentElement.NameProperty);
// run.Name returns its style value, or the empty-string default.
```

## Value and ownership behavior

The CLR wrapper, direct dependency-property writes, styles, and supported
explicit-source bindings now observe the same value. A local name masks a style
name; clearing it restores the style value. Invalid names fail before replacing
an accepted value. Both accessors enforce the dependency object's dispatcher
ownership.

Changing `Name` does not register or rename an explicit namescope alias. Use the
existing `RegisterName`, `FindName`, and `UnregisterName` methods for those
registrations. Existing aliases remain valid when the property's value changes.

Earlier RPF builds stored this name in an ordinary CLR field. Code that supplied
invalid names, accessed the property from another thread, or expected its value
to be separate from dependency-property writes must follow the property-system
contract. The existing string getter and setter signatures remain available.

## Validation and remaining scope

`FrameworkContentElementNamePropertyTests` checks shared identity and metadata,
style/local precedence, live source and target bindings, rejected values,
explicit aliases, and dispatcher access. The genuine-reference caller under
`validation/FrameworkContentElementName` compiles against Microsoft WPF public
reference declarations and exercises the same field and accessors on RPF.
Microsoft implementation assemblies are not inspected or executed.
The [recorded checks](../validation/FrameworkContentElementName/README.md) include
six focused tests, 1,887 passing Presentation tests, and an unchanged genuine
caller that moves from `MissingFieldException` to success on the updated products.

`FrameworkContentElement.TemplatedParent` remains a separate prerequisite. RPF's
current template factories return visual framework roots, and owner assignment
and retirement traverse visual elements. Those routes do not record whether
nonvisual logical content was created by a template or supplied by an
application. Inferring ownership from a content ancestor would misclassify
application content. Operational nonvisual template ownership needs construction
provenance and a corresponding admission/retirement lifecycle before exposing
that getter. Broader framework-content-element interfaces, name-related XAML
type attributes, and template parity remain open.

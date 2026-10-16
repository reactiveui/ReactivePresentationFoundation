# FrameworkElement resource lookup annotations

`FrameworkElement.FindResource(object resourceKey)` and
`FrameworkElement.TryFindResource(object resourceKey)` expose the canonical
Microsoft.WindowsDesktop.App.Ref 10.0.13 nullable contract: both the return value
and `resourceKey` have effective nullable state `Unknown` (oblivious). Commit
`fc87692a` scopes disabled nullable annotations to these two public declarations.
The CLR types, parameter names, visibility, and instance/nonvirtual shape remain
the same.

## Source compatibility

Previously, both keys were annotated non-null, `FindResource` returned non-null,
and `TryFindResource` returned nullable. A shared caller using nullable keys,
a literal null key, and a non-null return declaration now compiles against both
the canonical public reference and the pinned RPF candidate with
`/nullable:enable /warnaserror+`. The preceding RPF product reported CS8604,
CS8603, and CS8625 for that caller.

`Unknown` describes compiler annotation metadata; it does not promise that a
lookup succeeds or that null keys are accepted. Callers should still handle a
missing optional resource explicitly:

```csharp
object? value = element.TryFindResource("optional");
```

## Runtime behavior and validation

No runtime method body changed. The retained audit compares only canonical
public reference declarations and the two RPF wrapper bodies; both own-body
symbolic IL hashes are unchanged. The three focused tests preserve existing
RPF behavior: a found resource returns the same object from both methods, a
missing resource returns null from `TryFindResource` and throws
`KeyNotFoundException` from `FindResource`, and null keys throw
`ArgumentNullException` from both methods.

The coverage receipt conservatively selects the whole two unchanged wrapper
bodies: 2/2 executable lines and 2/2 reported branches passed the 98% gate.
Annotation edits introduce no executable points, so these counts are evidence
for the selected existing bodies, not new runtime coverage or whole-framework
coverage.

These are historical results for the product and dependencies pinned in
[the validation record](../validation/ResourceLookupAnnotations/README.md).
They establish the selected nullable source contract and unchanged RPF wrapper
behavior, not official runtime resource-lookup parity or blanket parity of the
current repository.

The subsequent runtime change in `68ad1228` is documented in
[Resource lookup failures and stored null values](resource-reference-exception.md).
It replaces the missing-key exception and distinguishes stored null from absence;
the unchanged-body and coverage claims above remain specific to `fc87692a`.

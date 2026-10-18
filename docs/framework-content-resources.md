# FrameworkContentElement resources

`FrameworkContentElement.Resources` provides an assignable local resource scope
for nonvisual framework content, including `Paragraph`, `Span` and `Run`.
`FindResource(object)` and `TryFindResource(object)` search that scope, actual
framework ancestors, and then the active application's resources.

```csharp
using System.Windows;
using System.Windows.Documents;

var run = new Run();
var span = new Span(run);
var paragraph = new Paragraph(span);
paragraph.Resources["Caption"] = "Paragraph caption";

var caption = run.FindResource("Caption"); // "Paragraph caption"
span.Resources["Caption"] = "Nearer caption";
caption = run.FindResource("Caption");     // "Nearer caption"
run.Resources["Caption"] = null!;
caption = run.FindResource("Caption");     // null: the key exists locally.
run.Resources.Clear();
caption = run.FindResource("Caption");     // "Nearer caption"
```

Lookup includes both content-element and framework-element scopes on the
existing parent route. A nearer scope wins. Within each dictionary, local
entries win over merged dictionaries; merged dictionaries are searched from
last to first. A stored null is a successful lookup and stops the search,
including application fallback. `TryFindResource` returns null for both a stored
null and a missing key. `FindResource` returns a stored null but throws
`ResourceReferenceKeyNotFoundException` on a miss, preserving the requested key
in the exception's `Key` property. Both methods reject null keys. A merged cycle
encountered while searching a missing key throws `InvalidOperationException`.

The `Resources` getter creates one empty dictionary on first access. Assignment
retains the exact dictionary; assigning the same instance is a no-op. Assigning
null clears the scope, and the next getter creates a fresh empty dictionary.
Replacement is committed before resource callbacks run. If a callback throws,
the replacement remains installed; if it replaces the dictionary again, that
newer assignment remains current. A retired dictionary no longer supplies values
through that scope. `ShouldSerializeResources()` reports local entries only, so
a dictionary containing only merged dictionaries returns false.

Resource getters, setters, lookup methods and `ShouldSerializeResources` require
the content element's owning dispatcher thread. Retaining a dictionary and
mutating it from a worker does not permit foreign-thread property access.
Dynamic expressions observe such mutations on their next owner-thread read.
The separate [application resource contract](application-resources.md) describes
application access and dictionary concurrency.

Existing `DynamicResourceExtension` expressions can consume these scopes on
content dependency properties:

```csharp
var text = new Run();
var group = new Span(text);
var block = new Paragraph(group);
block.Resources["LiveCaption"] = "First";
text.SetResourceReference(Run.TextProperty, "LiveCaption");
// text.Text is "First".

block.Resources = new ResourceDictionary { ["LiveCaption"] = "Second" };
// The next owner-thread read of text.Text returns "Second".
block.Resources["LiveCaption"] = "Third";
// text.Text now resolves to "Third".
```

The expression follows the actual `Paragraph` → `Span` → `Run` ownership created
by the document collections. Local and ancestor dictionary mutations, merged
dictionary changes, replacement and clearing participate in refresh. After a
scope is cleared, lookup can continue to a farther ancestor or the application.
Dictionary replacement uses the existing global resource notification; it does
not promise to avoid refreshing unrelated expressions. No public
`FrameworkContentElement.SetResourceReference` method is added.

A missing resource or stored null supplies the dependency property's metadata
default while retaining the expression. For `Run.TextProperty`, that default is
the empty string. A later resource can supply a value again. Assigning an
ordinary local value or calling `ClearValue` retires the expression. See
[dynamic resources](dynamic-resources.md) for the existing expression contract.

The canonical `FrameworkContentElement.SetResourceReference` method installs
the same live expression through ordinary WPF application code. It validates
the dependency property and resource key before replacing the current local
value, so a shared-source document can use the same call on Microsoft WPF and
Portable RPF without an adapter.

Owner-thread content property reads refresh the expression before returning its
effective value. A custom resource dictionary that declines caching is consulted
again on each read. If a resource hook reads that same property during an active
resolution, the read uses the currently accepted value, or the default during
initial attachment, without recursively resolving it. Resource notifications
can still nest: a newer notification's value takes precedence over an older
in-progress result. Hook failures propagate, and subsequent reads retry rather
than leaving the expression permanently marked as refreshing.

This scope does not add theme/system lookup, template resource support or
implicit content styles. In the frozen v1750 cohort, `InlineUIContainer.Child` does not establish
logical or visual ownership for its framework-element child, so assigning that
property does not provide an FE-under-FCE resource ancestry route. Supporting
that edge requires separate ownership work. Real document content ancestry and
an existing framework-element host above content use the shared lookup route.

The [source-only validation fixture](../validation/FrameworkContentResourcesParityV1715/README.md)
records the caller, focused scenarios, selected metadata comparison and
whole-file/member coverage scope. Root validation passed a strict build with
zero warnings/errors, the genuine official-reference caller, and the selected
raw metadata comparison with 180 rejected negative mutations. The final focused
run passed one comprehensive test; its exact five-file scope measured 74/74
executable lines and 62/62 branches (100% each). These are scoped results, not a
complete WPF parity claim. The [validation dossier](validation/framework-content-resources-2026-10-18/README.md)
records bounded acceptance, retained failures and evidence limits. The sealed
source-only archive was independently extracted and verified, including every
inner hash, all 1119 source-document hashes, live executable-input hashes and
the outer archive hash. Results apply to the frozen v1750 cohort; later
repository changes are outside that source closure.

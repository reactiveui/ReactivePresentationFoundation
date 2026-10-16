# FrameworkContentElement name services

`FrameworkContentElement.FindName`, `RegisterName` and `UnregisterName` delegate to the nearest explicit `INameScope` on the existing content/visual parent route. The class remains open and gains no registration table, interface implementation or per-object lookup state.

```csharp
using System.Windows;
using System.Windows.Documents;

var text = new Run("Caption");
var document = new FlowDocument(new Paragraph(text));
NameScope.SetNameScope(document, new NameScope());
text.RegisterName("caption", text);
var registered = text.FindName("caption");
text.UnregisterName("caption");
```

A nearer scope owns both lookups and mutations: a missing registration does not fall through to a more distant scope. Later calls observe attachment replacement and reparenting. Setting a `Name` property does not create an explicit registration. With no scope, reads return null and mutations throw `InvalidOperationException` under the current portable policy. Inputs and original scope errors are forwarded to the selected scope; custom scope callbacks run once, even if they change ownership or attachments. Nested and later calls resolve the new route.

The receiver's dispatcher access is checked first. The route uses content parents and existing framework logical/2D visual parents; document formatting-owner fallback, 3D ancestry and legacy visual descendant/name searches are outside this slice. The methods neither make standalone scope dictionaries thread-safe nor add dispatcher ownership to them.

Scope property reads can call user code. To ensure termination when callbacks repeatedly reparent an otherwise acyclic graph, RPF first counts the initial callback-free parent route, then permits at most that many effective scope reads. A newly reached scope within the budget is accepted. A shortened route can produce a miss; a nonnull continuation beyond the initial budget throws `InvalidOperationException` rather than silently missing or retrying. Stable arbitrary depth has no small fixed cap. This is a portable observed-walk policy, not an atomic tree snapshot or verified native Windows algorithm.

The three public method declarations match the pinned WPF reference, including nonvirtual slots, parameter names and nullable-oblivious call boundaries. An unchanged WPF caller compiles through the RPF SDK, and its original genuine-reference binary runs against the RPF implementation.

Local Linux validation passed 2,331 tests, including 28 focused name-service cases. The same frozen allocation actor measured FCE construction at 160 bytes before and after. Its first new lookup allocated 48 bytes; warmed self/inherited/missing lookups and register/unregister pairs allocated 0 bytes without scope-change subscribers. The escaped allocation control allocated 280 bytes. These measurements describe .NET 10.0.12 on the available host, not native WPF or a CPU performance comparison. [Validation and reproduction details](validation/framework-content-element-name-services/README.md) record the scope and actual inputs.

This feature covers the three explicit name-service methods. It does not complete FrameworkContentElement's other missing interfaces, formatting-name ancestry, nonvisual binding producers or XAML loader registration. Native Windows/macOS behavior remains unverified.

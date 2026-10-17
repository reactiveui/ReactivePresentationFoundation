# XAML saved ambient context

Generic `XamlObjectWriter` child writers now retain saved ambient ancestry through `IXamlObjectWriterFactory`. This accepts a bounded writer-service contract: ambient queries, inherited namespaces, context URI, factory settings snapshots and delayed name-fixup reparses. It does not enable framework template activation.

A factory captures the logical parent ancestry, its object references, visible namespace bindings and context URI when the service is requested. The ancestry is a structural snapshot, not a deep copy of the objects: later changes to a retained object's available ambient properties can still be observed. The factory does not retain the originating writer or deferred reader. A retained factory keeps its original context after parent progress, `Clear` or disposal; a newly requested factory captures the context at that later request. Each `GetParentSettings()` call returns a separate settings copy, and each `GetXamlObjectWriter(settings)` creates an independent child writer.

Child ambient searches walk from the nearest eligible owner outward. Property requests preserve request order within an owner; combined requests return matching ambient objects before matching properties. Matching ceiling types stop the search after that exact schema type has been considered. `searchLiveStackOnly: true` excludes saved ancestors. Child creation isolates the captured current instance with a null boundary so an enclosing member does not mistake a child value for its own in-flight value. Ambient property availability honors `IQueryAmbient`; in-flight values follow the canonical initialization and markup-extension ordering. Invalid property/type requests are rejected by the relevant public overloads.

Conversion and deferred-loader operations expose their scalar value or reader only for the duration of the operation. Completion or failure restores the previous ambient context. Delayed name-fixup reparses retain their original ancestry, namespace and URI context and can request a factory from that captured context after the parent has moved on.

`IUriContext.BaseUri` is context state, separate from `XamlObjectWriterSettings.SourceBamlUri`. The context URI starts null, changes through `IUriContext` or `x:Base`, and survives `Clear`. `x:Base` does not rewrite `SourceBamlUri`. Child and reparse contexts inherit the captured URI and visible namespace bindings; clearing a child restores its inherited namespace context.

These are existing public services available from a loader, markup extension or converter's service provider:

```csharp
var ambient = (System.Xaml.IAmbientProvider)
    serviceProvider.GetService(typeof(System.Xaml.IAmbientProvider));
var factory = (System.Xaml.IXamlObjectWriterFactory)
    serviceProvider.GetService(typeof(System.Xaml.IXamlObjectWriterFactory));
using var child = factory.GetXamlObjectWriter(factory.GetParentSettings());
```

The composed Linux .NET 10.0.13 validation passed 25 TUnit entrypoints: 20 deferred-loading tests, three source-guided writer supplements, one frozen 200-observation writer wrapper and one saved-ambient wrapper containing multiple assertions. The frozen corpus comparison passed with 200 actual and 200 expected observations. It is not a 200-test count or a Windows oracle for the new saved-context cases. The complete changed-method coverage gate passed with 252/252 executable lines and 181/184 branches (98.3695%), without exclusions; three null-type ambient branches remain in the denominator.

Original-root and ancestor namescope services are not implemented or certified by this work. FrameworkTemplate, TemplateContent, Style and BAML activation, inherited external namescopes, other target frameworks and full WPF compatibility remain outside acceptance. New saved-context behavior is source-guided against canonical WPF; official WindowsDesktop references establish caller compilation, while the attempted genuine runtime could not execute on Linux. See the [dated validation record](validation/xaml-saved-ambient-context-2026-10-17/README.md) for evidence status and limitations.

# Template owner and setter property resolution

Source pin: dotnet/wpf `4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
FrameworkTemplate, TemplateContent and DependencyPropertyConverter.

Template assignment sets the deferred content's owner and parses its declared
names before publishing the definition or advancing its content revision.
Parsing reads retained nodes without constructing the subtree. Explicit x:Name
and runtime-name aliases on framework elements/content elements contribute
declared types. Nested namescopes, ResourceDictionary, Style and FrameworkTemplate
boundaries exclude descendant names. Dictionary insertion and indexing preserve
duplicate and missing-name failures rather than fabricating fallback mappings.

The effective target is null for the base template, TargetType or Control for
ControlTemplate, and ContentPresenter for DataTemplate. The property converter
keeps resolved dependency-property identities and qualified owner precedence.
Unqualified named properties use ambient deferred template content's type map;
unnamed properties use the canonical style/template ambient members and ceilings.
The implementation stays in PresentationFramework. Generic System.Xaml receives
no framework-specific template rules.

Tests use actual public parsing and deferred object-writer capture. They cover
owner defaults, explicit and named owners, qualified precedence, declaration
aliases, nested boundaries, failure before publication, and fresh replay.
Measured receipts are recorded after execution.

This is not the complete WPF parse/optimization pipeline. Typed Trigger.Value,
SourceName behavior, full trigger execution, definition-time resource prefetch,
BAML and binary compatibility remain open. Trigger containers in the conversion
tests carry setters; they do not establish working typed condition conversion.

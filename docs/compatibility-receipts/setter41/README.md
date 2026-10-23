# Setter XAML conversion receipt

Reference source: `dotnet/wpf` commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, read directly from `/tmp/rpf-arc-foundation23/wpf` with `git show`. Reviewed source paths:

- `src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Setter.cs`
- `src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/DependencyPropertyConverter.cs`
- `src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/SetterTriggerConditionValueConverter.cs`

This slice adds Setter's canonical receiver attributes, explicit `ISupportInitialize` lifecycle, ambient and dependency metadata, property/value localizability metadata, and public value converter. `Property` and `Value` text stay raw until `ISupportInitialize.EndInit`, with property resolution first and each unresolved field cleared in its own `finally`. The converter receiver rejects a non-Setter target before validating event arguments, as the pinned source does. The markup receiver captures binding and dynamic-resource extensions; existing standalone Setter sealing and expression validation remain unchanged.

`DependencyPropertyConverter` resolves qualified owner names and unqualified names against ambient `Style.TargetType`. Unknown registered names return null internally, so public conversion uses the standard conversion exception while deferred Setter initialization reaches Property's null guard. Value conversion requires a non-null context before source inspection, uses member converters before type converters, preserves converted null, and includes the source Boolean text/one-byte handling. It does not use `Convert.ChangeType`.

The staged tests cover Style TargetType FrameworkElement with Width and FrameworkElement.Width, boxed double 25, successful Value-before-Property input, receiver/ambient/converter metadata, receiver validation order, context validation, and property-before-value error ordering through the presentation XAML exception wrapper.

Template target-name lookup and template ambient resolution remain unsupported. BAML property identifiers, BAML enum optimizations and general BAML payload decoding remain unsupported; accepting byte[] in converter capability metadata does not implement a BAML reader. The narrow one-byte Boolean converter behavior is retained. `StaticResourceExtension` is absent, so deferred static-resource assignment is not provided. No template or BAML writer plumbing is included.

Integration verification on this Linux machine uses the net10.0 strict build
and focused TUnit runs recorded alongside this receipt. The new cases also
verify Boolean text conversion. The build completed without warnings or errors;
`tests.json` records the exact focused regression total. These checks do not
establish complete Setter, template, BAML, or framework parity.

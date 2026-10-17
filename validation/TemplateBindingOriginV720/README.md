# Explicit TemplateBinding origin

The compiler lowers TemplateBinding to a Binding implementation. Its explicit origin is now retained independently of template value precedence and RelativeSource. All public BindingOperations queries flow through FrameworkElement.GetBindingExpression, which excludes only those synthetic expressions. Ordinary Binding markup in templates remains visible, including explicit RelativeSource TemplatedParent bindings. Expression installation and value propagation are unchanged.

The two new three-argument FrameworkElement.SetTemplateBinding overloads are **RPF compiler helpers**, not WPF API claims. Existing two-argument overloads keep their genuine-Binding interpretation. The bool parameter identifies lowered TemplateBinding markup; it does not infer origin from binding contents. It is attached before the candidate is published or refreshed. CLR-property and dependency-property attachment routes both preserve it.

The fixture requires real generated output from the product compiler, and never substitutes handwritten generated sources. Input/TemplatePage.xaml contains two real ControlTemplates with identical source semantics and different markup origins. The runtime tests inspect all public single-source queries before and after source mutation, local precedence, restoration, replacement and clear. Additional cases cover ordinary and genuine template bindings, both overload families, CLR targets, and source compiler emission/error paths. Compiler internals are accessible using the existing RPF.Sdk.Tests friend identity; the focused test assembly deliberately uses that identity.

Root-run commands (do not infer successful execution from this recipe):

```sh
dotnet build src/RPF.Xaml.Compiler/RPF.Xaml.Compiler.csproj -c Release
dotnet src/RPF.Xaml.Compiler/bin/Release/net10.0/RPF.Xaml.Compiler.dll validation/TemplateBindingOriginV720/Input validation/TemplateBindingOriginV720/Generated TemplateBindingOriginV720
dotnet test --project validation/TemplateBindingOriginV720/Focused/Focused.csproj -c Release -- --coverage --coverage-output-format cobertura
```

changed-lines.json identifies every added or changed executable line, including changed attachment methods, expression origin property, compiler emitter and public query. Measure line and branch coverage from the root-collected report; the requested acceptance threshold is at least 98% for each. This file itself does not assert a measured result.

Microsoft WPF public XML distinguishes TemplateBindingExpression/TemplateBindingExtension from Binding expressions. Native Windows behavior was not executed here; metadata and source compilation are not a native behavior oracle. Existing RPF style Setter Binding values are explicitly rejected by Setter.ValidateValue; this patch does not extend that separate unsupported behavior. Existing style DataTrigger observers do not install entries into the element binding-expression dictionary and are untouched.

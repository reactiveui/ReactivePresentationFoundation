# Binding validation parity sample

This project is one shared WPF source tree that runs as Microsoft WPF on Windows, Portable RPF on Windows, and pure Portable RPF on Linux through X11 or native Wayland.

It adapts the official Microsoft WPF `BindValidation` and `BusinessLayerValidation` patterns into a composed, deterministic scenario. The sample exercises:

- a custom `ValidationRule` that rejects raw nonnumeric and out-of-range input before source mutation;
- accepted inclusive minimum and maximum boundaries;
- `IDataErrorInfo` validation after the source value has been published;
- two simultaneous `INotifyDataErrorInfo` errors, stable one-error removal, and asynchronous recovery without value mutation;
- setter exceptions captured through `ValidatesOnExceptions` and transformed by `UpdateSourceExceptionFilter`;
- attached `Validation.HasError` and `Validation.Errors` state;
- bubbling `Validation.Error` added/removed events at the containing `Window`;
- a `Validation.HasError` style trigger plus a durable inline error message in a reusable `UserControl`;
- canonical nested `<Binding>` property-element compilation plus a keyed Binding resource whose ordered `<Binding.ValidationRules>` collection is created entirely in shared XAML;
- WPF-compatible implicit `int`-to-`string` conversion for a direct `TextBlock.Text` binding without an application converter;
- recovery that clears both expression and attached element state.
- a reusable two-field `TransactionEditor` whose `BindingGroup`, cross-field rule, and named default-trigger bindings are declared entirely in shared XAML;
- WPF-compatible trigger selection: grouped defaults defer through focus changes, while explicitly selected automatic triggers keep updating normally;
- raw conversion and converted cross-field validation barriers that preserve both source values when either proposal is invalid;
- `ValidateWithoutUpdate`, `UpdateSources`, `BeginEdit`, `CancelEdit`, and `CommitEdit` over an `IEditableObject` model;
- deterministic rollback after accepted source writes and a final successful transaction commit.

Run with `--full` or set `RPF_VALIDATION_PARITY_SCENARIO=full` to execute every transition. A successful run ends with a visible `PASS` receipt containing `xaml-object=True`, `custom-rejected=True`, both boundary results, business-layer source publication and recovery, `notify-multiple=True`, `notify-delta=True`, asynchronous recovery, exception rejection and recovery, `events=5/5`, and a transaction receipt with `raw=True`, `cross-field=True`, `rollback=True`, `commit=True`, and `callbacks=4/3/1`.

The portable implementation currently exposes `Validation.ErrorTemplate` and validation adorner-site properties for API compatibility, while this sample deliberately uses a style trigger and inline feedback so the visible result is identical on every backend. Rendering WPF's default out-of-band adorner overlay is a separate portable overlay-layer capability; it is not classified as Windows-only.

The transaction editor validates `BindingGroup` over the framework's current single-`Binding` engine, including inherited and explicitly named membership, proposed-value lookup, validation-stage barriers, source publication, and `IEditableObject` lifecycle. Its rule resolves the shared model through `BindingGroup.Items`, so neither backend-specific setup nor a code-behind model reference is needed. MultiBinding expressions inside `BindingGroup` transactions, aggregate source writing, `PriorityBinding`, automatic DataGrid row transactions, and proposed-value handoff between replacement editing containers remain separate portable framework capabilities; none is classified as Windows-only.

The age Binding, converter reference, custom rules, and transaction group are declared once in shared XAML. The portable compiler supports keyed Binding resources, canonical dependency-property `<Binding>` object elements, `BindingGroup` property elements, bounded group scalar options, `BindingGroupName` in markup and object Binding forms, ordered Binding and BindingGroup validation-rule population, custom rules with scalar properties, the public framework data/exception rules, and the same Binding options already accepted by inline markup. `BindingGroup.Name` remains an ordinary group-selector string rather than entering the visual namescope. Arbitrary Binding child properties such as `<Binding.Converter>` and the wider WPF Binding option surface remain future compiler work; use supported attributes and resources for those values.

Native Direct3D sharing, HWND/`VisualTarget` hosting, Windows shell integration, COM/OLE, and Windows UI Automation remain Windows-only and are outside this sample.
